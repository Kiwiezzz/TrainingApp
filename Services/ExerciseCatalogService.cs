using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using TrainingApp.Models;

namespace TrainingApp.Services
{
    public sealed class ExerciseDbItemDto
    {
        [JsonPropertyName("exerciseId")]
        public string ExerciseId { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("gifUrl")]
        public string GifUrl { get; set; } = string.Empty;

        [JsonPropertyName("bodyParts")]
        public List<string> BodyParts { get; set; } = new();

        [JsonPropertyName("targetMuscles")]
        public List<string> TargetMuscles { get; set; } = new();

        [JsonPropertyName("secondaryMuscles")]
        public List<string> SecondaryMuscles { get; set; } = new();

        [JsonPropertyName("equipments")]
        public List<string> Equipments { get; set; } = new();

        [JsonPropertyName("instructions")]
        public List<string> Instructions { get; set; } = new();
    }

    internal sealed class ExerciseDbMetaDto
    {
        [JsonPropertyName("total")]
        public int Total { get; set; }

        [JsonPropertyName("hasNextPage")]
        public bool HasNextPage { get; set; }

        [JsonPropertyName("nextCursor")]
        public string? NextCursor { get; set; }
    }

    internal sealed class ExerciseDbListResponseDto
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("meta")]
        public ExerciseDbMetaDto? Meta { get; set; }

        [JsonPropertyName("data")]
        public List<ExerciseDbItemDto>? Data { get; set; }
    }

    internal sealed class ExerciseDbSingleResponseDto
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("data")]
        public ExerciseDbItemDto? Data { get; set; }
    }

    public sealed class ExerciseCatalogPageResult
    {
        public List<Exercise> Items { get; init; } = new();
        public string? NextCursor { get; init; }
        public bool HasNextPage { get; init; }
        public bool FromNetwork { get; init; }
    }

    public sealed class ExerciseCatalogService
    {
        private const string BaseApiUrl = "https://oss.exercisedb.dev/api/v1";
        private const string SeedAssetName = "exercisedb_seed.json";
        private const string SeedEmbeddedName = "TrainingApp.Resources.Raw.exercisedb_seed.json";

        private static readonly HttpClient Http = new()
        {
            Timeout = TimeSpan.FromSeconds(8)
        };

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        private static ExerciseCatalogService? _instance;
        public static ExerciseCatalogService Instance => _instance ??= new ExerciseCatalogService();

        private readonly object _sync = new();
        private readonly SemaphoreSlim _initLock = new(1, 1);
        private readonly SemaphoreSlim _persistLock = new(1, 1);
        private readonly Dictionary<string, Exercise> _catalogById = new(StringComparer.OrdinalIgnoreCase);
        private bool _initialized;
        private string? _cacheFilePath;

        private ExerciseCatalogService()
        {
        }

        private string ResolveCachePath(string? overridePath)
        {
            if (!string.IsNullOrWhiteSpace(overridePath))
                return overridePath;

            if (!string.IsNullOrWhiteSpace(_cacheFilePath))
                return _cacheFilePath;

            try
            {
                return Path.Combine(FileSystem.AppDataDirectory, "catalog_cache.json");
            }
            catch
            {
                return Path.Combine(Path.GetTempPath(), "trainingapp_catalog_cache.json");
            }
        }

        public async Task EnsureInitializedAsync(string? seedJsonOverride = null, string? cachePathOverride = null)
        {
            await _initLock.WaitAsync();
            try
            {
                if (!string.IsNullOrWhiteSpace(cachePathOverride))
                {
                    _cacheFilePath = cachePathOverride;
                }

                if (_initialized && string.IsNullOrWhiteSpace(seedJsonOverride) && string.IsNullOrWhiteSpace(cachePathOverride))
                    return;

                string? seedJson = seedJsonOverride;
                if (string.IsNullOrWhiteSpace(seedJson))
                {
                    seedJson = await ReadSeedJsonAsync();
                }

                if (!string.IsNullOrWhiteSpace(seedJson))
                {
                    try
                    {
                        var seedList = JsonSerializer.Deserialize<List<Exercise>>(seedJson, JsonOptions);
                        if (seedList != null)
                        {
                            MergeIntoCatalog(seedList, overwriteExisting: false);
                        }
                    }
                    catch
                    {
                        // Ignorar si el seed falla al deserializar
                    }
                }

                string cachePath = ResolveCachePath(cachePathOverride);
                if (File.Exists(cachePath))
                {
                    try
                    {
                        string cachedJson = await File.ReadAllTextAsync(cachePath);
                        var cachedList = JsonSerializer.Deserialize<List<Exercise>>(cachedJson, JsonOptions);
                        if (cachedList != null)
                        {
                            MergeIntoCatalog(cachedList, overwriteExisting: false);
                        }
                    }
                    catch
                    {
                        // Ignorar caché corrupta y seguir con semilla
                    }
                }

                _initialized = true;
            }
            finally
            {
                _initLock.Release();
            }
        }

        public IReadOnlyList<Exercise> FilterLocal(string? bodyPartFilter = null, string? searchQuery = null)
        {
            List<Exercise> snapshot;
            lock (_sync)
            {
                snapshot = _catalogById.Values.Select(e => e.Clone()).ToList();
            }

            string? bp = string.IsNullOrWhiteSpace(bodyPartFilter) || string.Equals(bodyPartFilter, "all", StringComparison.OrdinalIgnoreCase)
                ? null
                : bodyPartFilter.Trim();

            string? q = string.IsNullOrWhiteSpace(searchQuery) ? null : searchQuery.Trim();

            return snapshot.Where(ex =>
            {
                if (bp != null && !string.Equals(ex.Group, bp, StringComparison.OrdinalIgnoreCase))
                    return false;

                if (q == null)
                    return true;

                return ContainsIgnoreCase(ex.DisplayName, q)
                    || ContainsIgnoreCase(ex.NameEn, q)
                    || ContainsIgnoreCase(ex.NameEs, q)
                    || ContainsIgnoreCase(ex.Name, q)
                    || ContainsIgnoreCase(ex.Group, q)
                    || ContainsIgnoreCase(ex.DisplayGroup, q)
                    || ContainsIgnoreCase(ex.Muscle, q)
                    || ContainsIgnoreCase(ex.DisplayMuscle, q)
                    || ContainsIgnoreCase(ex.Equipment, q)
                    || ContainsIgnoreCase(ex.DisplayEquipment, q);
            }).ToList();
        }

        public async Task<ExerciseCatalogPageResult> FetchPageFromApiAsync(
            string? bodyPart = null,
            string? cursor = null,
            int limit = 25,
            CancellationToken ct = default)
        {
            await EnsureInitializedAsync();

            try
            {
                var queryParts = new List<string> { $"limit={Math.Clamp(limit, 5, 50)}" };
                if (!string.IsNullOrWhiteSpace(bodyPart) && !string.Equals(bodyPart, "all", StringComparison.OrdinalIgnoreCase))
                {
                    queryParts.Add($"bodyParts={Uri.EscapeDataString(bodyPart.Trim().ToLowerInvariant())}");
                }
                if (!string.IsNullOrWhiteSpace(cursor))
                {
                    queryParts.Add($"after={Uri.EscapeDataString(cursor.Trim())}");
                }

                string url = $"{BaseApiUrl}/exercises?{string.Join('&', queryParts)}";
                using var response = await Http.GetAsync(url, ct);
                if (!response.IsSuccessStatusCode)
                {
                    return new ExerciseCatalogPageResult
                    {
                        Items = FilterLocal(bodyPart, null).ToList(),
                        FromNetwork = false
                    };
                }

                string payload = await response.Content.ReadAsStringAsync(ct);
                var dto = JsonSerializer.Deserialize<ExerciseDbListResponseDto>(payload, JsonOptions);
                var mapped = (dto?.Data ?? new List<ExerciseDbItemDto>())
                    .Where(d => !string.IsNullOrWhiteSpace(d.ExerciseId))
                    .Select(MapApiExerciseToModel)
                    .ToList();

                if (mapped.Count > 0)
                {
                    MergeIntoCatalog(mapped, overwriteExisting: false);
                    await PersistCacheAsync();
                }

                return new ExerciseCatalogPageResult
                {
                    Items = mapped,
                    HasNextPage = dto?.Meta?.HasNextPage ?? false,
                    NextCursor = dto?.Meta?.NextCursor,
                    FromNetwork = true
                };
            }
            catch
            {
                return new ExerciseCatalogPageResult
                {
                    Items = FilterLocal(bodyPart, null).ToList(),
                    FromNetwork = false
                };
            }
        }

        public async Task<List<Exercise>> SearchOnlineAsync(string query, int limit = 20, CancellationToken ct = default)
        {
            await EnsureInitializedAsync();
            if (string.IsNullOrWhiteSpace(query))
                return FilterLocal(null, null).ToList();

            try
            {
                string url = $"{BaseApiUrl}/exercises/search?search={Uri.EscapeDataString(query.Trim())}&limit={Math.Clamp(limit, 5, 30)}";
                using var response = await Http.GetAsync(url, ct);
                if (!response.IsSuccessStatusCode)
                {
                    return FilterLocal(null, query).ToList();
                }

                string payload = await response.Content.ReadAsStringAsync(ct);
                var dto = JsonSerializer.Deserialize<ExerciseDbListResponseDto>(payload, JsonOptions);
                var mapped = new List<Exercise>();

                foreach (var item in dto?.Data ?? new List<ExerciseDbItemDto>())
                {
                    if (string.IsNullOrWhiteSpace(item.ExerciseId))
                        continue;

                    Exercise? existing;
                    lock (_sync)
                    {
                        _catalogById.TryGetValue(item.ExerciseId, out existing);
                    }

                    if (existing != null)
                    {
                        mapped.Add(existing.Clone());
                    }
                    else
                    {
                        var model = MapApiExerciseToModel(item);
                        mapped.Add(model);
                    }
                }

                if (mapped.Count > 0)
                {
                    MergeIntoCatalog(mapped, overwriteExisting: false);
                    await PersistCacheAsync();
                }

                return mapped;
            }
            catch
            {
                return FilterLocal(null, query).ToList();
            }
        }

        public async Task<Exercise> EnsureFullDetailsAsync(Exercise item, CancellationToken ct = default)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.ExerciseId))
                return item!;

            bool missingDetails = item.NeedsDetailHydration
                || (string.IsNullOrWhiteSpace(item.DescriptionEn) && string.IsNullOrWhiteSpace(item.DescriptionEs))
                || string.IsNullOrWhiteSpace(item.Group);
            if (!missingDetails)
                return item;

            try
            {
                string url = $"{BaseApiUrl}/exercises/{Uri.EscapeDataString(item.ExerciseId)}";
                using var response = await Http.GetAsync(url, ct);
                if (!response.IsSuccessStatusCode)
                    return item;

                string payload = await response.Content.ReadAsStringAsync(ct);
                var dto = JsonSerializer.Deserialize<ExerciseDbSingleResponseDto>(payload, JsonOptions);
                if (dto?.Data == null)
                    return item;

                var full = MapApiExerciseToModel(dto.Data);
                full.NeedsDetailHydration = false;
                full.Series = item.Series > 0 ? item.Series : full.Series;
                full.IsReps = item.IsReps;
                full.Reps = item.Reps > 0 ? item.Reps : full.Reps;
                full.CountDown = item.CountDown >= 5 ? item.CountDown : full.CountDown;
                full.LocalGifPath = item.LocalGifPath;

                MergeIntoCatalog(new[] { full }, overwriteExisting: true);
                await PersistCacheAsync();
                return full;
            }
            catch
            {
                return item;
            }
        }

        public static Exercise MapApiExerciseToModel(ExerciseDbItemDto dto)
        {
            string id = dto.ExerciseId?.Trim() ?? string.Empty;
            string rawName = dto.Name?.Trim() ?? string.Empty;
            bool hasBodyPart = dto.BodyParts != null && dto.BodyParts.Any(s => !string.IsNullOrWhiteSpace(s));
            bool hasInstructions = dto.Instructions != null && dto.Instructions.Any(s => !string.IsNullOrWhiteSpace(s));

            string bodyPart = hasBodyPart ? dto.BodyParts!.First(s => !string.IsNullOrWhiteSpace(s)).Trim().ToLowerInvariant() : string.Empty;
            string targetMuscle = dto.TargetMuscles?.FirstOrDefault(s => !string.IsNullOrWhiteSpace(s))?.Trim().ToLowerInvariant() ?? bodyPart;
            string equipment = dto.Equipments?.FirstOrDefault(s => !string.IsNullOrWhiteSpace(s))?.Trim().ToLowerInvariant() ?? "bodyweight";
            string gifUrl = !string.IsNullOrWhiteSpace(dto.GifUrl)
                ? dto.GifUrl.Trim()
                : (!string.IsNullOrWhiteSpace(id) ? $"https://static.exercisedb.dev/media/{id}.gif" : string.Empty);

            bool isTimeBased = IsTimeBasedExercise(rawName, bodyPart);
            string formattedEn = ExerciseTranslator.FormatExerciseName(rawName, null, "en");
            string formattedEs = ExerciseTranslator.FormatExerciseName(rawName, null, "es");
            string descEn = hasInstructions
                ? ExerciseTranslator.FormatInstructions(dto.Instructions, null, null, "en")
                : string.Empty;

            var model = new Exercise
            {
                ExerciseId = id,
                Name = formattedEs,
                NameEn = formattedEn,
                NameEs = formattedEs,
                Description = descEn,
                DescriptionEn = descEn,
                DescriptionEs = string.Empty,
                Group = bodyPart,
                Muscle = targetMuscle,
                SecondaryMuscles = dto.SecondaryMuscles?.Where(s => !string.IsNullOrWhiteSpace(s)).ToList() ?? new List<string>(),
                Difficulty = "Intermedio",
                Image = gifUrl,
                Equipment = equipment,
                NeedsDetailHydration = !hasBodyPart || !hasInstructions,
                Series = isTimeBased ? 3 : 4,
                IsReps = !isTimeBased,
                Reps = isTimeBased ? 0 : 12,
                CountDown = isTimeBased ? 45 : 60
            };

            return model;
        }

        public bool TryUpgradeLegacyExercise(Exercise legacy)
        {
            if (legacy == null)
                return false;

            if (!string.IsNullOrWhiteSpace(legacy.ExerciseId) &&
                legacy.Image.StartsWith("https://static.exercisedb.dev/media/", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            List<Exercise> snapshot;
            lock (_sync)
            {
                if (_catalogById.Count == 0)
                    return false;
                snapshot = _catalogById.Values.ToList();
            }

            string legacyName = (legacy.Name ?? string.Empty).ToLowerInvariant();
            string? targetId = null;
            if (legacyName.Contains("flexion") || legacyName.Contains("push up")) targetId = "I4hDWkc";
            else if (legacyName.Contains("inclinado")) targetId = "3TZduzM";
            else if (legacyName.Contains("banca") || legacyName.Contains("bench")) targetId = "EIeI8Vf";
            else if (legacyName.Contains("fondos") || legacyName.Contains("dip")) targetId = "05Cf2v8";
            else if (legacyName.Contains("franc")) targetId = "1cTf2Ux";
            else if (legacyName.Contains("copa") || legacyName.Contains("cabeza")) targetId = "2IxROQ1";
            else if (legacyName.Contains("tricep")) targetId = "1xHyxys";
            else if (legacyName.Contains("lateral")) targetId = "53Ttlck";
            else if (legacyName.Contains("militar") || legacyName.Contains("hombro")) targetId = "3d7wHyd";
            else if (legacyName.Contains("crunch") && legacyName.Contains("barra")) targetId = "4Ml7QFO";
            else if (legacyName.Contains("escalador") || legacyName.Contains("burpee")) targetId = "dK9394r";
            else if (legacyName.Contains("plancha") || legacyName.Contains("plank")) targetId = "01qpYSe";
            else if (legacyName.Contains("ruso") || legacyName.Contains("giro")) targetId = "2jl9K55";

            Exercise? match = targetId != null
                ? snapshot.FirstOrDefault(e => string.Equals(e.ExerciseId, targetId, StringComparison.OrdinalIgnoreCase))
                : snapshot.FirstOrDefault(e =>
                    ContainsIgnoreCase(e.NameEs, legacy.Name) || ContainsIgnoreCase(e.NameEn, legacy.Name));

            if (match == null)
                return false;

            legacy.ExerciseId = match.ExerciseId;
            legacy.Image = match.Image;
            if (string.IsNullOrWhiteSpace(legacy.NameEn)) legacy.NameEn = match.NameEn;
            if (string.IsNullOrWhiteSpace(legacy.NameEs)) legacy.NameEs = match.NameEs;
            if (string.IsNullOrWhiteSpace(legacy.DescriptionEn)) legacy.DescriptionEn = match.DescriptionEn;
            if (string.IsNullOrWhiteSpace(legacy.DescriptionEs)) legacy.DescriptionEs = match.DescriptionEs;
            legacy.Group = match.Group;
            legacy.Muscle = match.Muscle;
            legacy.Equipment = match.Equipment;
            return true;
        }

        private static bool IsTimeBasedExercise(string rawName, string bodyPart)
        {
            if (string.Equals(bodyPart, "cardio", StringComparison.OrdinalIgnoreCase))
                return true;

            string lower = rawName.ToLowerInvariant();
            string[] timeKeywords = { "plank", "hold", "isometric", "stretch", "jump rope", "running", "sprint", "wall sit", "dead hang", "crawl" };
            return timeKeywords.Any(k => lower.Contains(k, StringComparison.Ordinal));
        }

        private void MergeIntoCatalog(IEnumerable<Exercise> items, bool overwriteExisting)
        {
            lock (_sync)
            {
                foreach (var ex in items)
                {
                    if (string.IsNullOrWhiteSpace(ex.ExerciseId))
                        continue;

                    if (overwriteExisting || !_catalogById.ContainsKey(ex.ExerciseId))
                    {
                        _catalogById[ex.ExerciseId] = ex.Clone();
                    }
                }
            }
        }

        private async Task PersistCacheAsync()
        {
            string cachePath = ResolveCachePath(null);
            await _persistLock.WaitAsync();
            try
            {
                List<Exercise> snapshot;
                lock (_sync)
                {
                    snapshot = _catalogById.Values.ToList();
                }

                string? dir = Path.GetDirectoryName(cachePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string tempPath = $"{cachePath}.{Guid.NewGuid():N}.tmp";
                string json = JsonSerializer.Serialize(snapshot, JsonOptions);
                await File.WriteAllTextAsync(tempPath, json, Encoding.UTF8);
                File.Move(tempPath, cachePath, overwrite: true);
            }
            catch
            {
                // Ignorar en entornos de solo lectura
            }
            finally
            {
                _persistLock.Release();
            }
        }

        private static async Task<string?> ReadSeedJsonAsync()
        {
            try
            {
                using var stream = await FileSystem.OpenAppPackageFileAsync(SeedAssetName);
                using var reader = new StreamReader(stream, Encoding.UTF8);
                return await reader.ReadToEndAsync();
            }
            catch
            {
                try
                {
                    var asm = Assembly.GetExecutingAssembly();
                    using var stream = asm.GetManifestResourceStream(SeedEmbeddedName);
                    if (stream == null) return null;
                    using var reader = new StreamReader(stream, Encoding.UTF8);
                    return await reader.ReadToEndAsync();
                }
                catch
                {
                    return null;
                }
            }
        }

        private static bool ContainsIgnoreCase(string? source, string? query)
        {
            return !string.IsNullOrWhiteSpace(source)
                && !string.IsNullOrWhiteSpace(query)
                && source.Contains(query, StringComparison.OrdinalIgnoreCase);
        }
    }
}

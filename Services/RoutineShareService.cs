using QRCoder;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using TrainingApp.Models;
using ZXing;
using ZXing.Common;

namespace TrainingApp.Services
{
    internal sealed class CompactSharedExerciseDto
    {
        [JsonPropertyName("i")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("s")]
        public int Series { get; set; } = 4;

        [JsonPropertyName("m")]
        public string Mode { get; set; } = "R";

        [JsonPropertyName("a")]
        public int Amount { get; set; } = 12;

        [JsonPropertyName("ne")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? FallbackName { get; set; }

        [JsonPropertyName("g")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? FallbackGroup { get; set; }
    }

    internal sealed class CompactSharedRoutineDto
    {
        [JsonPropertyName("v")]
        public int Version { get; set; } = 1;

        [JsonPropertyName("n")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("r")]
        public int RestingTime { get; set; } = 60;

        [JsonPropertyName("e")]
        public List<CompactSharedExerciseDto> Exercises { get; set; } = new();
    }

    public sealed class RoutineShareService
    {
        public const string TokenPrefix = "TR1_";
        public const string DeepLinkPrefix = "trainingapp://routine?data=";
        private const int MaxDecompressedBytes = 64 * 1024;
        private const int MaxSharedExercises = 40;

        private static readonly Regex TokenExtractorRegex = new(@"TR1_[A-Za-z0-9\-_]{8,}", RegexOptions.Compiled);
        private static readonly JsonSerializerOptions CompactJsonOptions = new()
        {
            WriteIndented = false,
            PropertyNameCaseInsensitive = true
        };

        private static RoutineShareService? _instance;
        public static RoutineShareService Instance => _instance ??= new RoutineShareService();

        private readonly object _pendingLock = new();
        private string? _pendingIncomingPayload;

        public event Action? OnPendingPayloadArrived;

        private RoutineShareService()
        {
        }

        public void EnqueuePendingPayload(string? rawUriOrText)
        {
            if (!TryExtractToken(rawUriOrText, out string token))
                return;

            lock (_pendingLock)
            {
                _pendingIncomingPayload = DeepLinkPrefix + token;
            }
            OnPendingPayloadArrived?.Invoke();
        }

        public bool HasPendingPayload
        {
            get
            {
                lock (_pendingLock)
                {
                    return !string.IsNullOrWhiteSpace(_pendingIncomingPayload);
                }
            }
        }

        public string? ConsumePendingPayload()
        {
            lock (_pendingLock)
            {
                string? payload = _pendingIncomingPayload;
                _pendingIncomingPayload = null;
                return payload;
            }
        }

        public string EncodeRoutineToken(Routine routine)
        {
            if (routine == null)
                throw new ArgumentNullException(nameof(routine));

            var dto = new CompactSharedRoutineDto
            {
                Version = 1,
                Name = Truncate((routine.Name ?? string.Empty).Trim(), 80),
                RestingTime = Math.Clamp(routine.RestingTime, 5, 600),
                Exercises = routine.Exercises.Take(MaxSharedExercises).Select(ex =>
                {
                    int safeSeries = Math.Clamp(ex.Series <= 0 ? 4 : ex.Series, 1, 20);
                    bool hasCatalogId = !string.IsNullOrWhiteSpace(ex.ExerciseId);
                    string fallbackName = !string.IsNullOrWhiteSpace(ex.DisplayName)
                        ? ex.DisplayName
                        : (!string.IsNullOrWhiteSpace(ex.Name) ? ex.Name : ex.NameEn);

                    return new CompactSharedExerciseDto
                    {
                        Id = hasCatalogId ? ex.ExerciseId.Trim() : string.Empty,
                        Series = safeSeries,
                        Mode = ex.IsReps ? "R" : "T",
                        Amount = ex.IsReps ? Math.Clamp(ex.Reps <= 0 ? 12 : ex.Reps, 1, 200) : Math.Clamp(ex.CountDown, 5, 600),
                        FallbackName = Truncate(fallbackName, 45),
                        FallbackGroup = hasCatalogId ? null : Truncate(ex.Group, 24)
                    };
                }).ToList()
            };

            if (string.IsNullOrWhiteSpace(dto.Name))
            {
                dto.Name = "Training Routine";
            }

            byte[] utf8 = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(dto, CompactJsonOptions));
            using var output = new MemoryStream();
            using (var deflate = new DeflateStream(output, CompressionLevel.SmallestSize, leaveOpen: true))
            {
                deflate.Write(utf8, 0, utf8.Length);
            }

            string base64Url = Convert.ToBase64String(output.ToArray())
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');

            return TokenPrefix + base64Url;
        }

        public string BuildDeepLink(Routine routine)
        {
            return DeepLinkPrefix + EncodeRoutineToken(routine);
        }

        public string BuildWhatsAppMessage(Routine routine)
        {
            var loc = LocalizationService.Instance;
            string deepLink = BuildDeepLink(routine);
            int count = routine.Exercises?.Count ?? 0;
            return loc.Format("Share_WhatsAppMessageTemplate", routine.Name, count, routine.RestingTime, deepLink);
        }

        public string BuildWhatsAppUrl(Routine routine)
        {
            string message = BuildWhatsAppMessage(routine);
            return $"https://wa.me/?text={Uri.EscapeDataString(message)}";
        }

        public byte[] GenerateQrPngBytes(Routine routine, int pixelsPerModule = 10)
        {
            string payload = BuildDeepLink(routine);
            using var generator = new QRCodeGenerator();
            using var qrData = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.M);
            var pngQr = new PngByteQRCode(qrData);
            return pngQr.GetGraphic(Math.Clamp(pixelsPerModule, 4, 20), drawQuietZones: true);
        }

        public byte[] GenerateShareableQrCardPngBytes(Routine routine)
        {
            byte[] rawQrPng = GenerateQrPngBytes(routine, pixelsPerModule: 10);
            using var qrBitmap = SKBitmap.Decode(rawQrPng);
            if (qrBitmap == null)
                return rawQrPng;

            const int width = 640;
            const int height = 760;
            var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
            using var surface = SKSurface.Create(info);
            if (surface == null)
                return rawQrPng;

            var canvas = surface.Canvas;
            canvas.Clear(SKColors.White);

            // Franja superior morada (#896CFE)
            using (var headerPaint = new SKPaint { Color = new SKColor(0x89, 0x6C, 0xFE), IsAntialias = true })
            {
                canvas.DrawRect(0, 0, width, 150, headerPaint);
            }

            string title = string.IsNullOrWhiteSpace(routine.Name) ? "TrainingApp" : Truncate(routine.Name.Trim(), 32);
            var loc = LocalizationService.Instance;
            string subtitle = loc.Format("Share_RoutineSummary", routine.Exercises?.Count ?? 0, routine.RestingTime);

            using (var titleFont = new SKFont(SKTypeface.Default, 32f))
            using (var titlePaint = new SKPaint { Color = SKColors.White, IsAntialias = true })
            {
                canvas.DrawText(title, width / 2f, 76f, SKTextAlign.Center, titleFont, titlePaint);
            }

            using (var subFont = new SKFont(SKTypeface.Default, 20f))
            using (var subPaint = new SKPaint { Color = new SKColor(0xE2, 0xF1, 0x63), IsAntialias = true })
            {
                canvas.DrawText(subtitle, width / 2f, 118f, SKTextAlign.Center, subFont, subPaint);
            }

            // Dibujar el QR centrado con amplio margen blanco alrededor
            const float qrTargetSize = 480f;
            float left = (width - qrTargetSize) / 2f;
            float top = 185f;
            var destRect = new SKRect(left, top, left + qrTargetSize, top + qrTargetSize);
            using (var qrImage = SKImage.FromBitmap(qrBitmap))
            {
                canvas.DrawImage(qrImage, destRect, SKSamplingOptions.Default);
            }

            using (var footerFont = new SKFont(SKTypeface.Default, 18f))
            using (var footerPaint = new SKPaint { Color = new SKColor(0x55, 0x55, 0x55), IsAntialias = true })
            {
                canvas.DrawText("TrainingApp • QR Routine", width / 2f, 715f, SKTextAlign.Center, footerFont, footerPaint);
            }

            using var image = surface.Snapshot();
            using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
            return encoded != null ? encoded.ToArray() : rawQrPng;
        }

        public static bool TryExtractToken(string? rawInput, out string token)
        {
            token = string.Empty;
            if (string.IsNullOrWhiteSpace(rawInput))
                return false;

            string candidate = rawInput.Trim();
            try
            {
                if (candidate.Contains("%", StringComparison.Ordinal))
                {
                    candidate = Uri.UnescapeDataString(candidate);
                }
            }
            catch
            {
                // Mantener texto original si el escape está incompleto
            }

            var match = TokenExtractorRegex.Match(candidate);
            if (!match.Success)
                return false;

            token = match.Value;
            return true;
        }

        public static string? DecodeQrTextFromImageBytes(byte[]? imageBytes)
        {
            if (imageBytes == null || imageBytes.Length < 32)
                return null;

            try
            {
                using var decodedBitmap = SKBitmap.Decode(imageBytes);
                if (decodedBitmap == null || decodedBitmap.Width <= 0 || decodedBitmap.Height <= 0)
                    return null;

                // Escalar fotos grandes de galería (máx. 1600 px) para evitar picos de memoria/OOM en móviles
                const int maxDimension = 1600;
                SKBitmap sizedBitmap = decodedBitmap;
                bool ownsSized = false;
                if (decodedBitmap.Width > maxDimension || decodedBitmap.Height > maxDimension)
                {
                    float scale = Math.Min((float)maxDimension / decodedBitmap.Width, (float)maxDimension / decodedBitmap.Height);
                    int targetW = Math.Max(1, (int)Math.Round(decodedBitmap.Width * scale));
                    int targetH = Math.Max(1, (int)Math.Round(decodedBitmap.Height * scale));
                    var resized = decodedBitmap.Resize(new SKImageInfo(targetW, targetH, SKColorType.Rgba8888, SKAlphaType.Premul), SKSamplingOptions.Default);
                    if (resized != null)
                    {
                        sizedBitmap = resized;
                        ownsSized = true;
                    }
                }

                SKBitmap workingBitmap = sizedBitmap;
                bool ownsWorking = false;
                if (sizedBitmap.ColorType != SKColorType.Rgba8888)
                {
                    var converted = sizedBitmap.Copy(SKColorType.Rgba8888);
                    if (converted == null)
                    {
                        if (ownsSized) sizedBitmap.Dispose();
                        return null;
                    }
                    workingBitmap = converted;
                    ownsWorking = true;
                }

                try
                {
                    byte[] rgbaBytes = workingBitmap.Bytes;
                    var luminance = new RGBLuminanceSource(rgbaBytes, workingBitmap.Width, workingBitmap.Height, RGBLuminanceSource.BitmapFormat.RGBA32);
                    var reader = new BarcodeReaderGeneric
                    {
                        AutoRotate = true,
                        Options = new DecodingOptions
                        {
                            TryHarder = true,
                            TryInverted = true,
                            PossibleFormats = new List<BarcodeFormat> { BarcodeFormat.QR_CODE }
                        }
                    };

                    var result = reader.Decode(luminance);
                    return result?.Text;
                }
                finally
                {
                    if (ownsWorking)
                    {
                        workingBitmap.Dispose();
                    }
                    if (ownsSized)
                    {
                        sizedBitmap.Dispose();
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        public async Task<Routine?> ImportRoutineFromPayloadAsync(string? rawInput, CancellationToken ct = default)
        {
            if (!TryExtractToken(rawInput, out string token))
                return null;

            string base64Part = token[TokenPrefix.Length..];
            if (!TryDecodeAndDecompress(base64Part, out string? json) || string.IsNullOrWhiteSpace(json))
                return null;

            CompactSharedRoutineDto? dto;
            try
            {
                dto = JsonSerializer.Deserialize<CompactSharedRoutineDto>(json, CompactJsonOptions);
            }
            catch
            {
                return null;
            }

            if (dto == null || dto.Version != 1 || dto.Exercises == null || dto.Exercises.Count == 0 || dto.Exercises.Count > MaxSharedExercises)
                return null;

            await ExerciseCatalogService.Instance.EnsureInitializedAsync();
            var localCatalog = ExerciseCatalogService.Instance.FilterLocal(null, null);
            var catalogMap = new Dictionary<string, Exercise>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in localCatalog)
            {
                if (!string.IsNullOrWhiteSpace(item.ExerciseId) && !catalogMap.ContainsKey(item.ExerciseId))
                {
                    catalogMap[item.ExerciseId] = item;
                }
            }

            var exercises = new List<Exercise>(dto.Exercises.Count);
            foreach (var entry in dto.Exercises)
            {
                if (ct.IsCancellationRequested)
                    return null;

                if (entry == null)
                    continue;

                bool isReps = !string.Equals(entry.Mode, "T", StringComparison.OrdinalIgnoreCase);
                Exercise resolved;

                if (!string.IsNullOrWhiteSpace(entry.Id) && catalogMap.TryGetValue(entry.Id.Trim(), out var foundLocal))
                {
                    resolved = foundLocal.Clone();
                }
                else if (!string.IsNullOrWhiteSpace(entry.Id))
                {
                    string cleanId = entry.Id.Trim();
                    string safeName = !string.IsNullOrWhiteSpace(entry.FallbackName) ? entry.FallbackName.Trim() : cleanId;
                    var stub = new Exercise
                    {
                        ExerciseId = cleanId,
                        Name = safeName,
                        NameEs = safeName,
                        NameEn = safeName,
                        Group = entry.FallbackGroup ?? string.Empty,
                        Image = $"https://static.exercisedb.dev/media/{Uri.EscapeDataString(cleanId)}.gif",
                        NeedsDetailHydration = true
                    };
                    resolved = await ExerciseCatalogService.Instance.EnsureFullDetailsAsync(stub, ct);
                    resolved = resolved.Clone();
                }
                else
                {
                    string customName = string.IsNullOrWhiteSpace(entry.FallbackName) ? "Ejercicio" : entry.FallbackName.Trim();
                    resolved = new Exercise
                    {
                        ExerciseId = string.Empty,
                        Name = customName,
                        NameEs = customName,
                        NameEn = customName,
                        Group = entry.FallbackGroup ?? "chest",
                        Muscle = entry.FallbackGroup ?? "chest",
                        Equipment = "bodyweight"
                    };
                }

                resolved.Series = Math.Clamp(entry.Series <= 0 ? 4 : entry.Series, 1, 20);
                resolved.IsReps = isReps;
                if (isReps)
                {
                    resolved.Reps = Math.Clamp(entry.Amount <= 0 ? 12 : entry.Amount, 1, 200);
                }
                else
                {
                    resolved.CountDown = Math.Clamp(entry.Amount, 5, 600);
                }
                resolved.NormalizeTargets();
                exercises.Add(resolved);
            }

            if (exercises.Count == 0)
                return null;

            string routineName = string.IsNullOrWhiteSpace(dto.Name) ? "Rutina Compartida" : Truncate(dto.Name.Trim(), 80);
            return new Routine
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = routineName,
                RestingTime = Math.Clamp(dto.RestingTime, 5, 600),
                Exercises = exercises
            };
        }

        private static bool TryDecodeAndDecompress(string base64Url, out string? utf8Json)
        {
            utf8Json = null;
            if (string.IsNullOrWhiteSpace(base64Url) || base64Url.Length > 16384)
                return false;

            try
            {
                string padded = base64Url.Replace('-', '+').Replace('_', '/');
                int mod = padded.Length % 4;
                if (mod == 2) padded += "==";
                else if (mod == 3) padded += "=";
                else if (mod == 1) return false;

                byte[] compressed = Convert.FromBase64String(padded);
                using var input = new MemoryStream(compressed);
                using var deflate = new DeflateStream(input, CompressionMode.Decompress);
                using var output = new MemoryStream();

                byte[] buffer = new byte[4096];
                int totalRead = 0;
                int read;
                while ((read = deflate.Read(buffer, 0, buffer.Length)) > 0)
                {
                    totalRead += read;
                    if (totalRead > MaxDecompressedBytes)
                    {
                        return false;
                    }
                    output.Write(buffer, 0, read);
                }

                utf8Json = Encoding.UTF8.GetString(output.ToArray());
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string Truncate(string? value, int maxLength)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            return value.Length <= maxLength ? value : value[..maxLength];
        }
    }
}

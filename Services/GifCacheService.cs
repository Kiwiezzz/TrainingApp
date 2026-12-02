using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TrainingApp.Models;

namespace TrainingApp.Services
{
    public sealed class GifCacheService
    {
        private static readonly HttpClient Http = new()
        {
            Timeout = TimeSpan.FromSeconds(12)
        };

        private static readonly SemaphoreSlim DownloadSemaphore = new(3, 3);
        private static readonly ConcurrentDictionary<string, Task<string?>> InFlightDownloads = new(StringComparer.OrdinalIgnoreCase);
        private static GifCacheService? _instance;

        public static GifCacheService Instance => _instance ??= new GifCacheService();

        private GifCacheService()
        {
        }

        private static string ResolveCacheDirectory(string? cacheDirOverride)
        {
            if (!string.IsNullOrWhiteSpace(cacheDirOverride))
                return cacheDirOverride;

            try
            {
                return Path.Combine(FileSystem.AppDataDirectory, "GifCache");
            }
            catch
            {
                return Path.Combine(Path.GetTempPath(), "TrainingApp_GifCache");
            }
        }

        private static void RunOnMainThreadSafe(Action action)
        {
            try
            {
                if (MainThread.IsMainThread)
                    action();
                else
                    MainThread.BeginInvokeOnMainThread(action);
            }
            catch
            {
                action();
            }
        }

        public static string SanitizeCacheId(string? exerciseId, string? fallbackUrl)
        {
            string raw = !string.IsNullOrWhiteSpace(exerciseId) ? exerciseId.Trim() : string.Empty;
            var sb = new StringBuilder(raw.Length);
            foreach (char ch in raw)
            {
                if (char.IsLetterOrDigit(ch) || ch == '_' || ch == '-')
                {
                    sb.Append(ch);
                }
            }

            string clean = sb.ToString().Trim('-', '_');
            if (clean.Length >= 3)
            {
                return clean.Length > 48 ? clean[..48] : clean;
            }

            string hashInput = !string.IsNullOrWhiteSpace(fallbackUrl) ? fallbackUrl.Trim() : Guid.NewGuid().ToString("N");
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(hashInput));
            return Convert.ToHexString(hash)[..16].ToLowerInvariant();
        }

        public static bool IsValidGifPayload(ReadOnlySpan<byte> bytes)
        {
            if (bytes.Length < 64)
                return false;

            return bytes[0] == (byte)'G'
                && bytes[1] == (byte)'I'
                && bytes[2] == (byte)'F'
                && bytes[3] == (byte)'8'
                && (bytes[4] == (byte)'7' || bytes[4] == (byte)'9')
                && bytes[5] == (byte)'a';
        }

        private static bool IsExistingValidGifFile(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                    return false;

                var info = new FileInfo(path);
                if (info.Length < 64)
                    return false;

                Span<byte> header = stackalloc byte[6];
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                if (fs.Read(header) < 6)
                    return false;

                return header[0] == (byte)'G'
                    && header[1] == (byte)'I'
                    && header[2] == (byte)'F'
                    && header[3] == (byte)'8'
                    && (header[4] == (byte)'7' || header[4] == (byte)'9')
                    && header[5] == (byte)'a';
            }
            catch
            {
                return false;
            }
        }

        public string? GetCachedGifPathIfExists(Exercise? exercise, string? cacheDirOverride = null)
        {
            if (exercise == null)
                return null;

            if (!string.IsNullOrWhiteSpace(exercise.LocalGifPath) && IsExistingValidGifFile(exercise.LocalGifPath))
            {
                return exercise.LocalGifPath;
            }

            string dir = ResolveCacheDirectory(cacheDirOverride);
            string id = SanitizeCacheId(exercise.ExerciseId, exercise.Image);
            string candidate = Path.Combine(dir, $"{id}.gif");
            if (IsExistingValidGifFile(candidate))
            {
                RunOnMainThreadSafe(() => exercise.LocalGifPath = candidate);
                return candidate;
            }

            return null;
        }

        public bool IsRoutineFullyCachedOffline(Routine? routine, string? cacheDirOverride = null)
        {
            if (routine == null || routine.Exercises.Count == 0)
                return false;

            foreach (var ex in routine.Exercises)
            {
                if (string.IsNullOrWhiteSpace(ex.Image))
                    continue;

                if (GetCachedGifPathIfExists(ex, cacheDirOverride) == null)
                    return false;
            }

            return true;
        }

        public async Task<string?> EnsureGifCachedAsync(Exercise? exercise, string? cacheDirOverride = null, CancellationToken ct = default)
        {
            if (exercise == null)
                return null;

            string? existing = GetCachedGifPathIfExists(exercise, cacheDirOverride);
            if (!string.IsNullOrEmpty(existing))
                return existing;

            if (string.IsNullOrWhiteSpace(exercise.Image) ||
                !Uri.TryCreate(exercise.Image, UriKind.Absolute, out Uri? uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                return null;
            }

            string dir = ResolveCacheDirectory(cacheDirOverride);
            string id = SanitizeCacheId(exercise.ExerciseId, exercise.Image);
            string finalPath = Path.Combine(dir, $"{id}.gif");
            string flightKey = finalPath;

            var downloadTask = InFlightDownloads.GetOrAdd(flightKey, _ => DownloadGifCoreAsync(uri, dir, id, finalPath));
            try
            {
                string? resultPath = await downloadTask.WaitAsync(ct);
                if (!string.IsNullOrEmpty(resultPath))
                {
                    RunOnMainThreadSafe(() => exercise.LocalGifPath = resultPath);
                }
                return resultPath;
            }
            catch
            {
                return null;
            }
        }

        private static async Task<string?> DownloadGifCoreAsync(Uri uri, string dir, string id, string finalPath)
        {
            string tempPath = Path.Combine(dir, $"{id}.{Guid.NewGuid():N}.tmp");
            await DownloadSemaphore.WaitAsync();
            try
            {
                if (IsExistingValidGifFile(finalPath))
                    return finalPath;

                Directory.CreateDirectory(dir);
                using var response = await Http.GetAsync(uri);
                if (!response.IsSuccessStatusCode)
                    return null;

                byte[] payload = await response.Content.ReadAsByteArrayAsync();
                if (!IsValidGifPayload(payload))
                    return null;

                await File.WriteAllBytesAsync(tempPath, payload);
                File.Move(tempPath, finalPath, overwrite: true);
                return finalPath;
            }
            catch
            {
                try
                {
                    if (File.Exists(tempPath)) File.Delete(tempPath);
                }
                catch
                {
                    // Ignorar limpieza de temporal
                }
                return null;
            }
            finally
            {
                DownloadSemaphore.Release();
                InFlightDownloads.TryRemove(finalPath, out _);
            }
        }

        public async Task<int> PreloadRoutineGifsAsync(Routine? routine, CancellationToken ct = default)
        {
            if (routine == null || routine.Exercises.Count == 0)
                return 0;

            int cachedCount = 0;
            var exercisesSnapshot = routine.Exercises.ToList();
            var tasks = exercisesSnapshot.Select(async ex =>
            {
                string? path = await EnsureGifCachedAsync(ex, null, ct);
                if (!string.IsNullOrEmpty(path))
                {
                    Interlocked.Increment(ref cachedCount);
                }
            });

            await Task.WhenAll(tasks);
            bool fullyCached = IsRoutineFullyCachedOffline(routine);
            RunOnMainThreadSafe(() => routine.IsOfflineReady = fullyCached);
            return cachedCount;
        }

        public async Task PreloadAllRoutinesGifsAsync(IEnumerable<Routine>? routines, CancellationToken ct = default)
        {
            if (routines == null)
                return;

            foreach (var routine in routines.ToList())
            {
                if (ct.IsCancellationRequested)
                    break;

                await PreloadRoutineGifsAsync(routine, ct);
            }
        }
    }
}

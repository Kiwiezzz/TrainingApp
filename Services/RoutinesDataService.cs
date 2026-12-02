using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using TrainingApp.Models;

namespace TrainingApp.Services
{
    public static class RoutinesDataService
    {
        private const string DefaultAssetName = "routines.json";
        private static readonly System.Threading.SemaphoreSlim FileLock = new(1, 1);
        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        private static string GetTargetPath(string? customFilePath)
        {
            if (!string.IsNullOrWhiteSpace(customFilePath))
                return customFilePath;

            return Path.Combine(FileSystem.AppDataDirectory, "user_routines.json");
        }

        public static async Task<List<Routine>> ReadRoutines(string? customFilePath = null)
        {
            string localPath = GetTargetPath(customFilePath);
            try
            {
                if (File.Exists(localPath))
                {
                    string savedJson = await File.ReadAllTextAsync(localPath);
                    var savedData = JsonSerializer.Deserialize<List<Routine>>(savedJson, SerializerOptions);
                    if (savedData != null)
                    {
                        bool upgraded = await NormalizeAndUpgradeRoutinesAsync(savedData);
                        if (upgraded)
                        {
                            await SaveRoutines(savedData, customFilePath);
                        }
                        return savedData;
                    }
                }

                var defaultRoutines = await LoadDefaultSeedRoutinesAsync();
                await SaveRoutines(defaultRoutines, customFilePath);
                return defaultRoutines;
            }
            catch
            {
                return new List<Routine>();
            }
        }

        public static async Task<List<Routine>> LoadDefaultSeedRoutinesAsync()
        {
            try
            {
                using var stream = await FileSystem.OpenAppPackageFileAsync(DefaultAssetName);
                using var reader = new StreamReader(stream);
                string assetJson = await reader.ReadToEndAsync();
                var defaultRoutines = JsonSerializer.Deserialize<List<Routine>>(assetJson, SerializerOptions) ?? new List<Routine>();
                NormalizeLoadedRoutines(defaultRoutines);
                return defaultRoutines;
            }
            catch
            {
                return new List<Routine>();
            }
        }

        public static async Task SaveRoutines(IEnumerable<Routine> routines, string? customFilePath = null)
        {
            string localPath = GetTargetPath(customFilePath);
            await FileLock.WaitAsync();
            try
            {
                string? dir = Path.GetDirectoryName(localPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string tempPath = $"{localPath}.{Guid.NewGuid():N}.tmp";
                string json = JsonSerializer.Serialize(routines, SerializerOptions);
                await File.WriteAllTextAsync(tempPath, json);
                File.Move(tempPath, localPath, overwrite: true);
            }
            catch
            {
                // Ignorar fallos de escritura en entornos restringidos de prueba
            }
            finally
            {
                FileLock.Release();
            }
        }

        private static async Task<bool> NormalizeAndUpgradeRoutinesAsync(List<Routine> routines)
        {
            NormalizeLoadedRoutines(routines);
            bool needsUpgrade = false;
            foreach (var r in routines)
            {
                foreach (var ex in r.Exercises)
                {
                    if (string.IsNullOrWhiteSpace(ex.ExerciseId) ||
                        !ex.Image.StartsWith("https://static.exercisedb.dev/media/", StringComparison.OrdinalIgnoreCase))
                    {
                        needsUpgrade = true;
                        break;
                    }
                }
                if (needsUpgrade) break;
            }

            if (!needsUpgrade)
                return false;

            await ExerciseCatalogService.Instance.EnsureInitializedAsync();
            bool changed = false;
            foreach (var r in routines)
            {
                foreach (var ex in r.Exercises)
                {
                    if (ExerciseCatalogService.Instance.TryUpgradeLegacyExercise(ex))
                    {
                        changed = true;
                    }
                }
            }
            return changed;
        }

        private static void NormalizeLoadedRoutines(List<Routine> routines)
        {
            foreach (var routine in routines)
            {
                if (string.IsNullOrWhiteSpace(routine.Id))
                    routine.Id = Guid.NewGuid().ToString("N");

                routine.RestingTime = Math.Clamp(routine.RestingTime, 5, 600);
                foreach (var ex in routine.Exercises)
                {
                    if (ex.Series <= 0)
                        ex.Series = 4;
                    ex.NormalizeTargets();
                }
            }
        }
    }
}

using Plugin.Maui.Audio;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace TrainingApp.Services
{
    public sealed record ResolvedSoundTarget(bool IsCustomFile, string PathOrAssetName);

    public sealed class RestSoundService
    {
        private static RestSoundService? _instance;
        public static RestSoundService Instance => _instance ??= new RestSoundService();

        private readonly SemaphoreSlim _playLock = new(1, 1);
        private IAudioPlayer? _activePlayer;
        private Stream? _activeStream;
        private int _playGeneration;

        private RestSoundService()
        {
        }

        public ResolvedSoundTarget ResolveSoundTarget(string? overrideKey = null)
        {
            var settings = AppSettingsService.Instance;
            string key = string.IsNullOrWhiteSpace(overrideKey)
                ? settings.SelectedSoundKey
                : overrideKey.Trim().ToLowerInvariant();

            if (string.Equals(key, AppSettingsService.SoundCustom, StringComparison.Ordinal))
            {
                string customPath = settings.CustomSoundPath;
                if (!string.IsNullOrWhiteSpace(customPath) && File.Exists(customPath))
                {
                    try
                    {
                        if (new FileInfo(customPath).Length > 0)
                            return new ResolvedSoundTarget(IsCustomFile: true, PathOrAssetName: customPath);
                    }
                    catch
                    {
                    }
                }

                // Fallback automático si el archivo del usuario ya no existe o está vacío
                return new ResolvedSoundTarget(IsCustomFile: false, PathOrAssetName: "sound_gym_bell.wav");
            }

            foreach (var builtIn in AppSettingsService.BuiltInSounds)
            {
                if (string.Equals(builtIn.Key, key, StringComparison.Ordinal))
                {
                    return new ResolvedSoundTarget(IsCustomFile: false, PathOrAssetName: builtIn.AssetFileName);
                }
            }

            return new ResolvedSoundTarget(IsCustomFile: false, PathOrAssetName: "sound_gym_bell.wav");
        }

        public async Task PlayRestFinishedAlertAsync()
        {
            if (!AppSettingsService.Instance.RestSoundEnabled)
                return;

            await PlayCoreAsync(overrideKey: null);
        }

        public async Task PreviewSoundAsync(string? soundKey = null)
        {
            await PlayCoreAsync(overrideKey: soundKey);
        }

        public void StopCurrent()
        {
            // Invalidar cualquier apertura en vuelo antes de detener el reproductor activo
            Interlocked.Increment(ref _playGeneration);

            if (_playLock.Wait(0))
            {
                try
                {
                    DisposeActiveUnlocked();
                }
                finally
                {
                    _playLock.Release();
                }
            }
            else
            {
                DisposeActiveUnlocked();
            }
        }

        private void DisposeActiveUnlocked()
        {
            var player = Interlocked.Exchange(ref _activePlayer, null);
            var stream = Interlocked.Exchange(ref _activeStream, null);

            try { player?.Stop(); } catch { }
            try { player?.Dispose(); } catch { }
            try { stream?.Dispose(); } catch { }
        }

        private async Task PlayCoreAsync(string? overrideKey)
        {
            int myGeneration = Interlocked.Increment(ref _playGeneration);
            await _playLock.WaitAsync();
            try
            {
                if (myGeneration != Volatile.Read(ref _playGeneration))
                    return;

                DisposeActiveUnlocked();
                var target = ResolveSoundTarget(overrideKey);
                bool played = await TryStartPlaybackUnlockedAsync(target, myGeneration);

                // Si el archivo personalizado existía pero estaba corrupto/ilegible, degradar a campana de gimnasio
                if (!played && target.IsCustomFile && myGeneration == Volatile.Read(ref _playGeneration))
                {
                    var fallback = new ResolvedSoundTarget(IsCustomFile: false, PathOrAssetName: "sound_gym_bell.wav");
                    await TryStartPlaybackUnlockedAsync(fallback, myGeneration);
                }
            }
            catch
            {
                DisposeActiveUnlocked();
            }
            finally
            {
                _playLock.Release();
            }
        }

        private async Task<bool> TryStartPlaybackUnlockedAsync(ResolvedSoundTarget target, int expectedGeneration)
        {
            MemoryStream? memStream = null;
            IAudioPlayer? player = null;
            try
            {
                memStream = new MemoryStream();
                if (target.IsCustomFile)
                {
                    await using var fs = new FileStream(target.PathOrAssetName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    await fs.CopyToAsync(memStream);
                }
                else
                {
                    await using var assetStream = await FileSystem.OpenAppPackageFileAsync(target.PathOrAssetName);
                    await assetStream.CopyToAsync(memStream);
                }
                memStream.Position = 0;

                if (expectedGeneration != Volatile.Read(ref _playGeneration))
                {
                    memStream.Dispose();
                    return false;
                }

                player = AudioManager.Current.CreatePlayer(memStream);
                player.Volume = Math.Clamp(AppSettingsService.Instance.RestSoundVolume, 0.1, 1.0);
                player.Loop = false;

                if (expectedGeneration != Volatile.Read(ref _playGeneration))
                {
                    player.Dispose();
                    memStream.Dispose();
                    return false;
                }

                _activeStream = memStream;
                _activePlayer = player;
                player.Play();
                return true;
            }
            catch
            {
                try { player?.Dispose(); } catch { }
                try { memStream?.Dispose(); } catch { }
                return false;
            }
        }
    }
}

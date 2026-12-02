using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace TrainingApp.Services
{
    public sealed record SoundOptionItem(string Key, string LabelKey, string AssetFileName);

    public sealed class AppSettingsService : INotifyPropertyChanged
    {
        private const string PrefRestSoundEnabled = "Settings_RestSoundEnabled";
        private const string PrefRestSoundVolume = "Settings_RestSoundVolume";
        private const string PrefSelectedSoundKey = "Settings_SelectedSoundKey";
        private const string PrefCustomSoundPath = "Settings_CustomSoundPath";
        private const string PrefCustomSoundName = "Settings_CustomSoundName";

        public const string SoundGymBell = "gym_bell";
        public const string SoundDoubleBeep = "double_beep";
        public const string SoundSoftChime = "soft_chime";
        public const string SoundClassicAlarm = "classic_alarm";
        public const string SoundCustom = "custom";

        public static IReadOnlyList<SoundOptionItem> BuiltInSounds { get; } = new List<SoundOptionItem>
        {
            new(SoundGymBell, "Settings_ToneGymBell", "sound_gym_bell.wav"),
            new(SoundDoubleBeep, "Settings_ToneDoubleBeep", "sound_double_beep.wav"),
            new(SoundSoftChime, "Settings_ToneSoftChime", "sound_soft_chime.wav"),
            new(SoundClassicAlarm, "Settings_ToneClassicAlarm", "alarm.mp3")
        };

        private static AppSettingsService? _instance;
        public static AppSettingsService Instance => _instance ??= new AppSettingsService();

        private bool _restSoundEnabled;
        private double _restSoundVolume;
        private string _selectedSoundKey;
        private string _customSoundPath;
        private string _customSoundName;

        public event PropertyChangedEventHandler? PropertyChanged;

        private AppSettingsService()
        {
            _restSoundEnabled = ReadBool(PrefRestSoundEnabled, true);
            _restSoundVolume = Math.Clamp(ReadDouble(PrefRestSoundVolume, 0.85), 0.1, 1.0);
            _selectedSoundKey = NormalizeSoundKey(ReadString(PrefSelectedSoundKey, SoundGymBell));
            _customSoundPath = ReadString(PrefCustomSoundPath, string.Empty);
            _customSoundName = ReadString(PrefCustomSoundName, string.Empty);
        }

        public bool RestSoundEnabled
        {
            get => _restSoundEnabled;
            set
            {
                if (_restSoundEnabled != value)
                {
                    _restSoundEnabled = value;
                    WriteBool(PrefRestSoundEnabled, value);
                    OnPropertyChanged(nameof(RestSoundEnabled));
                }
            }
        }

        public double RestSoundVolume
        {
            get => _restSoundVolume;
            set
            {
                double clamped = Math.Clamp(value, 0.1, 1.0);
                if (Math.Abs(_restSoundVolume - clamped) > 0.001)
                {
                    _restSoundVolume = clamped;
                    WriteDouble(PrefRestSoundVolume, clamped);
                    OnPropertyChanged(nameof(RestSoundVolume));
                }
            }
        }

        public string SelectedSoundKey
        {
            get => _selectedSoundKey;
            set
            {
                string normalized = NormalizeSoundKey(value);
                if (!string.Equals(_selectedSoundKey, normalized, StringComparison.Ordinal))
                {
                    _selectedSoundKey = normalized;
                    WriteString(PrefSelectedSoundKey, normalized);
                    OnPropertyChanged(nameof(SelectedSoundKey));
                }
            }
        }

        public string CustomSoundPath
        {
            get => _customSoundPath;
            set
            {
                string next = value ?? string.Empty;
                if (!string.Equals(_customSoundPath, next, StringComparison.Ordinal))
                {
                    _customSoundPath = next;
                    WriteString(PrefCustomSoundPath, next);
                    OnPropertyChanged(nameof(CustomSoundPath));
                }
            }
        }

        public string CustomSoundName
        {
            get => _customSoundName;
            set
            {
                string next = value ?? string.Empty;
                if (!string.Equals(_customSoundName, next, StringComparison.Ordinal))
                {
                    _customSoundName = next;
                    WriteString(PrefCustomSoundName, next);
                    OnPropertyChanged(nameof(CustomSoundName));
                }
            }
        }

        private static string NormalizeSoundKey(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return SoundGymBell;

            string key = raw.Trim().ToLowerInvariant();
            if (key == SoundCustom)
                return SoundCustom;

            foreach (var item in BuiltInSounds)
            {
                if (string.Equals(item.Key, key, StringComparison.Ordinal))
                    return item.Key;
            }

            return SoundGymBell;
        }

        private void OnPropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        private static bool ReadBool(string key, bool fallback)
        {
            try { return Preferences.Default.Get(key, fallback); }
            catch { return fallback; }
        }

        private static void WriteBool(string key, bool value)
        {
            try { Preferences.Default.Set(key, value); }
            catch { }
        }

        private static double ReadDouble(string key, double fallback)
        {
            try { return Preferences.Default.Get(key, fallback); }
            catch { return fallback; }
        }

        private static void WriteDouble(string key, double value)
        {
            try { Preferences.Default.Set(key, value); }
            catch { }
        }

        private static string ReadString(string key, string fallback)
        {
            try { return Preferences.Default.Get(key, fallback); }
            catch { return fallback; }
        }

        private static void WriteString(string key, string value)
        {
            try { Preferences.Default.Set(key, value); }
            catch { }
        }
    }
}

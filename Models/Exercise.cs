using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text.Json.Serialization;
using TrainingApp.Services;

namespace TrainingApp.Models
{
    /// <summary>
    /// Representa un ejercicio configurable con soporte bilingüe (ES/EN) y caché local de GIF.
    /// </summary>
    public class Exercise : INotifyPropertyChanged
    {
        private bool _isSelected;
        private int _addedInRoutineCount;
        private int _series = 4;
        private bool _isReps = true;
        private int _reps = 12;
        private int _countDown = 60;
        private string _localGifPath = string.Empty;
        private string? _seriesInputText;
        private string? _targetInputText;

        public string ExerciseId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public string NameEs { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;
        public string DescriptionEn { get; set; } = string.Empty;
        public string DescriptionEs { get; set; } = string.Empty;

        public string Group { get; set; } = string.Empty;
        public string Muscle { get; set; } = string.Empty;
        public List<string> SecondaryMuscles { get; set; } = new();

        [JsonPropertyName("Difficulty")]
        public string Difficulty { get; set; } = string.Empty;

        [JsonIgnore]
        public string Dificulty
        {
            get => Difficulty;
            set => Difficulty = value;
        }

        public string Image { get; set; } = string.Empty;
        public string Equipment { get; set; } = string.Empty;

        [JsonIgnore]
        public bool NeedsDetailHydration { get; set; }

        public string LocalGifPath
        {
            get => _localGifPath;
            set
            {
                string next = value ?? string.Empty;
                if (!string.Equals(_localGifPath, next, StringComparison.Ordinal))
                {
                    _localGifPath = next;
                    OnPropertyChanged(nameof(LocalGifPath));
                    OnPropertyChanged(nameof(ResolvedMediaSource));
                }
            }
        }

        public int Series
        {
            get => _series;
            set
            {
                if (_series != value)
                {
                    _series = value;
                    _seriesInputText = null;
                    OnPropertyChanged(nameof(Series));
                    OnPropertyChanged(nameof(SeriesInputText));
                    OnPropertyChanged(nameof(TargetSummary));
                }
            }
        }

        [JsonIgnore]
        public string SeriesInputText
        {
            get => _seriesInputText ?? _series.ToString(CultureInfo.InvariantCulture);
            set
            {
                _seriesInputText = value ?? string.Empty;
                if (int.TryParse(_seriesInputText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                {
                    int clamped = Math.Clamp(parsed, 1, 20);
                    if (_series != clamped)
                    {
                        _series = clamped;
                        OnPropertyChanged(nameof(Series));
                        OnPropertyChanged(nameof(TargetSummary));
                    }
                }
                OnPropertyChanged(nameof(SeriesInputText));
            }
        }

        public bool IsReps
        {
            get => _isReps;
            set
            {
                if (_isReps != value)
                {
                    _isReps = value;
                    if (_isReps && _reps <= 0) _reps = 12;
                    if (!_isReps && _countDown < 5) _countDown = 45;
                    _targetInputText = null;
                    OnPropertyChanged(nameof(IsReps));
                    OnPropertyChanged(nameof(IsTimeBased));
                    OnPropertyChanged(nameof(ModeToggleText));
                    OnPropertyChanged(nameof(AmountUnitLabel));
                    OnPropertyChanged(nameof(TargetAmount));
                    OnPropertyChanged(nameof(TargetInputText));
                    OnPropertyChanged(nameof(TargetDisplay));
                    OnPropertyChanged(nameof(TargetSummary));
                    OnPropertyChanged(nameof(SingleSetTarget));
                }
            }
        }

        public int Reps
        {
            get => _reps;
            set
            {
                if (_reps != value)
                {
                    _reps = value;
                    if (_isReps) _targetInputText = null;
                    OnPropertyChanged(nameof(Reps));
                    OnPropertyChanged(nameof(TargetAmount));
                    OnPropertyChanged(nameof(TargetInputText));
                    OnPropertyChanged(nameof(TargetDisplay));
                    OnPropertyChanged(nameof(TargetSummary));
                    OnPropertyChanged(nameof(SingleSetTarget));
                }
            }
        }

        public int CountDown
        {
            get => _countDown;
            set
            {
                if (_countDown != value)
                {
                    _countDown = value;
                    if (!_isReps) _targetInputText = null;
                    OnPropertyChanged(nameof(CountDown));
                    OnPropertyChanged(nameof(TargetAmount));
                    OnPropertyChanged(nameof(TargetInputText));
                    OnPropertyChanged(nameof(TargetDisplay));
                    OnPropertyChanged(nameof(TargetSummary));
                    OnPropertyChanged(nameof(SingleSetTarget));
                }
            }
        }

        [JsonIgnore]
        public bool IsTimeBased
        {
            get => !IsReps;
            set => IsReps = !value;
        }

        [JsonIgnore]
        public int TargetAmount
        {
            get => IsReps ? Reps : CountDown;
            set
            {
                if (IsReps)
                    Reps = value;
                else
                    CountDown = value;
            }
        }

        [JsonIgnore]
        public string TargetInputText
        {
            get => _targetInputText ?? TargetAmount.ToString(CultureInfo.InvariantCulture);
            set
            {
                _targetInputText = value ?? string.Empty;
                if (int.TryParse(_targetInputText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                {
                    if (IsReps)
                    {
                        int clamped = Math.Clamp(parsed, 1, 200);
                        if (_reps != clamped)
                        {
                            _reps = clamped;
                            OnPropertyChanged(nameof(Reps));
                            OnPropertyChanged(nameof(TargetAmount));
                            OnPropertyChanged(nameof(TargetDisplay));
                            OnPropertyChanged(nameof(TargetSummary));
                            OnPropertyChanged(nameof(SingleSetTarget));
                        }
                    }
                    else
                    {
                        int clamped = Math.Clamp(parsed, 5, 600);
                        if (_countDown != clamped)
                        {
                            _countDown = clamped;
                            OnPropertyChanged(nameof(CountDown));
                            OnPropertyChanged(nameof(TargetAmount));
                            OnPropertyChanged(nameof(TargetDisplay));
                            OnPropertyChanged(nameof(TargetSummary));
                            OnPropertyChanged(nameof(SingleSetTarget));
                        }
                    }
                }
                OnPropertyChanged(nameof(TargetInputText));
            }
        }

        public bool TryCommitInputTexts(out string errorKey)
        {
            errorKey = string.Empty;

            if (_seriesInputText != null)
            {
                if (!int.TryParse(_seriesInputText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int s) || s < 1 || s > 20)
                {
                    errorKey = "Builder_ValidationSeries";
                    return false;
                }
                _series = s;
                _seriesInputText = null;
                OnPropertyChanged(nameof(Series));
                OnPropertyChanged(nameof(SeriesInputText));
            }

            if (_targetInputText != null)
            {
                if (!int.TryParse(_targetInputText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int amt))
                {
                    errorKey = IsReps ? "Builder_ValidationReps" : "Builder_ValidationSecs";
                    return false;
                }
                if (IsReps)
                {
                    if (amt < 1 || amt > 200)
                    {
                        errorKey = "Builder_ValidationReps";
                        return false;
                    }
                    _reps = amt;
                }
                else
                {
                    if (amt < 5 || amt > 600)
                    {
                        errorKey = "Builder_ValidationSecs";
                        return false;
                    }
                    _countDown = amt;
                }
                _targetInputText = null;
                OnPropertyChanged(nameof(Reps));
                OnPropertyChanged(nameof(CountDown));
                OnPropertyChanged(nameof(TargetAmount));
                OnPropertyChanged(nameof(TargetInputText));
            }

            OnPropertyChanged(nameof(TargetDisplay));
            OnPropertyChanged(nameof(TargetSummary));
            OnPropertyChanged(nameof(SingleSetTarget));
            return true;
        }

        [JsonIgnore]
        public string ModeToggleText => IsReps
            ? LocalizationService.Instance["Unit_Reps"]
            : LocalizationService.Instance["Unit_Secs"];

        [JsonIgnore]
        public string AmountUnitLabel => IsReps
            ? LocalizationService.Instance["Builder_AmountRepsLabel"]
            : LocalizationService.Instance["Builder_AmountSecsLabel"];

        [JsonIgnore]
        public string DisplayName
        {
            get
            {
                string lang = LocalizationService.Instance.CurrentLanguage;
                string en = !string.IsNullOrWhiteSpace(NameEn) ? NameEn : Name;
                string? es = !string.IsNullOrWhiteSpace(NameEs)
                    ? NameEs
                    : (string.IsNullOrWhiteSpace(NameEn) ? Name : null);
                return ExerciseTranslator.FormatExerciseName(en, es, lang);
            }
        }

        [JsonIgnore]
        public string DisplayDescription
        {
            get
            {
                string lang = LocalizationService.Instance.CurrentLanguage;
                string? en = !string.IsNullOrWhiteSpace(DescriptionEn) ? DescriptionEn : null;
                string? es = !string.IsNullOrWhiteSpace(DescriptionEs)
                    ? DescriptionEs
                    : (!string.IsNullOrWhiteSpace(Description) ? Description : null);
                return ExerciseTranslator.FormatInstructions(null, en, es, lang);
            }
        }

        [JsonIgnore]
        public string DisplayGroup => ExerciseTranslator.TranslateBodyPart(Group, LocalizationService.Instance.CurrentLanguage);

        [JsonIgnore]
        public string DisplayMuscle => ExerciseTranslator.TranslateMuscle(Muscle, LocalizationService.Instance.CurrentLanguage);

        [JsonIgnore]
        public string DisplayEquipment => ExerciseTranslator.TranslateEquipment(Equipment, LocalizationService.Instance.CurrentLanguage);

        [JsonIgnore]
        public string DisplayDifficulty => ExerciseTranslator.TranslateDifficulty(Difficulty, LocalizationService.Instance.CurrentLanguage);

        [JsonIgnore]
        public string MuscleAndEquipmentLine => LocalizationService.Instance.Format("Builder_MuscleEquipmentFormat", DisplayMuscle, DisplayEquipment);

        [JsonIgnore]
        public string TargetDisplay
        {
            get
            {
                var loc = LocalizationService.Instance;
                return IsReps
                    ? $"{Reps} {loc["Unit_Reps"]}"
                    : $"{CountDown} {loc["Unit_Secs"]}";
            }
        }

        [JsonIgnore]
        public string TargetSummary
        {
            get
            {
                int safeSeries = Math.Clamp(Series, 1, 20);
                return $"{safeSeries} × {TargetDisplay}";
            }
        }

        [JsonIgnore]
        public string SingleSetTarget
        {
            get
            {
                var loc = LocalizationService.Instance;
                return IsReps
                    ? $"{Reps} {loc["Unit_RepsFull"]}"
                    : $"{CountDown} {loc["Unit_SecsFull"]}";
            }
        }

        [JsonIgnore]
        public ImageSource ResolvedMediaSource
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(LocalGifPath) && File.Exists(LocalGifPath))
                {
                    return ImageSource.FromFile(LocalGifPath);
                }

                if (!string.IsNullOrWhiteSpace(Image) && Uri.TryCreate(Image, UriKind.Absolute, out Uri? uri) &&
                    (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                {
                    return ImageSource.FromUri(uri);
                }

                return ImageSource.FromFile("time.svg");
            }
        }

        [JsonIgnore]
        public int AddedInRoutineCount
        {
            get => _addedInRoutineCount;
            set
            {
                if (_addedInRoutineCount != value)
                {
                    _addedInRoutineCount = value;
                    OnPropertyChanged(nameof(AddedInRoutineCount));
                    OnPropertyChanged(nameof(HasAddedBadge));
                    OnPropertyChanged(nameof(AddedBadgeText));
                }
            }
        }

        [JsonIgnore]
        public bool HasAddedBadge => _addedInRoutineCount > 0;

        [JsonIgnore]
        public string AddedBadgeText => _addedInRoutineCount > 0
            ? LocalizationService.Instance.Format("Builder_AddedBadge", _addedInRoutineCount)
            : string.Empty;

        [JsonIgnore]
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged(nameof(IsSelected));
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public void NormalizeTargets()
        {
            Series = Math.Clamp(Series, 1, 20);
            if (IsReps)
            {
                Reps = Reps <= 0 ? 12 : Math.Clamp(Reps, 1, 200);
            }
            else
            {
                Reps = Math.Clamp(Reps, 0, 200);
            }
            CountDown = Math.Clamp(CountDown, 5, 600);
            _seriesInputText = null;
            _targetInputText = null;
            OnPropertyChanged(nameof(SeriesInputText));
            OnPropertyChanged(nameof(TargetInputText));
            if (string.IsNullOrWhiteSpace(Name))
            {
                Name = !string.IsNullOrWhiteSpace(NameEs) ? NameEs : NameEn;
            }
        }

        public void NotifyLocalizationChanged()
        {
            OnPropertyChanged(nameof(DisplayName));
            OnPropertyChanged(nameof(DisplayDescription));
            OnPropertyChanged(nameof(DisplayGroup));
            OnPropertyChanged(nameof(DisplayMuscle));
            OnPropertyChanged(nameof(DisplayEquipment));
            OnPropertyChanged(nameof(DisplayDifficulty));
            OnPropertyChanged(nameof(MuscleAndEquipmentLine));
            OnPropertyChanged(nameof(ModeToggleText));
            OnPropertyChanged(nameof(AmountUnitLabel));
            OnPropertyChanged(nameof(TargetDisplay));
            OnPropertyChanged(nameof(TargetSummary));
            OnPropertyChanged(nameof(SingleSetTarget));
            OnPropertyChanged(nameof(AddedBadgeText));
        }

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public Exercise Clone()
        {
            return new Exercise
            {
                ExerciseId = ExerciseId,
                Name = Name,
                NameEn = NameEn,
                NameEs = NameEs,
                Description = Description,
                DescriptionEn = DescriptionEn,
                DescriptionEs = DescriptionEs,
                Group = Group,
                Muscle = Muscle,
                SecondaryMuscles = SecondaryMuscles != null ? new List<string>(SecondaryMuscles) : new List<string>(),
                Difficulty = Difficulty,
                Image = Image,
                Equipment = Equipment,
                LocalGifPath = LocalGifPath,
                NeedsDetailHydration = NeedsDetailHydration,
                Series = Series,
                IsReps = IsReps,
                Reps = Reps,
                CountDown = CountDown
            };
        }
    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text.Json.Serialization;
using TrainingApp.Services;

namespace TrainingApp.Models
{
    public class Routine : INotifyPropertyChanged
    {
        private string _id = Guid.NewGuid().ToString("N");
        private string _name = string.Empty;
        private int _restingTime = 60;
        private List<Exercise> _exercises = new();
        private bool _isOfflineReady;

        public string Id
        {
            get => string.IsNullOrWhiteSpace(_id) ? (_id = Guid.NewGuid().ToString("N")) : _id;
            set => _id = string.IsNullOrWhiteSpace(value) ? Guid.NewGuid().ToString("N") : value;
        }

        public string Name
        {
            get => _name;
            set
            {
                string next = value ?? string.Empty;
                if (!string.Equals(_name, next, StringComparison.Ordinal))
                {
                    _name = next;
                    OnPropertyChanged(nameof(Name));
                }
            }
        }

        public int RestingTime
        {
            get => _restingTime;
            set
            {
                int clamped = Math.Clamp(value, 5, 600);
                if (_restingTime != clamped)
                {
                    _restingTime = clamped;
                    OnPropertyChanged(nameof(RestingTime));
                }
            }
        }

        public List<Exercise> Exercises
        {
            get => _exercises;
            set
            {
                _exercises = value ?? new List<Exercise>();
                OnPropertyChanged(nameof(Exercises));
            }
        }

        [JsonIgnore]
        public bool IsOfflineReady
        {
            get => _isOfflineReady;
            set
            {
                if (_isOfflineReady != value)
                {
                    _isOfflineReady = value;
                    OnPropertyChanged(nameof(IsOfflineReady));
                    OnPropertyChanged(nameof(OfflineStatusText));
                }
            }
        }

        [JsonIgnore]
        public string OfflineStatusText => IsOfflineReady
            ? LocalizationService.Instance["Home_OfflineReady"]
            : LocalizationService.Instance["Home_OfflinePending"];

        public event PropertyChangedEventHandler? PropertyChanged;

        public Routine()
        {
            _exercises = new List<Exercise>();
        }

        public void NotifyLocalizationChanged()
        {
            OnPropertyChanged(nameof(OfflineStatusText));
            foreach (var ex in Exercises)
            {
                ex.NotifyLocalizationChanged();
            }
        }

        public Routine Clone()
        {
            return new Routine
            {
                Id = Id,
                Name = Name,
                RestingTime = RestingTime,
                Exercises = Exercises.Select(e => e.Clone()).ToList(),
                IsOfflineReady = IsOfflineReady
            };
        }

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TrainingApp.Models;
using TrainingApp.Services;

namespace TrainingApp.Controllers
{
    public class RoutinesController
    {
        private static RoutinesController? _instance;
        public static RoutinesController Instance => _instance ??= new RoutinesController();

        private List<Routine> _routines = new();
        private Routine? _currentRoutine;
        private Routine? _editingRoutine;
        private Routine? _sharingRoutine;
        private bool _loaded;

        public List<Routine> Routines
        {
            get => _routines;
            set => _routines = value ?? new List<Routine>();
        }

        public Routine? CurrentRoutine
        {
            get => _currentRoutine;
            set => _currentRoutine = value;
        }

        public Routine? EditingRoutine
        {
            get => _editingRoutine;
            set => _editingRoutine = value;
        }

        public Routine? SharingRoutine
        {
            get => _sharingRoutine;
            set => _sharingRoutine = value;
        }

        private RoutinesController()
        {
        }

        public event Action? OnRoutinesUpdate;

        public async Task SaveOrUpdateRoutineAsync(Routine routine, string? customFilePath = null)
        {
            if (routine == null)
                return;

            routine.RestingTime = Math.Clamp(routine.RestingTime, 5, 600);
            foreach (var ex in routine.Exercises)
            {
                ex.NormalizeTargets();
            }

            int existingIndex = _routines.FindIndex(r => string.Equals(r.Id, routine.Id, StringComparison.Ordinal));
            if (existingIndex >= 0)
            {
                bool wasCurrent = _currentRoutine != null && string.Equals(_currentRoutine.Id, routine.Id, StringComparison.Ordinal);
                _routines[existingIndex] = routine;
                if (wasCurrent)
                {
                    _currentRoutine = routine;
                }
            }
            else
            {
                _routines.Add(routine);
            }

            await RoutinesDataService.SaveRoutines(_routines, customFilePath);
            OnRoutinesUpdate?.Invoke();
        }

        public async Task AddRoutineAsync(Routine routine)
        {
            await SaveOrUpdateRoutineAsync(routine);
        }

        public void AddRoutine(Routine routine)
        {
            _ = SaveOrUpdateRoutineAsync(routine);
        }

        public async Task DeleteRoutineAsync(Routine routine, string? customFilePath = null)
        {
            if (routine == null)
                return;

            int index = _routines.FindIndex(r => ReferenceEquals(r, routine) || string.Equals(r.Id, routine.Id, StringComparison.Ordinal));
            if (index >= 0)
            {
                var target = _routines[index];
                _routines.RemoveAt(index);

                if (_currentRoutine != null &&
                    (ReferenceEquals(_currentRoutine, target) || string.Equals(_currentRoutine.Id, target.Id, StringComparison.Ordinal)))
                {
                    _currentRoutine = null;
                }

                await RoutinesDataService.SaveRoutines(_routines, customFilePath);
                OnRoutinesUpdate?.Invoke();
            }
        }

        public void DeleteRoutine(Routine routine)
        {
            _ = DeleteRoutineAsync(routine);
        }

        public void SetCurrentRoutine(Routine routine)
        {
            _currentRoutine = routine;
            OnRoutinesUpdate?.Invoke();
        }

        public async Task LoadRoutines(bool forceReload = false, string? customFilePath = null)
        {
            if (_loaded && !forceReload && string.IsNullOrEmpty(customFilePath))
                return;

            _routines = await RoutinesDataService.ReadRoutines(customFilePath);
            _loaded = true;
            OnRoutinesUpdate?.Invoke();
        }

        public async Task RestoreDefaultsAsync(string? customFilePath = null)
        {
            _routines = await RoutinesDataService.LoadDefaultSeedRoutinesAsync();
            _loaded = true;
            await RoutinesDataService.SaveRoutines(_routines, customFilePath);
            OnRoutinesUpdate?.Invoke();
        }

        public void NotifyLocalizationChanged()
        {
            foreach (var routine in _routines)
            {
                routine.NotifyLocalizationChanged();
            }

            _currentRoutine?.NotifyLocalizationChanged();
            OnRoutinesUpdate?.Invoke();
        }
    }
}

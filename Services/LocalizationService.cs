using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace TrainingApp.Services
{
    public sealed class LocalizationService : INotifyPropertyChanged
    {
        private const string LanguagePreferenceKey = "AppLanguage";
        private static LocalizationService? _instance;
        private string _currentLanguage;

        public static LocalizationService Instance => _instance ??= new LocalizationService();

        public event PropertyChangedEventHandler? PropertyChanged;
        public event Action? OnLanguageChanged;

        private LocalizationService()
        {
            _currentLanguage = ReadSavedLanguage();
        }

        public string CurrentLanguage
        {
            get => _currentLanguage;
            set => SetLanguage(value);
        }

        public bool IsSpanish => string.Equals(_currentLanguage, "es", StringComparison.OrdinalIgnoreCase);

        public string this[string key]
        {
            get
            {
                if (string.IsNullOrWhiteSpace(key))
                    return string.Empty;

                var activeMap = IsSpanish ? EsStrings : EnStrings;
                if (activeMap.TryGetValue(key, out string? value))
                    return value;

                if (EsStrings.TryGetValue(key, out string? fallbackEs))
                    return fallbackEs;

                return key;
            }
        }

        public string Format(string key, params object[] args)
        {
            string template = this[key];
            try
            {
                return string.Format(template, args);
            }
            catch
            {
                return template;
            }
        }

        public void SetLanguage(string? languageCode)
        {
            string normalized = NormalizeLanguage(languageCode);
            bool changed = !string.Equals(_currentLanguage, normalized, StringComparison.OrdinalIgnoreCase);
            _currentLanguage = normalized;
            SaveLanguage(normalized);

            if (changed)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item"));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
                OnLanguageChanged?.Invoke();
            }
        }

        private static string NormalizeLanguage(string? code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return "es";

            string trimmed = code.Trim().ToLowerInvariant();
            return trimmed.StartsWith("en", StringComparison.Ordinal) ? "en" : "es";
        }

        private static string ReadSavedLanguage()
        {
            try
            {
                string saved = Preferences.Default.Get(LanguagePreferenceKey, "es");
                return NormalizeLanguage(saved);
            }
            catch
            {
                return "es";
            }
        }

        private static void SaveLanguage(string lang)
        {
            try
            {
                Preferences.Default.Set(LanguagePreferenceKey, lang);
            }
            catch
            {
                // Ignorar en entornos de prueba sin host empaquetado
            }
        }

        private static readonly Dictionary<string, string> EsStrings = new(StringComparer.OrdinalIgnoreCase)
        {
            // Common
            ["Common_Ok"] = "OK",
            ["Common_Cancel"] = "Cancelar",
            ["Common_Delete"] = "Eliminar",
            ["Common_Edit"] = "Editar",
            ["Common_Save"] = "Guardar",
            ["Common_Close"] = "Cerrar",
            ["Common_Error"] = "Error",
            ["Common_Warning"] = "Aviso",
            ["Common_Validation"] = "Validación",
            ["Common_Success"] = "Éxito",
            ["Common_Continue"] = "Continuar",
            ["Common_Finish"] = "Finalizar",
            ["Common_Start"] = "Iniciar",
            ["Common_Language"] = "Idioma",
            ["Common_Spanish"] = "Español",
            ["Common_English"] = "English",

            // Units
            ["Unit_Sets"] = "Series",
            ["Unit_Set"] = "Serie",
            ["Unit_Reps"] = "Reps",
            ["Unit_RepsFull"] = "Repeticiones",
            ["Unit_Secs"] = "Segs",
            ["Unit_SecsFull"] = "Segundos",
            ["Unit_RestLabel"] = "Descanso: ",
            ["Unit_RestSuffix"] = " segs",

            // Tabs
            ["Tab_Home"] = "Inicio",
            ["Tab_Train"] = "Entrenar",
            ["Tab_Profile"] = "Perfil",
            ["Tab_Settings"] = "Ajustes",

            // HomePage
            ["Home_Title"] = "Inicio",
            ["Home_WelcomePrefix"] = "Bienvenido, @",
            ["Home_Subtitle"] = "Es hora de desafiar tus límites",
            ["Home_YourRoutines"] = "Tus Rutinas",
            ["Home_ExercisesHeader"] = "Ejercicios:",
            ["Home_TrainButton"] = "Entrenar",
            ["Home_EditButton"] = "Editar",
            ["Home_ShareButton"] = "Compartir",
            ["Home_ScanQrButton"] = "QR",
            ["Home_DeleteButton"] = "Eliminar",
            ["Home_DeleteConfirmTitle"] = "Eliminar rutina",
            ["Home_DeleteConfirmMessage"] = "¿Seguro que deseas eliminar la rutina '{0}'?",
            ["Home_OfflineReady"] = "GIFs listos offline ✓",
            ["Home_OfflinePending"] = "Cacheando GIFs para uso offline...",
            ["Home_EmptyTitle"] = "Aún no tienes rutinas",
            ["Home_EmptySubtitle"] = "Crea tu primera rutina personalizada o restaura las rutinas iniciales.",
            ["Home_CreateFirstButton"] = "Crear Rutina",
            ["Home_RestoreDefaultsButton"] = "Restaurar rutinas base",

            // CreateRoutinePage / Builder
            ["Builder_TitleCreate"] = "Nueva Rutina",
            ["Builder_TitleEdit"] = "Editar Rutina",
            ["Builder_TabCatalog"] = "Catálogo",
            ["Builder_TabRoutine"] = "Mi Rutina ({0})",
            ["Builder_SearchPlaceholder"] = "Buscar ejercicio (ej. bench, press, squat)...",
            ["Builder_SearchOnlineButton"] = "Buscar nube",
            ["Builder_LoadMoreButton"] = "Cargar más ejercicios de la nube",
            ["Builder_LoadingCatalog"] = "Cargando ejercicios...",
            ["Builder_OfflineNotice"] = "Modo sin conexión: mostrando catálogo local y caché guardada.",
            ["Builder_PreviewButton"] = "Ver GIF",
            ["Builder_AddButton"] = "+ Agregar",
            ["Builder_AddedBadge"] = "En rutina ({0})",
            ["Builder_RoutineNameLabel"] = "Nombre de la rutina",
            ["Builder_RoutineNamePlaceholder"] = "Ej. Día de Pierna",
            ["Builder_RestTimeLabel"] = "Descanso entre series (segundos)",
            ["Builder_RestTimePlaceholder"] = "Ej. 60",
            ["Builder_SetsLabel"] = "Series",
            ["Builder_ModeLabel"] = "Modo",
            ["Builder_AmountRepsLabel"] = "Reps",
            ["Builder_AmountSecsLabel"] = "Segs",
            ["Builder_EmptySelected"] = "Todavía no has agregado ejercicios. Explora el Catálogo y toca '+ Agregar'.",
            ["Builder_SaveButton"] = "Guardar Rutina",
            ["Builder_UpdateButton"] = "Actualizar Rutina",
            ["Builder_ValidationName"] = "Ingrese un nombre para la rutina.",
            ["Builder_ValidationRest"] = "Ingrese un tiempo de descanso válido (entre 5 y 600 segundos).",
            ["Builder_ValidationExercises"] = "Agregue al menos un ejercicio a la rutina.",
            ["Builder_ValidationSeries"] = "Las series de cada ejercicio deben estar entre 1 y 20.",
            ["Builder_ValidationReps"] = "Las repeticiones de cada ejercicio deben estar entre 1 y 200.",
            ["Builder_ValidationSecs"] = "La duración de cada ejercicio por tiempo debe estar entre 5 y 600 segundos.",
            ["Builder_SavedSuccess"] = "La rutina '{0}' fue guardada correctamente.",
            ["User_ValidationAge"] = "La edad debe estar entre 13 y 90 años.",
            ["User_ValidationHeight"] = "Ingrese una altura válida entre 100 y 240 cm.",
            ["User_ValidationWeight"] = "Ingrese un peso válido entre 30 y 250 kg.",
            ["Builder_PreviewInstructions"] = "Instrucciones",
            ["Builder_FilterAll"] = "Todos",
            ["Builder_MuscleEquipmentFormat"] = "{0} • {1}",

            // TrainingPage
            ["Training_Title"] = "Entrenar",
            ["Training_Ready"] = "¿Listo para Empezar?",
            ["Training_SelectPrompt"] = "Selecciona una rutina desde Inicio para comenzar",
            ["Training_StartButton"] = "Iniciar",
            ["Training_NoRoutineAlert"] = "Primero selecciona una rutina con ejercicios desde Inicio.",

            // WorkoutPage
            ["Workout_Title"] = "Entrenamiento",
            ["Workout_Ready"] = "¿Listo para Entrenar?",
            ["Workout_NoRoutine"] = "No hay una rutina seleccionada",
            ["Workout_ImReady"] = "Estoy Listo",
            ["Workout_Start"] = "Empezar",
            ["Workout_SetProgress"] = "Serie {0} de {1}",
            ["Workout_ExerciseProgress"] = "Ejercicio {0} de {1}",
            ["Workout_RestTitle"] = "Descanso",
            ["Workout_RestSubtitle"] = "Prepárate para la siguiente serie",
            ["Workout_RestNextExercise"] = "Siguiente: {0} — Serie {1} de {2}",
            ["Workout_Add15s"] = "+15s",
            ["Workout_SkipRest"] = "Saltar descanso",
            ["Workout_FinishSet"] = "Terminar serie",
            ["Workout_Completed"] = "¡Rutina Completada!",
            ["Workout_BackHome"] = "Volver al Inicio",

            // SettingsPage
            ["Settings_Title"] = "Configuración",
            ["Settings_Subtitle"] = "Personaliza el idioma y las alertas de tus entrenamientos",
            ["Settings_LanguageSection"] = "Idioma de la aplicación",
            ["Settings_SoundSection"] = "Sonido al finalizar el descanso",
            ["Settings_SoundEnabledLabel"] = "Emitir sonido al terminar descanso",
            ["Settings_SoundVolumeLabel"] = "Volumen ({0}%)",
            ["Settings_SoundToneLabel"] = "Tono de alerta",
            ["Settings_ToneGymBell"] = "Campana de gimnasio",
            ["Settings_ToneDoubleBeep"] = "Doble pitido deportivo",
            ["Settings_ToneSoftChime"] = "Acorde suave",
            ["Settings_ToneClassicAlarm"] = "Alarma clásica",
            ["Settings_ToneCustom"] = "Audio personalizado",
            ["Settings_ToneCustomSubtitle"] = "Archivo: {0}",
            ["Settings_ChooseCustomAudio"] = "Elegir audio del dispositivo",
            ["Settings_TestSound"] = "Probar",
            ["Settings_PickAudioTitle"] = "Selecciona un sonido (.mp3, .wav, .m4a)",
            ["Settings_CustomAudioSaved"] = "Sonido personalizado guardado correctamente.",
            ["Settings_CustomAudioError"] = "No se pudo cargar el archivo de audio: {0}",

            // ShareRoutinePage
            ["Share_Title"] = "Compartir Rutina",
            ["Share_ScanHint"] = "Escanea este código QR desde otro teléfono o comparte el código / imagen",
            ["Share_RoutineSummary"] = "{0} ejercicios • Descanso {1}s",
            ["Share_WhatsAppButton"] = "Compartir Texto / Enviar a...",
            ["Share_ImageButton"] = "Compartir Imagen QR",
            ["Share_CopyButton"] = "Copiar Código",
            ["Share_CodeBoxLabel"] = "Código compartible de la rutina:",
            ["Share_CopiedSuccess"] = "Código de rutina copiado al portapapeles.",
            ["Share_WhatsAppMessageTemplate"] = "💪 Te comparto mi rutina \"{0}\" en TrainingApp ({1} ejercicios, descanso {2}s).\n\nCopia este mensaje y pégalo en TrainingApp → QR, o ábrelo aquí:\n{3}",

            // ScanRoutinePage
            ["Scan_Title"] = "Importar Rutina QR",
            ["Scan_CameraHint"] = "Apunta la cámara al código QR de la rutina",
            ["Scan_CameraUnavailable"] = "Cámara no disponible o sin permiso. Puedes importar desde una imagen QR o pegar el mensaje de WhatsApp.",
            ["Scan_PastePlaceholder"] = "Pega aquí el link o mensaje de WhatsApp (TR1_...)",
            ["Scan_PasteClipboardButton"] = "Pegar de WhatsApp",
            ["Scan_PickImageButton"] = "Leer Imagen QR",
            ["Scan_DecodeButton"] = "Leer Código",
            ["Scan_InvalidPayload"] = "No se encontró una rutina válida de TrainingApp en ese código QR o texto.",
            ["Scan_PreviewHeader"] = "Rutina detectada",
            ["Scan_ImportButton"] = "Guardar en Mis Rutinas",
            ["Scan_ScanAgainButton"] = "Escanear otro",
            ["Scan_ImportSuccess"] = "La rutina '{0}' fue agregada a tus rutinas.",
            ["Scan_PickQrImageTitle"] = "Selecciona una imagen con código QR",

            // ProfilePage (AppShell)
            ["Profile_Title"] = "Perfil",
            ["Profile_YourProfile"] = "Tu Perfil",
            ["Profile_Weight"] = "Peso",
            ["Profile_Age"] = "Edad",
            ["Profile_Height"] = "Altura",
            ["Profile_FullName"] = "Nombre Completo",
            ["Profile_Username"] = "Nombre de Usuario",
            ["Profile_Email"] = "Correo Electrónico",
            ["Profile_WeightKg"] = "Peso (Kg)",
            ["Profile_HeightCm"] = "Altura (Cm)",
            ["Profile_EditProgress"] = "Editar Progreso",
            ["Profile_SaveProgress"] = "Guardar Progreso",
            ["Profile_ProgressUpdated"] = "Progreso actualizado exitosamente.",
            ["Profile_PickImageTitle"] = "Selecciona una nueva imagen de perfil",
            ["Profile_ImageError"] = "No se pudo actualizar la imagen: {0}",
            ["Profile_InvalidName"] = "Ingrese un nombre válido (solo letras y espacios).",
            ["Profile_EmptyUsername"] = "El nombre de usuario no puede estar vacío.",
            ["Profile_InvalidEmail"] = "Ingrese un correo electrónico válido (ejemplo@dominio.com).",
            ["Profile_LanguageSection"] = "Idioma de la aplicación",

            // Setup Flow
            ["Setup_StartupLine1"] = "La constancia es",
            ["Setup_StartupLine2"] = "la clave del progreso.",
            ["Setup_StartupLine3"] = "¡No te rindas!",
            ["Setup_StartupQuote"] = "El trabajo duro vence al talento cuando el talento no quiere trabajar duro",
            ["Setup_GenderTitle"] = "Género",
            ["Setup_GenderQuestion"] = "¿Cuál es tu Género?",
            ["Setup_GenderSubtitle"] = "Ingresa tu género para mayor personalización de rutinas",
            ["Setup_BodyTitle"] = "Datos Físicos",
            ["Setup_BodyQuestion"] = "¿Cómo es tu Cuerpo?",
            ["Setup_BodySubtitle"] = "¡Veamos tu progreso a lo largo del tiempo!",
            ["Setup_AgeQuestion"] = "¿Cuál es tu Edad?",
            ["Setup_AgePlaceholder"] = "Edad (13 - 90)",
            ["Setup_HeightQuestion"] = "¿Cuál es tu Altura? (Cm)",
            ["Setup_HeightPlaceholder"] = "Estatura en cm (ej. 175)",
            ["Setup_WeightQuestionKg"] = "¿Cuál es tu Peso? (KG)",
            ["Setup_WeightQuestionLb"] = "¿Cuál es tu Peso? (LB)",
            ["Setup_WeightPlaceholder"] = "Peso",
            ["Setup_UnitButtonKg"] = "Unidad: KG (toca para LB)",
            ["Setup_UnitButtonLb"] = "Unidad: LB (toca para KG)",
            ["Setup_BodyMissingData"] = "Debes ingresar todos los datos para continuar.",
            ["Setup_GoalTitle"] = "Objetivo",
            ["Setup_GoalQuestion"] = "¿Cuál es tu Objetivo?",
            ["Setup_GoalSubtitle"] = "¡Los objetivos son el mapa, pero la disciplina es el motor que te lleva a alcanzarlos!",
            ["Setup_GoalLoseWeight"] = "Perder Peso 🏃‍♂️",
            ["Setup_GoalGainMuscle"] = "Ganar Músculo 💪",
            ["Setup_GoalFunctional"] = "Funcional ❤️‍🩹",
            ["Setup_GoalValidation"] = "Seleccione un objetivo que englobe de forma general los suyos.",
            ["Setup_LevelTitle"] = "Nivel",
            ["Setup_LevelQuestion"] = "¿En qué nivel de entrenamiento estás?",
            ["Setup_LevelSubtitle"] = "Ayúdanos a conocer tu nivel para una mejor experiencia al entrenar.",
            ["Setup_LevelBeginner"] = "Principiante",
            ["Setup_LevelIntermediate"] = "Intermedio",
            ["Setup_LevelAdvanced"] = "Avanzado",
            ["Setup_LevelValidation"] = "Selecciona tu nivel de entrenamiento para continuar.",
            ["Setup_ProfileHeading"] = "¡Llena tu Perfil!",
            ["Setup_ProfileSubtitle"] = "Llenemos unos datos antes de finalizar con el proceso.",
            ["Setup_ProfileMissingData"] = "Debe completar todos los campos para continuar."
        };

        private static readonly Dictionary<string, string> EnStrings = new(StringComparer.OrdinalIgnoreCase)
        {
            // Common
            ["Common_Ok"] = "OK",
            ["Common_Cancel"] = "Cancel",
            ["Common_Delete"] = "Delete",
            ["Common_Edit"] = "Edit",
            ["Common_Save"] = "Save",
            ["Common_Close"] = "Close",
            ["Common_Error"] = "Error",
            ["Common_Warning"] = "Notice",
            ["Common_Validation"] = "Validation",
            ["Common_Success"] = "Success",
            ["Common_Continue"] = "Continue",
            ["Common_Finish"] = "Finish",
            ["Common_Start"] = "Start",
            ["Common_Language"] = "Language",
            ["Common_Spanish"] = "Español",
            ["Common_English"] = "English",

            // Units
            ["Unit_Sets"] = "Sets",
            ["Unit_Set"] = "Set",
            ["Unit_Reps"] = "Reps",
            ["Unit_RepsFull"] = "Reps",
            ["Unit_Secs"] = "Secs",
            ["Unit_SecsFull"] = "Seconds",
            ["Unit_RestLabel"] = "Rest: ",
            ["Unit_RestSuffix"] = " secs",

            // Tabs
            ["Tab_Home"] = "Home",
            ["Tab_Train"] = "Train",
            ["Tab_Profile"] = "Profile",
            ["Tab_Settings"] = "Settings",

            // HomePage
            ["Home_Title"] = "Home",
            ["Home_WelcomePrefix"] = "Welcome, @",
            ["Home_Subtitle"] = "Time to challenge your limits",
            ["Home_YourRoutines"] = "Your Routines",
            ["Home_ExercisesHeader"] = "Exercises:",
            ["Home_TrainButton"] = "Train",
            ["Home_EditButton"] = "Edit",
            ["Home_ShareButton"] = "Share",
            ["Home_ScanQrButton"] = "QR",
            ["Home_DeleteButton"] = "Delete",
            ["Home_DeleteConfirmTitle"] = "Delete routine",
            ["Home_DeleteConfirmMessage"] = "Are you sure you want to delete '{0}'?",
            ["Home_OfflineReady"] = "GIFs ready offline ✓",
            ["Home_OfflinePending"] = "Caching GIFs for offline use...",
            ["Home_EmptyTitle"] = "No routines yet",
            ["Home_EmptySubtitle"] = "Create your first custom routine or restore the starter routines.",
            ["Home_CreateFirstButton"] = "Create Routine",
            ["Home_RestoreDefaultsButton"] = "Restore default routines",

            // CreateRoutinePage / Builder
            ["Builder_TitleCreate"] = "New Routine",
            ["Builder_TitleEdit"] = "Edit Routine",
            ["Builder_TabCatalog"] = "Catalog",
            ["Builder_TabRoutine"] = "My Routine ({0})",
            ["Builder_SearchPlaceholder"] = "Search exercise (e.g. bench, squat, curl)...",
            ["Builder_SearchOnlineButton"] = "Search Cloud",
            ["Builder_LoadMoreButton"] = "Load more exercises from cloud",
            ["Builder_LoadingCatalog"] = "Loading exercises...",
            ["Builder_OfflineNotice"] = "Offline mode: showing local catalog and saved cache.",
            ["Builder_PreviewButton"] = "View GIF",
            ["Builder_AddButton"] = "+ Add",
            ["Builder_AddedBadge"] = "In routine ({0})",
            ["Builder_RoutineNameLabel"] = "Routine name",
            ["Builder_RoutineNamePlaceholder"] = "e.g. Leg Day",
            ["Builder_RestTimeLabel"] = "Rest between sets (seconds)",
            ["Builder_RestTimePlaceholder"] = "e.g. 60",
            ["Builder_SetsLabel"] = "Sets",
            ["Builder_ModeLabel"] = "Mode",
            ["Builder_AmountRepsLabel"] = "Reps",
            ["Builder_AmountSecsLabel"] = "Secs",
            ["Builder_EmptySelected"] = "No exercises added yet. Browse the Catalog and tap '+ Add'.",
            ["Builder_SaveButton"] = "Save Routine",
            ["Builder_UpdateButton"] = "Update Routine",
            ["Builder_ValidationName"] = "Please enter a name for the routine.",
            ["Builder_ValidationRest"] = "Please enter a valid rest time (between 5 and 600 seconds).",
            ["Builder_ValidationExercises"] = "Add at least one exercise to the routine.",
            ["Builder_ValidationSeries"] = "Sets for each exercise must be between 1 and 20.",
            ["Builder_ValidationReps"] = "Reps for each exercise must be between 1 and 200.",
            ["Builder_ValidationSecs"] = "Duration for each timed exercise must be between 5 and 600 seconds.",
            ["Builder_SavedSuccess"] = "Routine '{0}' was saved successfully.",
            ["User_ValidationAge"] = "Age must be between 13 and 90 years.",
            ["User_ValidationHeight"] = "Enter a valid height between 100 and 240 cm.",
            ["User_ValidationWeight"] = "Enter a valid weight between 30 and 250 kg.",
            ["Builder_PreviewInstructions"] = "Instructions",
            ["Builder_FilterAll"] = "All",
            ["Builder_MuscleEquipmentFormat"] = "{0} • {1}",

            // TrainingPage
            ["Training_Title"] = "Train",
            ["Training_Ready"] = "Ready to Start?",
            ["Training_SelectPrompt"] = "Select a routine from Home to begin",
            ["Training_StartButton"] = "Start",
            ["Training_NoRoutineAlert"] = "First select a routine with exercises from Home.",

            // WorkoutPage
            ["Workout_Title"] = "Workout",
            ["Workout_Ready"] = "Ready to Train?",
            ["Workout_NoRoutine"] = "No routine selected",
            ["Workout_ImReady"] = "I'm Ready",
            ["Workout_Start"] = "Start",
            ["Workout_SetProgress"] = "Set {0} of {1}",
            ["Workout_ExerciseProgress"] = "Exercise {0} of {1}",
            ["Workout_RestTitle"] = "Rest",
            ["Workout_RestSubtitle"] = "Get ready for the next set",
            ["Workout_RestNextExercise"] = "Up next: {0} — Set {1} of {2}",
            ["Workout_Add15s"] = "+15s",
            ["Workout_SkipRest"] = "Skip rest",
            ["Workout_FinishSet"] = "Finish set",
            ["Workout_Completed"] = "Workout Completed!",
            ["Workout_BackHome"] = "Back to Home",

            // SettingsPage
            ["Settings_Title"] = "Settings",
            ["Settings_Subtitle"] = "Customize app language and workout alert sounds",
            ["Settings_LanguageSection"] = "App Language",
            ["Settings_SoundSection"] = "Rest Timer Sound",
            ["Settings_SoundEnabledLabel"] = "Play sound when rest ends",
            ["Settings_SoundVolumeLabel"] = "Volume ({0}%)",
            ["Settings_SoundToneLabel"] = "Alert tone",
            ["Settings_ToneGymBell"] = "Gym Bell",
            ["Settings_ToneDoubleBeep"] = "Sport Double Beep",
            ["Settings_ToneSoftChime"] = "Soft Chime",
            ["Settings_ToneClassicAlarm"] = "Classic Alarm",
            ["Settings_ToneCustom"] = "Custom Audio",
            ["Settings_ToneCustomSubtitle"] = "File: {0}",
            ["Settings_ChooseCustomAudio"] = "Choose audio from device",
            ["Settings_TestSound"] = "Test",
            ["Settings_PickAudioTitle"] = "Select a sound file (.mp3, .wav, .m4a)",
            ["Settings_CustomAudioSaved"] = "Custom alert sound saved successfully.",
            ["Settings_CustomAudioError"] = "Could not load audio file: {0}",

            // ShareRoutinePage
            ["Share_Title"] = "Share Routine",
            ["Share_ScanHint"] = "Scan this QR code from another phone or share the code / image",
            ["Share_RoutineSummary"] = "{0} exercises • Rest {1}s",
            ["Share_WhatsAppButton"] = "Share Text / Send to...",
            ["Share_ImageButton"] = "Share QR Image",
            ["Share_CopyButton"] = "Copy Code",
            ["Share_CodeBoxLabel"] = "Shareable routine code:",
            ["Share_CopiedSuccess"] = "Routine code copied to clipboard.",
            ["Share_WhatsAppMessageTemplate"] = "💪 I'm sharing my \"{0}\" workout routine in TrainingApp ({1} exercises, {2}s rest).\n\nCopy this message and paste it in TrainingApp → QR, or open:\n{3}",

            // ScanRoutinePage
            ["Scan_Title"] = "Import QR Routine",
            ["Scan_CameraHint"] = "Point your camera at a routine QR code",
            ["Scan_CameraUnavailable"] = "Camera unavailable or permission denied. You can import from a QR image or paste a WhatsApp message.",
            ["Scan_PastePlaceholder"] = "Paste WhatsApp link or message here (TR1_...)",
            ["Scan_PasteClipboardButton"] = "Paste from WhatsApp",
            ["Scan_PickImageButton"] = "Read QR Image",
            ["Scan_DecodeButton"] = "Read Code",
            ["Scan_InvalidPayload"] = "No valid TrainingApp routine was found in that QR code or text.",
            ["Scan_PreviewHeader"] = "Routine detected",
            ["Scan_ImportButton"] = "Save to My Routines",
            ["Scan_ScanAgainButton"] = "Scan another",
            ["Scan_ImportSuccess"] = "Routine '{0}' was added to your routines.",
            ["Scan_PickQrImageTitle"] = "Select an image containing a QR code",

            // ProfilePage (AppShell)
            ["Profile_Title"] = "Profile",
            ["Profile_YourProfile"] = "Your Profile",
            ["Profile_Weight"] = "Weight",
            ["Profile_Age"] = "Age",
            ["Profile_Height"] = "Height",
            ["Profile_FullName"] = "Full Name",
            ["Profile_Username"] = "Username",
            ["Profile_Email"] = "Email Address",
            ["Profile_WeightKg"] = "Weight (Kg)",
            ["Profile_HeightCm"] = "Height (Cm)",
            ["Profile_EditProgress"] = "Edit Progress",
            ["Profile_SaveProgress"] = "Save Progress",
            ["Profile_ProgressUpdated"] = "Progress updated successfully.",
            ["Profile_PickImageTitle"] = "Choose a new profile picture",
            ["Profile_ImageError"] = "Could not update image: {0}",
            ["Profile_InvalidName"] = "Enter a valid name (letters and spaces only).",
            ["Profile_EmptyUsername"] = "Username cannot be empty.",
            ["Profile_InvalidEmail"] = "Enter a valid email address (example@domain.com).",
            ["Profile_LanguageSection"] = "App Language",

            // Setup Flow
            ["Setup_StartupLine1"] = "Consistency is",
            ["Setup_StartupLine2"] = "the key to progress.",
            ["Setup_StartupLine3"] = "Never give up!",
            ["Setup_StartupQuote"] = "Hard work beats talent when talent doesn't work hard",
            ["Setup_GenderTitle"] = "Gender",
            ["Setup_GenderQuestion"] = "What is your Gender?",
            ["Setup_GenderSubtitle"] = "Select your gender to personalize your training experience",
            ["Setup_BodyTitle"] = "Body Stats",
            ["Setup_BodyQuestion"] = "What are your Body Stats?",
            ["Setup_BodySubtitle"] = "Let's track your progress over time!",
            ["Setup_AgeQuestion"] = "What is your Age?",
            ["Setup_AgePlaceholder"] = "Age (13 - 90)",
            ["Setup_HeightQuestion"] = "What is your Height? (Cm)",
            ["Setup_HeightPlaceholder"] = "Height in cm (e.g. 175)",
            ["Setup_WeightQuestionKg"] = "What is your Weight? (KG)",
            ["Setup_WeightQuestionLb"] = "What is your Weight? (LB)",
            ["Setup_WeightPlaceholder"] = "Weight",
            ["Setup_UnitButtonKg"] = "Unit: KG (tap for LB)",
            ["Setup_UnitButtonLb"] = "Unit: LB (tap for KG)",
            ["Setup_BodyMissingData"] = "Please fill in all fields to continue.",
            ["Setup_GoalTitle"] = "Goal",
            ["Setup_GoalQuestion"] = "What is your Goal?",
            ["Setup_GoalSubtitle"] = "Goals are the map, but discipline is the engine that gets you there!",
            ["Setup_GoalLoseWeight"] = "Lose Weight 🏃‍♂️",
            ["Setup_GoalGainMuscle"] = "Build Muscle 💪",
            ["Setup_GoalFunctional"] = "Functional ❤️‍🩹",
            ["Setup_GoalValidation"] = "Select a goal that best matches your objective.",
            ["Setup_LevelTitle"] = "Level",
            ["Setup_LevelQuestion"] = "What is your training level?",
            ["Setup_LevelSubtitle"] = "Help us know your level for a better workout experience.",
            ["Setup_LevelBeginner"] = "Beginner",
            ["Setup_LevelIntermediate"] = "Intermediate",
            ["Setup_LevelAdvanced"] = "Advanced",
            ["Setup_LevelValidation"] = "Select your training level to continue.",
            ["Setup_ProfileHeading"] = "Complete Your Profile!",
            ["Setup_ProfileSubtitle"] = "Let's fill in a few details before finishing setup.",
            ["Setup_ProfileMissingData"] = "Please complete all fields to continue."
        };
    }
}

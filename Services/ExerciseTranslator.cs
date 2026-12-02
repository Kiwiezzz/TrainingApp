using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace TrainingApp.Services
{
    public static class ExerciseTranslator
    {
        private static readonly Dictionary<string, (string Es, string En)> BodyPartMap = new(StringComparer.OrdinalIgnoreCase)
        {
            ["chest"] = ("Pecho", "Chest"),
            ["pecho"] = ("Pecho", "Chest"),
            ["back"] = ("Espalda", "Back"),
            ["espalda"] = ("Espalda", "Back"),
            ["upper legs"] = ("Piernas (Muslos)", "Upper Legs"),
            ["piernas"] = ("Piernas (Muslos)", "Upper Legs"),
            ["lower legs"] = ("Pantorrillas", "Lower Legs"),
            ["pantorrillas"] = ("Pantorrillas", "Lower Legs"),
            ["shoulders"] = ("Hombros", "Shoulders"),
            ["hombros"] = ("Hombros", "Shoulders"),
            ["upper arms"] = ("Brazos", "Upper Arms"),
            ["brazos"] = ("Brazos", "Upper Arms"),
            ["biceps"] = ("Brazos", "Upper Arms"),
            ["triceps"] = ("Brazos", "Upper Arms"),
            ["lower arms"] = ("Antebrazos", "Lower Arms"),
            ["antebrazos"] = ("Antebrazos", "Lower Arms"),
            ["waist"] = ("Abdominales", "Core / Waist"),
            ["abdominales"] = ("Abdominales", "Core / Waist"),
            ["cardio"] = ("Cardio", "Cardio"),
            ["neck"] = ("Cuello", "Neck"),
            ["cuello"] = ("Cuello", "Neck")
        };

        private static readonly Dictionary<string, (string Es, string En)> MuscleMap = new(StringComparer.OrdinalIgnoreCase)
        {
            ["pectorals"] = ("Pectorales", "Pectorals"),
            ["pectoral mayor"] = ("Pectoral mayor", "Pectorals"),
            ["pectoral superior"] = ("Pectoral superior", "Upper Pectorals"),
            ["lats"] = ("Dorsales", "Lats"),
            ["upper back"] = ("Espalda alta", "Upper Back"),
            ["traps"] = ("Trapecio", "Traps"),
            ["spine"] = ("Zona lumbar", "Lower Back"),
            ["erector spinae"] = ("Erectores espinales", "Erector Spinae"),
            ["delts"] = ("Deltoides", "Deltoids"),
            ["deltoids"] = ("Deltoides", "Deltoids"),
            ["deltoides"] = ("Deltoides", "Deltoids"),
            ["biceps"] = ("Bíceps", "Biceps"),
            ["triceps"] = ("Tríceps", "Triceps"),
            ["forearms"] = ("Antebrazos", "Forearms"),
            ["quads"] = ("Cuádriceps", "Quads"),
            ["quadriceps"] = ("Cuádriceps", "Quadriceps"),
            ["hamstrings"] = ("Isquiotibiales", "Hamstrings"),
            ["glutes"] = ("Glúteos", "Glutes"),
            ["calves"] = ("Pantorrillas", "Calves"),
            ["adductors"] = ("Aductores", "Adductors"),
            ["abductors"] = ("Abductores", "Abductors"),
            ["abs"] = ("Abdominales", "Abs"),
            ["abdominals"] = ("Abdominales", "Abdominals"),
            ["abdominales"] = ("Abdominales", "Abs"),
            ["obliques"] = ("Oblicuos", "Obliques"),
            ["serratus anterior"] = ("Serrato anterior", "Serratus Anterior"),
            ["cardiovascular system"] = ("Sistema cardiovascular", "Cardiovascular System"),
            ["levator scapulae"] = ("Elevador de la escápula", "Levator Scapulae"),
            ["hip flexors"] = ("Flexores de cadera", "Hip Flexors")
        };

        private static readonly Dictionary<string, (string Es, string En)> EquipmentMap = new(StringComparer.OrdinalIgnoreCase)
        {
            ["body weight"] = ("Peso corporal", "Bodyweight"),
            ["bodyweight"] = ("Peso corporal", "Bodyweight"),
            ["ninguno"] = ("Peso corporal", "Bodyweight"),
            ["barbell"] = ("Barra", "Barbell"),
            ["barra"] = ("Barra", "Barbell"),
            ["dumbbell"] = ("Mancuernas", "Dumbbell"),
            ["mancuernas"] = ("Mancuernas", "Dumbbell"),
            ["cable"] = ("Polea", "Cable"),
            ["poleas"] = ("Polea", "Cable"),
            ["kettlebell"] = ("Pesa rusa (Kettlebell)", "Kettlebell"),
            ["ez barbell"] = ("Barra Z", "EZ Barbell"),
            ["smith machine"] = ("Máquina Smith", "Smith Machine"),
            ["leverage machine"] = ("Máquina guiada", "Leverage Machine"),
            ["sled machine"] = ("Prensa / Trineo", "Sled Machine"),
            ["band"] = ("Banda elástica", "Resistance Band"),
            ["resistance band"] = ("Banda elástica", "Resistance Band"),
            ["rope"] = ("Cuerda", "Rope"),
            ["assisted"] = ("Asistido", "Assisted"),
            ["medicine ball"] = ("Balón medicinal", "Medicine Ball"),
            ["stability ball"] = ("Pelota suiza", "Stability Ball"),
            ["bosu ball"] = ("Bosu", "BOSU Ball"),
            ["weighted"] = ("Con lastre", "Weighted"),
            ["olympic barbell"] = ("Barra olímpica", "Olympic Barbell"),
            ["trap bar"] = ("Barra hexagonal", "Trap Bar"),
            ["roller"] = ("Rueda abdominal", "Ab Roller"),
            ["wheel roller"] = ("Rueda abdominal", "Wheel Roller"),
            ["stationary bike"] = ("Bicicleta estática", "Stationary Bike"),
            ["elliptical machine"] = ("Elíptica", "Elliptical Machine"),
            ["stepmill machine"] = ("Escaladora", "Stepmill"),
            ["barras paralelas"] = ("Barras paralelas", "Parallel Bars"),
            ["banco plano con barra"] = ("Banco plano con barra", "Flat Bench & Barbell"),
            ["banco inclinado con mancuernas"] = ("Banco inclinado con mancuernas", "Incline Bench & Dumbbells")
        };

        private static readonly Dictionary<string, (string Es, string En)> DifficultyMap = new(StringComparer.OrdinalIgnoreCase)
        {
            ["beginner"] = ("Principiante", "Beginner"),
            ["principiante"] = ("Principiante", "Beginner"),
            ["intermediate"] = ("Intermedio", "Intermediate"),
            ["intermedio"] = ("Intermedio", "Intermediate"),
            ["advanced"] = ("Avanzado", "Advanced"),
            ["avanzado"] = ("Avanzado", "Advanced")
        };

        private static readonly (string Pattern, string Replacement)[] PhraseReplacementsEs =
        {
            (@"\bincline bench press\b", "press de banca inclinado"),
            (@"\bdecline bench press\b", "press de banca declinado"),
            (@"\bbench press\b", "press de banca"),
            (@"\bshoulder press\b", "press de hombros"),
            (@"\bmilitary press\b", "press militar"),
            (@"\boverhead press\b", "press sobre la cabeza"),
            (@"\bleg press\b", "prensa de piernas"),
            (@"\bchest press\b", "press de pecho"),
            (@"\bpush[\-\s]?ups?\b", "flexiones"),
            (@"\bpull[\-\s]?ups?\b", "dominadas"),
            (@"\bchin[\-\s]?ups?\b", "dominadas supinas"),
            (@"\blat pulldown\b", "jalón al pecho"),
            (@"\bpulldown\b", "jalón en polea"),
            (@"\bpushdown\b", "extensión en polea"),
            (@"\bdeadlift\b", "peso muerto"),
            (@"\bromanian deadlift\b", "peso muerto rumano"),
            (@"\bfront squat\b", "sentadilla frontal"),
            (@"\bbulgarian split squat\b", "sentadilla búlgara"),
            (@"\bsquat\b", "sentadilla"),
            (@"\blunges?\b", "estocadas"),
            (@"\bhip thrust\b", "empuje de cadera"),
            (@"\bglute bridge\b", "puente de glúteos"),
            (@"\bcalf raise\b", "elevación de talones"),
            (@"\blateral raise\b", "elevación lateral"),
            (@"\bfront raise\b", "elevación frontal"),
            (@"\brear delt fly\b", "aperturas posteriores"),
            (@"\bchest fly\b", "aperturas de pecho"),
            (@"\bfly\b", "aperturas"),
            (@"\btriceps? extension\b", "extensión de tríceps"),
            (@"\bleg extension\b", "extensión de cuádriceps"),
            (@"\bleg curl\b", "curl femoral"),
            (@"\bhammer curl\b", "curl martillo"),
            (@"\bpreacher curl\b", "curl predicador"),
            (@"\bbiceps? curl\b", "curl de bíceps"),
            (@"\bcurl\b", "curl"),
            (@"\bbent[\-\s]?over row\b", "remo inclinado"),
            (@"\bseated row\b", "remo sentado"),
            (@"\bupright row\b", "remo al mentón"),
            (@"\brow\b", "remo"),
            (@"\bchest dip\b", "fondos en paralelas"),
            (@"\bdips?\b", "fondos"),
            (@"\bshrugs?\b", "encogimientos"),
            (@"\bface pull\b", "jalón a la cara"),
            (@"\bmountain climbers?\b", "escaladores"),
            (@"\brussian twist\b", "giro ruso"),
            (@"\bhanging leg raise\b", "elevación de piernas colgado"),
            (@"\bleg raise\b", "elevación de piernas"),
            (@"\bfront plank\b", "plancha frontal"),
            (@"\bside plank\b", "plancha lateral"),
            (@"\bplank\b", "plancha"),
            (@"\bcrunch(es)?\b", "abdominales crunch"),
            (@"\bsit[\-\s]?ups?\b", "abdominales"),
            (@"\bburpees?\b", "burpees"),
            (@"\bjumping jacks?\b", "saltos de tijera"),
            (@"\bbarbell\b", "con barra"),
            (@"\bez[\-\s]?bar\b", "con barra Z"),
            (@"\bdumbbell\b", "con mancuernas"),
            (@"\bcable\b", "en polea"),
            (@"\bkettlebell\b", "con kettlebell"),
            (@"\bsmith\b", "en máquina Smith"),
            (@"\bband\b", "con banda elástica"),
            (@"\bseated\b", "sentado"),
            (@"\bstanding\b", "de pie"),
            (@"\blying\b", "acostado"),
            (@"\bincline\b", "inclinado"),
            (@"\bdecline\b", "declinado"),
            (@"\bclose[\-\s]?grip\b", "agarre cerrado"),
            (@"\bwide[\-\s]?grip\b", "agarre ancho"),
            (@"\bone[\-\s]?arm\b", "a un brazo"),
            (@"\bsingle[\-\s]?leg\b", "a una pierna"),
            (@"\boverhead\b", "sobre la cabeza"),
            (@"\breverse\b", "inverso"),
            (@"\bweighted\b", "con lastre")
        };

        public static string TranslateBodyPart(string? rawBodyPart, string lang)
        {
            if (string.IsNullOrWhiteSpace(rawBodyPart))
                return IsSpanish(lang) ? "General" : "General";

            string key = rawBodyPart.Trim();
            if (BodyPartMap.TryGetValue(key, out var pair))
                return IsSpanish(lang) ? pair.Es : pair.En;

            return ToTitleCase(key);
        }

        public static string TranslateMuscle(string? rawMuscle, string lang)
        {
            if (string.IsNullOrWhiteSpace(rawMuscle))
                return IsSpanish(lang) ? "General" : "General";

            string key = rawMuscle.Trim();
            if (MuscleMap.TryGetValue(key, out var pair))
                return IsSpanish(lang) ? pair.Es : pair.En;

            return ToTitleCase(key);
        }

        public static string TranslateEquipment(string? rawEquipment, string lang)
        {
            if (string.IsNullOrWhiteSpace(rawEquipment))
                return IsSpanish(lang) ? "Peso corporal" : "Bodyweight";

            string key = rawEquipment.Trim();
            if (EquipmentMap.TryGetValue(key, out var pair))
                return IsSpanish(lang) ? pair.Es : pair.En;

            return ToTitleCase(key);
        }

        public static string TranslateDifficulty(string? rawDifficulty, string lang)
        {
            if (string.IsNullOrWhiteSpace(rawDifficulty))
                return IsSpanish(lang) ? "Intermedio" : "Intermediate";

            string key = rawDifficulty.Trim();
            if (DifficultyMap.TryGetValue(key, out var pair))
                return IsSpanish(lang) ? pair.Es : pair.En;

            return ToTitleCase(key);
        }

        public static string FormatExerciseName(string? rawNameEn, string? explicitNameEs, string lang)
        {
            bool es = IsSpanish(lang);

            if (es && !string.IsNullOrWhiteSpace(explicitNameEs))
                return explicitNameEs.Trim();

            if (!es && !string.IsNullOrWhiteSpace(rawNameEn))
                return ToTitleCase(rawNameEn.Trim());

            string source = !string.IsNullOrWhiteSpace(rawNameEn)
                ? rawNameEn.Trim()
                : (explicitNameEs?.Trim() ?? string.Empty);

            if (string.IsNullOrWhiteSpace(source))
                return string.Empty;

            if (!es)
                return ToTitleCase(source);

            string translated = source.ToLowerInvariant();
            foreach (var (pattern, replacement) in PhraseReplacementsEs)
            {
                translated = Regex.Replace(translated, pattern, replacement, RegexOptions.IgnoreCase);
            }

            translated = Regex.Replace(translated, @"\s+", " ").Trim();
            translated = ReorderLeadingSpanishModifier(translated);
            return CapitalizeFirst(translated);
        }

        public static string FormatInstructions(
            IEnumerable<string>? stepsEn,
            string? explicitDescEn,
            string? explicitDescEs,
            string lang)
        {
            bool es = IsSpanish(lang);
            if (es && !string.IsNullOrWhiteSpace(explicitDescEs))
                return explicitDescEs.Trim();

            if (!es && !string.IsNullOrWhiteSpace(explicitDescEn))
                return explicitDescEn.Trim();

            if (stepsEn != null)
            {
                var cleaned = stepsEn
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Select((s, idx) => CleanStepLine(s, idx + 1))
                    .ToList();

                if (cleaned.Count > 0)
                    return string.Join(Environment.NewLine, cleaned);
            }

            if (!string.IsNullOrWhiteSpace(explicitDescEs))
                return explicitDescEs.Trim();

            if (!string.IsNullOrWhiteSpace(explicitDescEn))
                return explicitDescEn.Trim();

            return es ? "Mantén una técnica controlada durante todo el movimiento." : "Maintain controlled form throughout the movement.";
        }

        private static string CleanStepLine(string rawStep, int fallbackNumber)
        {
            string trimmed = rawStep.Trim();
            var match = Regex.Match(trimmed, @"^Step\s*:\s*(\d+)\s*(.*)$", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                return $"{match.Groups[1].Value}. {match.Groups[2].Value.Trim()}";
            }

            if (Regex.IsMatch(trimmed, @"^\d+\.\s"))
                return trimmed;

            return $"{fallbackNumber}. {trimmed}";
        }

        private static string ReorderLeadingSpanishModifier(string text)
        {
            string[] modifiers =
            {
                "con barra z ",
                "con barra ",
                "con mancuernas ",
                "en polea ",
                "con kettlebell ",
                "en máquina smith ",
                "con banda elástica "
            };

            foreach (string mod in modifiers)
            {
                if (text.StartsWith(mod, StringComparison.OrdinalIgnoreCase) && text.Length > mod.Length)
                {
                    string rest = text[mod.Length..].Trim();
                    string trimmedMod = mod.Trim();
                    return $"{rest} {trimmedMod}";
                }
            }

            return text;
        }

        private static bool IsSpanish(string? lang)
        {
            return string.IsNullOrWhiteSpace(lang) || lang.Trim().StartsWith("es", StringComparison.OrdinalIgnoreCase);
        }

        private static string ToTitleCase(string input)
        {
            var words = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < words.Length; i++)
            {
                string w = words[i];
                if (w.Length == 0) continue;
                words[i] = char.ToUpper(w[0], CultureInfo.InvariantCulture) + (w.Length > 1 ? w[1..].ToLower(CultureInfo.InvariantCulture) : string.Empty);
            }
            return string.Join(' ', words);
        }

        private static string CapitalizeFirst(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;

            return char.ToUpper(input[0], CultureInfo.CurrentCulture) + (input.Length > 1 ? input[1..] : string.Empty);
        }
    }
}

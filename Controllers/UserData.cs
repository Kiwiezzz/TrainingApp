using System;
using System.Globalization;
using System.Text.RegularExpressions;
using TrainingApp.Enums;
using TrainingApp.Models;

namespace TrainingApp.Controllers
{
    internal class UserData
    {
        static UserData? instance;
        bool userCreated = false;
        User user = null!;

        public event Action? OnUserUpdate;

        public static UserData Instance => instance ??= new UserData();

        public bool UserCreated => userCreated;
        public User User => user;

        UserData()
        {
            LoadData();
        }

        internal void LoadData()
        {
            bool.TryParse(Preferences.Get("UserCreated", "false"), out userCreated);
            string name = Preferences.Get("Name", "");
            string username = Preferences.Get("Username", "");
            string email = Preferences.Get("Email", "");

            string _gender = Preferences.Get("Gender", "Male");
            if (!Enum.TryParse(_gender, ignoreCase: true, out UserGender gender))
                gender = UserGender.Male;

            int.TryParse(Preferences.Get("Age", "0"), out int age);
            int.TryParse(Preferences.Get("Height", "0"), out int height);
            int.TryParse(Preferences.Get("Weight", "0"), out int weight);

            string _goal = Preferences.Get("Objetive", "Muscle");
            if (!Enum.TryParse(_goal, ignoreCase: true, out UserGoal goal))
                goal = UserGoal.Muscle;

            string _level = Preferences.Get("Level", "Beginner");
            if (!Enum.TryParse(_level, ignoreCase: true, out UserLevel level))
                level = UserLevel.Beginner;

            string userIconPath = Preferences.Get("UserIcon", "");
            user = new User(name, height, weight, age, gender, email, username, userIconPath, goal, level);
        }

        public void SaveGenderData(UserGender _gender)
        {
            user.Gender = _gender;
            Preferences.Set("Gender", _gender.ToString());
        }

        public void SaveBodyData(int _age, int _height, int _weight)
        {
            user.Age = _age;
            Preferences.Set("Age", _age.ToString(CultureInfo.InvariantCulture));
            user.Height = _height;
            Preferences.Set("Height", _height.ToString(CultureInfo.InvariantCulture));
            user.Weight = _weight;
            Preferences.Set("Weight", _weight.ToString(CultureInfo.InvariantCulture));
            OnUserUpdate?.Invoke();
        }

        public void SaveGoalData(UserGoal _goal)
        {
            user.Goal = _goal;
            Preferences.Set("Objetive", _goal.ToString());
        }

        public void SaveLevelData(UserLevel _level)
        {
            user.Level = _level;
            Preferences.Set("Level", _level.ToString());
        }

        public void SaveIconData(string _iconPath)
        {
            user.UserIconPath = _iconPath;
            Preferences.Set("UserIcon", _iconPath);
            OnUserUpdate?.Invoke();
        }

        public void SaveProfileData(string _name, string _username, string _email)
        {
            user.Name = _name.Trim();
            Preferences.Set("Name", user.Name);
            user.Username = _username.Trim();
            Preferences.Set("Username", user.Username);
            user.Email = _email.Trim();
            Preferences.Set("Email", user.Email);
            userCreated = true;
            Preferences.Set("UserCreated", "true");
            OnUserUpdate?.Invoke();
        }

        public static bool TryParseBodyMetrics(string? ageText, string? heightText, string? weightText, out int age, out int height, out int weight, out string errorMessage)
        {
            age = height = weight = 0;
            errorMessage = string.Empty;

            static bool TryParseMetric(string? raw, out double val)
            {
                val = 0;
                if (string.IsNullOrWhiteSpace(raw)) return false;
                string normalized = raw.Trim().Replace(',', '.');
                return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out val);
            }

            if (!TryParseMetric(ageText, out double dAge) || dAge < 13 || dAge > 90)
            {
                errorMessage = Services.LocalizationService.Instance["User_ValidationAge"];
                return false;
            }

            if (!TryParseMetric(heightText, out double dHeight) || dHeight < 100 || dHeight > 230)
            {
                errorMessage = Services.LocalizationService.Instance["User_ValidationHeight"];
                return false;
            }

            if (!TryParseMetric(weightText, out double dWeight) || dWeight < 30 || dWeight > 180)
            {
                errorMessage = Services.LocalizationService.Instance["User_ValidationWeight"];
                return false;
            }

            age = (int)Math.Round(dAge);
            height = (int)Math.Round(dHeight);
            weight = (int)Math.Round(dWeight);
            return true;
        }

        public static bool IsValidPersonName(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return false;
            return Regex.IsMatch(name.Trim(), @"^[\p{L}\s]+$");
        }

        public static bool IsValidEmail(string? email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            return Regex.IsMatch(email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        }
    }
}

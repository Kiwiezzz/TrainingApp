using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TrainingApp.Enums;

namespace TrainingApp.Models
{
    internal class User : Person
    {
        string email = "";
        string username = "";
        string userIconPath = "";
        UserGoal goal;
        UserLevel level;

        public string Email { get { return email; } set { email = value; OnPropertyChanged(nameof(Email)); } }
        public string Username { get { return username; } set { username = value; OnPropertyChanged(nameof(Username)); } }
        public string UserIconPath { get { return userIconPath; } set { userIconPath = value; OnPropertyChanged(nameof(UserIconPath)); } }
        public UserGoal Goal { get { return goal; } set { goal = value; OnPropertyChanged(nameof(Goal)); } }
        public UserLevel Level { get { return level; } set { level = value; OnPropertyChanged(nameof(Level)); } }

        public User(string _name, int _height, int _weight, int _age, UserGender _gender, string _email, string _username, string _userIconPath, UserGoal _goal, UserLevel _level) : base(_name, _height, _weight, _age, _gender)
        {
            email = _email;
            username = _username;
            userIconPath = _userIconPath;
            goal = _goal;
            level = _level;
        }
    }
}

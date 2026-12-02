using System.ComponentModel;
using TrainingApp.Enums;

namespace TrainingApp.Models
{
    internal class Person : INotifyPropertyChanged
    {
        string name = string.Empty;
        int height;
        int weight;
        int age;
        UserGender gender;

        public string Name { get => name; set { name = value; OnPropertyChanged(nameof(Name)); } }
        public int Height { get => height; set { height = value; OnPropertyChanged(nameof(Height)); } }
        public int Weight { get => weight; set { weight = value; OnPropertyChanged(nameof(Weight)); } }
        public int Age { get => age; set { age = value; OnPropertyChanged(nameof(Age)); } }
        public UserGender Gender { get => gender; set { gender = value; OnPropertyChanged(nameof(Gender)); } }

        public Person(string _name, int _height, int _weight, int _age, UserGender _gender)
        {
            name = _name;
            height = _height;
            weight = _weight;
            age = _age;
            gender = _gender;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}

using System;

namespace TrainingApp.Models
{
    internal class Weight
    {
        bool kg = true;
        float value;

        public bool Kg { get => kg; set => kg = value; }
        public float Value
        {
            get => value;
            set => this.value = (float)Math.Round(value, 1);
        }

        public Weight() { }

        public Weight(bool isKg, float val)
        {
            kg = isKg;
            Value = val;
        }

        public Weight Convert()
        {
            float newValue = kg ? (value * 2.20462f) : (value / 2.20462f);
            return new Weight(!kg, newValue);
        }
    }
}

using System;

namespace TrainingApp.Models
{
    internal class EjerPersonali
    {
        public Exercise? ExerciseItem { get; set; }
        public TimeSpan Tiempo { get; set; }
        public int Repeticiones { get; set; }
        public int Series { get; set; }
    }
}

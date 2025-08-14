namespace FaceApp2.Models
{
    public class ExerciseModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string VideoURL { get; set; } // Путь к видеофайлу
        public int DurationSeconds { get; set; }
    }

    public class ExerciseModelsSessionViewModel
    {
        public int DayId { get; set; }
        public List<ExerciseModel> Exercises { get; set; }
    }
}

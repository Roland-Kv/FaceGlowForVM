namespace FaceApp2.Models
{
    public class ExerciseModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string VideoURL { get; set; }
        public int DurationSeconds { get; set; }
    }

    public class ExerciseModelsSessionViewModel
    {
        public List<ExerciseModel> Exercises { get; set; }
        public int DayId { get; set; }
    }
}

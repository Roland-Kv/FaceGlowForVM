namespace FaceApp2.Models
{
    public class UsersModelForAdmins
    {
        public Guid id { get; set; }

        public string? firstname { get; set; }

        public string? laststname { get; set; }

        public string? email { get; set; }

        public string? role { get; set; }

        public int totalrows { get; set; }
    }
}

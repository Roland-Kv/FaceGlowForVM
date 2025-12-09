namespace FaceApp2.Models
{
    public class AuthenticationResult
    {
        public Guid ClientId { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
        public string Language { get; set; }
        public string ErrorMessage { get; set; }

        public string AccountStatus { get; set; }
    }
}

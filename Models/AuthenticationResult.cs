namespace FaceApp2.Models
{
    public class AuthenticationResult
    {
        public Guid ClientId { get; set; }
        public string Login { get; set; }
        public string Role { get; set; }
        public string ErrorMessage { get; set; }
    }
}

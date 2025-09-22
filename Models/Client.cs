namespace FaceApp2.Models
{
    public class Client
    {
        public Guid Id { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public int Age { get; set; }
        public string Role { get; set; }
        public string PasswordRepeat { get; set; }

        public Client(Guid id = default(Guid))
        {
            if(id == Guid.Empty)
                Id = Guid.NewGuid();
            else
                Id = id;

        }
    }
}

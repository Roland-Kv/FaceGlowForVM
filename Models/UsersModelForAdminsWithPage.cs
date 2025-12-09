namespace FaceApp2.Models
{
    public class UsersModelForAdminsWithPage
    {
        public List<UsersModelForAdmins> Users { get; set; }

        public int Page { get; set; }

        public bool HasNextPage { get; set; }

        public ContainerForModels containerForModels = null;

        public string ErrorMessage { get; set; }
    }
}

using Microsoft.AspNetCore.Mvc;

namespace FaceApp2.Controllers
{
    public class NotHomeController1 : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}

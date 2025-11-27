using FaceApp2.services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;


namespace FaceApp2.Controllers
{
    public class AdminController : Controller
    {
        private readonly AccountService _accountService;

        private readonly CultureService _cultureService;

        private readonly SendCodeOnMale _sendCodeOnMale;

        private readonly ILogger<AccountController> _logger;

        public AdminController(AccountService accountService, ILogger<AccountController> logger, CultureService cultureService, SendCodeOnMale sendCodeOnMale)
        {
            this._cultureService = cultureService;
            this._accountService = accountService;
            this._logger = logger;
            this._sendCodeOnMale = sendCodeOnMale;
        }
        // GET: AdminController

        [Authorize]
        public async Task<IActionResult> OnAdminControlPanel() 
        {
            Console.WriteLine("Метод OnAdminControlPanel вызван!");
            _logger.LogInformation("Метод OnAdminControlPanel вызван!");

            // ClaimTypes.Role это не строка "Role", а закодированная тема. Чтобы получить нужно использовать User.FindFirst(ClaimTypes.Role);
            // А не User.FindFirst("Role"); Ведь когда ты её создавал, ты делал так: new Claim(ClaimTypes.Role, "Admin")
            Claim claim = User.FindFirst(ClaimTypes.Role);

            // Проверка роли не считается изменением состояния сервера. Так как ты в базе уже был авторизован(онлайн) при переходе на это вью. Поэтому это GET метод.
            if (claim == null || claim.Value != "Admin")
            {
                Console.WriteLine($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод OnAdminControlPanel");
                _logger.LogWarning($"Попытка не санкционированного входа oт пользователя, { User.Identity?.Name} Метод OnAdminControlPanel");

                return View("~/Views/Exercises/MyIndex.cshtml"); // здесь надо return RedirectToAction("OnMyIndex", "Home");
                // Пользователь будет перенаправлен, а не просто увидит страницу MyIndex.
                // LogOut удаляет сессионные куки, т.е. состояние пользователя, а здесь пользователь не изменял состояние, он просто пытался открыть страницу.
                // LogOut имеет смысл только если хочешь принудительно завершить сессию для нарушителя. Обычно это делают только для подозрительных действий,
                // например, подозрительная активность

            }


            return View("~/Views/Profiles/AdminControlPanel.cshtml");
        }




        // GET: AdminController/Details/5
        public ActionResult Details(int id)
        {
            return View();
        }

        // GET: AdminController/Create
        public ActionResult Create()
        {
            return View();
        }

        // POST: AdminController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }

        // GET: AdminController/Edit/5
        public ActionResult Edit(int id)
        {
            return View();
        }

        // POST: AdminController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(int id, IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }

        // GET: AdminController/Delete/5
        public ActionResult Delete(int id)
        {
            return View();
        }

        // POST: AdminController/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id, IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }
    }
}

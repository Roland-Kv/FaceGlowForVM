using FaceApp2.Models;
using FaceApp2.services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.Security.Claims;


namespace FaceApp2.Controllers
{
    public class AdminController : Controller
    {
        private readonly AdminActionsService _adminActionsService;

        private readonly CultureService _cultureService;

        private readonly SendCodeOnMale _sendCodeOnMale;

        private readonly ILogger<AccountController> _logger;

        private readonly AccountService _accountService;

        public AdminController(AdminActionsService adminActionsService, ILogger<AccountController> logger, CultureService cultureService, SendCodeOnMale sendCodeOnMale, AccountService accountService)
        {
            this._cultureService = cultureService;
            this._adminActionsService = adminActionsService;
            this._logger = logger;
            this._sendCodeOnMale = sendCodeOnMale;
            this._accountService = accountService;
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
            int page = 1; // по умолчанию первая страница
            
            UsersModelForAdminsWithPage usersModelForAdminsWithPage = await _adminActionsService.GetAllUserService(page);

            if (usersModelForAdminsWithPage == null || usersModelForAdminsWithPage.Users == null)
            {
                Console.WriteLine("Ошибка при получении списка пользователей в методе OnAdminControlPanel");
                _logger.LogError("Ошибка при получении списка пользователей в методе OnAdminControlPanel");
                return View("~/Views/Profiles/AdminControlPanel.cshtml"); // Можно сделать отдельную страницу ошибки, но пока так
            }

            return View("~/Views/Profiles/AdminControlPanel.cshtml", usersModelForAdminsWithPage);
        }


        // GET: AdminController/Details/5
        [Authorize]
        public async Task<IActionResult> GetUsers(Guid userId, int page)
        {
            Console.WriteLine("Метод GetAllUser вызван!");
            _logger.LogInformation("Метод GetAllUser вызван!");

            Claim claim = User.FindFirst(ClaimTypes.Role);

            if (claim == null || claim.Value != "Admin")
            {
                Console.WriteLine($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод GetUsers");
                _logger.LogWarning($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод GetUsers");

                return View("~/Views/Exercises/MyIndex.cshtml"); 
            }

            UsersModelForAdminsWithPage usersModelForAdminsWithPage = await _adminActionsService.GetAllUserService(page);

            if (usersModelForAdminsWithPage == null || usersModelForAdminsWithPage.Users == null)
            {
                Console.WriteLine("Ошибка при получении списка пользователей в методе GetUsers");
                _logger.LogError("Ошибка при получении списка пользователей в методе GetUsers");
                return View("~/Views/Profiles/AdminControlPanel.cshtml"); // Можно сделать отдельную страницу ошибки, но пока так
            }

            return View("~/Views/Profiles/AdminControlPanel.cshtml", usersModelForAdminsWithPage);
        }

        [Authorize]
        public async Task<IActionResult> GetThisUser(Guid userId, int page)
        {
            Console.WriteLine("Метод GetThisUser вызван!");
            _logger.LogInformation("Метод GetThisUser вызван!");

            Claim claim = User.FindFirst(ClaimTypes.Role);

            if (claim == null || claim.Value != "Admin")
            {
                Console.WriteLine($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод GetThisUser");
                _logger.LogWarning($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод GetThisUser");

                return View("~/Views/Exercises/MyIndex.cshtml");
            }

            UsersModelForAdminsWithPage usersModelForAdminsWithPage = await _adminActionsService.GetAllUserService(page);


            //ContainerForModels containerForModels = await _accountService.GetContainerForModelsAsync(userId);

            ContainerForModels containerForModels = await _accountService.GetContainerForModelsAsync(userId);

            //containerForModels.UserPreferences = await _accountService.GetUserPreferencesByClientIdAsync(userId);

            //containerForModels.Client = await _accountService.GetClientByIdAsync(userId);

            usersModelForAdminsWithPage.containerForModels = containerForModels;

            if (usersModelForAdminsWithPage == null || usersModelForAdminsWithPage.Users == null)
            {
                Console.WriteLine("Ошибка при получении списка пользователей в методе GetThisUser");
                _logger.LogError("Ошибка при получении списка пользователей в методе GetThisUser");
                return View("~/Views/Exercises/MyIndex.cshtml"); // Можно сделать отдельную страницу ошибки, но пока так
            }
            if (usersModelForAdminsWithPage.containerForModels == null)
            {
                Console.WriteLine("Ошибка при получении полной информации о пользователе в методе GetThisUser");
                _logger.LogError("Ошибка при получении полной информации о пользователе в методе GetThisUser");
                return View("~/Views/Exercises/MyIndex.cshtml"); // Можно сделать отдельную страницу ошибки, но пока так
            }
            if (usersModelForAdminsWithPage.containerForModels.UserPreferences == null)
            {
                Console.WriteLine("Ошибка при получении UserPreferences данных о пользователе в методе GetThisUser");
                _logger.LogError("Ошибка при получении UserPreferences данных о пользователе в методе GetThisUser");
                return View("~/Views/Exercises/MyIndex.cshtml"); // Можно сделать отдельную страницу ошибки, но пока так
            }
            if (usersModelForAdminsWithPage.containerForModels.Client == null)
            {
                Console.WriteLine("Ошибка при получении Client данных о пользователе в методе GetThisUser");
                _logger.LogError("Ошибка при получении Client данных о пользователе в методе GetThisUser");
                return View("~/Views/Exercises/MyIndex.cshtml"); // Можно сделать отдельную страницу ошибки, но пока так
            }

            return View("~/Views/Profiles/AdminControlPanel.cshtml", usersModelForAdminsWithPage);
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

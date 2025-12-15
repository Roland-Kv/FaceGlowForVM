using FaceApp2.Models;
using FaceApp2.services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.Data;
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

        private readonly UserPreferencesService _userPreferencesService;

        public AdminController(AdminActionsService adminActionsService, ILogger<AccountController> logger, CultureService cultureService, SendCodeOnMale sendCodeOnMale, AccountService accountService, UserPreferencesService userPreferencesService)
        {
            this._cultureService = cultureService;
            this._adminActionsService = adminActionsService;
            this._logger = logger;
            this._sendCodeOnMale = sendCodeOnMale;
            this._accountService = accountService;
            this._userPreferencesService = userPreferencesService;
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
                _logger.LogWarning($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод OnAdminControlPanel");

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
            Console.WriteLine("Метод GetUsers вызван!");
            _logger.LogInformation("Метод GetUsers вызван!");

            Claim claim = User.FindFirst(ClaimTypes.Role);

            if (claim == null || claim.Value != "Admin")
            {
                Console.WriteLine($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод GetUsers");
                _logger.LogWarning($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод GetUsers");

                return View("~/Views/Exercises/MyIndex.cshtml");
            }

            //<- логика получения конкретной страницы->

            UsersModelForAdminsWithPage usersModelForAdminsWithPage = await _adminActionsService.GetAllUserService(page);

            if (usersModelForAdminsWithPage == null || usersModelForAdminsWithPage.Users == null)
            {
                Console.WriteLine("Ошибка при получении списка пользователей в методе GetUsers");
                _logger.LogError("Ошибка при получении списка пользователей в методе GetUsers");
                return View("~/Views/Profiles/AdminControlPanel.cshtml"); // Можно сделать отдельную страницу ошибки, но пока так
            }

            return View("~/Views/Profiles/AdminControlPanel.cshtml", usersModelForAdminsWithPage);
        }

        [Authorize]  // в этот и объедини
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

            //<- логика получения полной информации о пользователе. берет страницу, на которой был, а еще и возвращает конкретного пользователя->

            UsersModelForAdminsWithPage usersModelForAdminsWithPage = await _adminActionsService.GetAllUserService(page);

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

            return View("~/Views/Profiles/AdminControlPanel.cshtml", usersModelForAdminsWithPage);
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> DeleteAccountByAdmin(Guid id)
        {
            _logger.LogInformation("Метод DeleteAccountByAdmin вызван!");

            Console.WriteLine("Метод DeleteAccountByAdmin вызван!");
            _logger.LogInformation("Метод DeleteAccountByAdmin вызван!");

            Claim claim = User.FindFirst(ClaimTypes.Role);

            if (claim == null || claim.Value != "Admin")
            {
                Console.WriteLine($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод DeleteAccountByAdmin");
                _logger.LogWarning($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод DeleteAccountByAdmin");

                return View("~/Views/Exercises/MyIndex.cshtml");
            }

            if (id == Guid.Empty)
            {
                _logger.LogError("id пустой в DeleteAccountByAdmin");
                TempData["ErrorMessage"] = "Ошибка: пользователь не выбран";
                return RedirectToAction(nameof(OnAdminControlPanel));
            }

            int page = 1; // по умолчанию первая страница

            UsersModelForAdminsWithPage usersModelForAdminsWithPage = await _adminActionsService.GetAllUserService(page);

            if (id == null || id == Guid.Empty)
            {
                Console.WriteLine("Пустое значение, Метод DeleteAccountByAdmin");
                _logger.LogError("Пустое значение, Метод DeleteAccountByAdmin");
                usersModelForAdminsWithPage.ErrorMessage = "Ошибка при удалении пользователя. Пустой id";
                TempData["ErrorMessage"] = usersModelForAdminsWithPage.ErrorMessage;
            }

            try
            {
                // Вызываем сервис, который не возвращает ничего
                await _accountService.DeleteAccountService(null, id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred during account deletion.");
                usersModelForAdminsWithPage.ErrorMessage = "Ошибка при удалении пользователя.";
                TempData["ErrorMessage"] = usersModelForAdminsWithPage.ErrorMessage;
            }

            if (usersModelForAdminsWithPage == null || usersModelForAdminsWithPage.Users == null)
            {
                Console.WriteLine("Ошибка при получении списка пользователей в методе OnAdminControlPanel");
                _logger.LogError("Ошибка при получении списка пользователей в методе OnAdminControlPanel");
                return RedirectToAction(nameof(OnAdminControlPanel)); // Можно сделать отдельную страницу ошибки, но пока так
            }
            return RedirectToAction(nameof(OnAdminControlPanel));
        }

        [HttpPost] // его сократи
        [Authorize]
        public async Task<IActionResult> ChangeBasicProfileInformationByAdmin(Guid userId, int page, string FirstName, string LastName, string Email, string Role, int Age)
        {
            Console.WriteLine($"Метод ChangeBasicProfileInformationByAdmin вызван");
            _logger.LogInformation($"Метод ChangeBasicProfileInformationByAdmin вызван");

            Claim claim = User.FindFirst(ClaimTypes.Role);

            if (claim == null || claim.Value != "Admin")
            {
                Console.WriteLine($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод ChangeBasicProfileInformationByAdmin");
                _logger.LogWarning($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод ChangeBasicProfileInformationByAdmin");

                return View("~/Views/Exercises/MyIndex.cshtml");
            }

            //<- логика получения полной информации о пользователе после изменения, так же как и в GetThisUser, берет страницу, на которой был, а еще и возвращает конкретного пользователя->

            if (userId == Guid.Empty)
            {
                _logger.LogError("userId пустой в ChangeBasicProfileInformationByAdmin");
                TempData["ErrorMessage"] = "Ошибка: пользователь не выбран";
                return RedirectToAction(nameof(OnAdminControlPanel));
            }

            UsersModelForAdminsWithPage usersModelForAdminsWithPage = null;

            ContainerForModels containerForModels = null;
            try
            {
                await _adminActionsService.ChangeBasicProfileInformationByAdminServise(userId, FirstName, LastName, Email, Role, Age);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred during account deletion.");
                usersModelForAdminsWithPage.ErrorMessage = "Ошибка при изменинии базовых данных пользователя.";
                TempData["ErrorMessage"] = usersModelForAdminsWithPage.ErrorMessage;
            }
            usersModelForAdminsWithPage = await _adminActionsService.GetAllUserService(page);

            containerForModels = await _accountService.GetContainerForModelsAsync(userId);

            //containerForModels.UserPreferences = await _accountService.GetUserPreferencesByClientIdAsync(userId);
            //containerForModels.Client = await _accountService.GetClientByIdAsync(userId);

            usersModelForAdminsWithPage.containerForModels = containerForModels;


            if (usersModelForAdminsWithPage == null || usersModelForAdminsWithPage.Users == null)
            {
                Console.WriteLine("Ошибка при получении списка пользователей в методе ChangeBasicProfileInformationByAdmin");
                _logger.LogError("Ошибка при получении списка пользователей в методе ChangeBasicProfileInformationByAdmin");
                return RedirectToAction(nameof(OnAdminControlPanel)); // Можно сделать отдельную страницу ошибки, но пока так
            }
            if (usersModelForAdminsWithPage.containerForModels == null)
            {
                Console.WriteLine("Ошибка при получении полной информации о пользователе в методе ChangeBasicProfileInformationByAdmin");
                _logger.LogError("Ошибка при получении полной информации о пользователе в методе ChangeBasicProfileInformationByAdmin");
                return RedirectToAction(nameof(OnAdminControlPanel)); // Можно сделать отдельную страницу ошибки, но пока так
            }

            return View("~/Views/Profiles/AdminControlPanel.cshtml", usersModelForAdminsWithPage);
        }

        [HttpPost]
        [Authorize]  // его сократи
        public async Task<IActionResult> BlockAndUnblockUser(Guid userId, string setStatus, int page)
        {
            Console.WriteLine("Метод BlockUser вызван!");
            _logger.LogInformation("Метод BlockUser вызван!");

            // ClaimTypes.Role это не строка "Role", а закодированная тема. Чтобы получить нужно использовать User.FindFirst(ClaimTypes.Role);
            // А не User.FindFirst("Role"); Ведь когда ты её создавал, ты делал так: new Claim(ClaimTypes.Role, "Admin")
            Claim claim = User.FindFirst(ClaimTypes.Role);

            // Проверка роли не считается изменением состояния сервера. Так как ты в базе уже был авторизован(онлайн) при переходе на это вью. Поэтому это GET метод.
            if (claim == null || claim.Value != "Admin")
            {
                Console.WriteLine($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод BlockUser");
                _logger.LogWarning($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод BlockUser");

                return View("~/Views/Exercises/MyIndex.cshtml"); // здесь надо return RedirectToAction("OnMyIndex", "Home");
            }

            if (userId == Guid.Empty)
            {
                _logger.LogError("userId пустой в BlockAndUnblockUser");
                TempData["ErrorMessage"] = "Ошибка: пользователь не выбран";
                return RedirectToAction(nameof(OnAdminControlPanel));
            }

            UsersModelForAdminsWithPage usersModelForAdminsWithPage = null;

            ContainerForModels containerForModels = null;
            try
            {
                await _adminActionsService.BlockAndUnblockUserServise(userId, setStatus);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred during account deletion.");
                usersModelForAdminsWithPage.ErrorMessage = "Ошибка при изменинии базовых данных пользователя.";
                TempData["ErrorMessage"] = usersModelForAdminsWithPage.ErrorMessage;
            }

            usersModelForAdminsWithPage = await _adminActionsService.GetAllUserService(page);
            containerForModels = await _accountService.GetContainerForModelsAsync(userId);
            usersModelForAdminsWithPage.containerForModels = containerForModels;

            if (usersModelForAdminsWithPage == null || usersModelForAdminsWithPage.Users == null)
            {
                Console.WriteLine("Ошибка при получении списка пользователей в методе BlockUser");
                _logger.LogError("Ошибка при получении списка пользователей в методе BlockUser");
                return RedirectToAction(nameof(OnAdminControlPanel)); // Можно сделать отдельную страницу ошибки, но пока так
            }
            if (usersModelForAdminsWithPage.containerForModels == null)
            {
                Console.WriteLine("Ошибка при получении полной информации о пользователе в методе BlockUser");
                _logger.LogError("Ошибка при получении полной информации о пользователе в методе BlockUser");
                return RedirectToAction(nameof(OnAdminControlPanel));// Можно сделать отдельную страницу ошибки, но пока так
            }

            return View("~/Views/Profiles/AdminControlPanel.cshtml", usersModelForAdminsWithPage);
        }

        [HttpPost]
        [Authorize]  // его сократи
        public async Task<IActionResult> ChangeAccountStatus(Guid userId, string setStatus, int page)
        {
            Console.WriteLine("Метод BlockUser вызван!");
            _logger.LogInformation("Метод BlockUser вызван!");

            // ClaimTypes.Role это не строка "Role", а закодированная тема. Чтобы получить нужно использовать User.FindFirst(ClaimTypes.Role);
            // А не User.FindFirst("Role"); Ведь когда ты её создавал, ты делал так: new Claim(ClaimTypes.Role, "Admin")
            Claim claim = User.FindFirst(ClaimTypes.Role);

            // Проверка роли не считается изменением состояния сервера. Так как ты в базе уже был авторизован(онлайн) при переходе на это вью. Поэтому это GET метод.
            if (claim == null || claim.Value != "Admin")
            {
                Console.WriteLine($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод BlockUser");
                _logger.LogWarning($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод BlockUser");

                return View("~/Views/Exercises/MyIndex.cshtml"); // здесь надо return RedirectToAction("OnMyIndex", "Home");
            }

            if (userId == Guid.Empty)
            {
                _logger.LogError("userId пустой в ChangeAccountStatus");
                TempData["ErrorMessage"] = "Ошибка: пользователь не выбран";
                return RedirectToAction(nameof(OnAdminControlPanel));
            }

            UsersModelForAdminsWithPage usersModelForAdminsWithPage = null;

            ContainerForModels containerForModels = null;
            try
            {
                await _adminActionsService.BlockAndUnblockUserServise(userId, setStatus);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred during account deletion.");
                usersModelForAdminsWithPage.ErrorMessage = "Ошибка при изменинии базовых данных пользователя.";
                TempData["ErrorMessage"] = usersModelForAdminsWithPage.ErrorMessage;
            }

            usersModelForAdminsWithPage = await _adminActionsService.GetAllUserService(page);
            containerForModels = await _accountService.GetContainerForModelsAsync(userId);
            usersModelForAdminsWithPage.containerForModels = containerForModels;

            if (usersModelForAdminsWithPage == null || usersModelForAdminsWithPage.Users == null)
            {
                Console.WriteLine("Ошибка при получении списка пользователей в методе BlockUser");
                _logger.LogError("Ошибка при получении списка пользователей в методе BlockUser");
                return RedirectToAction(nameof(OnAdminControlPanel)); // Можно сделать отдельную страницу ошибки, но пока так
            }
            if (usersModelForAdminsWithPage.containerForModels == null)
            {
                Console.WriteLine("Ошибка при получении полной информации о пользователе в методе BlockUser");
                _logger.LogError("Ошибка при получении полной информации о пользователе в методе BlockUser");
                return RedirectToAction(nameof(OnAdminControlPanel)); // Можно сделать отдельную страницу ошибки, но пока так
            }

            return View("~/Views/Profiles/AdminControlPanel.cshtml", usersModelForAdminsWithPage);
        }


        [HttpPost]
        [Authorize]  // его сократи
        public async Task<IActionResult> ChangeScreenThemeByAdmin(Guid ClientId, int page)
        {
            Console.WriteLine("Метод ChangeScreenThemeByAdmin вызван!");
            _logger.LogInformation("Метод ChangeScreenThemeByAdmin вызван!");

            // ClaimTypes.Role это не строка "Role", а закодированная тема. Чтобы получить нужно использовать User.FindFirst(ClaimTypes.Role);
            // А не User.FindFirst("Role"); Ведь когда ты её создавал, ты делал так: new Claim(ClaimTypes.Role, "Admin")
            Claim claim = User.FindFirst(ClaimTypes.Role);

            // Проверка роли не считается изменением состояния сервера. Так как ты в базе уже был авторизован(онлайн) при переходе на это вью. Поэтому это GET метод.
            if (claim == null || claim.Value != "Admin")
            {
                Console.WriteLine($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод ChangeScreenThemeByAdmin");
                _logger.LogWarning($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод ChangeScreenThemeByAdmin");

                return View("~/Views/Exercises/MyIndex.cshtml"); // здесь надо return RedirectToAction("OnMyIndex", "Home");
            }

            if (ClientId == Guid.Empty)
            {
                _logger.LogError("userId пустой в ChangeScreenThemeByAdmin");
                TempData["ErrorMessage"] = "Ошибка: пользователь не выбран";
                return RedirectToAction(nameof(OnAdminControlPanel));
            }

            UsersModelForAdminsWithPage usersModelForAdminsWithPage = null;

            ContainerForModels containerForModels = null;
            try
            {
                await _userPreferencesService.ChangeScreenThemeService(ClientId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred during account deletion.");
                usersModelForAdminsWithPage.ErrorMessage = "Не удалось изменить тему обоев.";
                TempData["ErrorMessage"] = usersModelForAdminsWithPage.ErrorMessage;
            }

            usersModelForAdminsWithPage = await _adminActionsService.GetAllUserService(page);
            containerForModels = await _accountService.GetContainerForModelsAsync(ClientId);
            usersModelForAdminsWithPage.containerForModels = containerForModels;

            if (usersModelForAdminsWithPage == null || usersModelForAdminsWithPage.Users == null)
            {
                Console.WriteLine("Ошибка при получении списка пользователей в методе ChangeScreenThemeByAdmin");
                _logger.LogError("Ошибка при получении списка пользователей в методе ChangeScreenThemeByAdmin");
                return RedirectToAction(nameof(OnAdminControlPanel)); // Можно сделать отдельную страницу ошибки, но пока так
            }
            if (usersModelForAdminsWithPage.containerForModels == null)
            {
                Console.WriteLine("Ошибка при получении полной информации о пользователе в методе ChangeScreenThemeByAdmin");
                _logger.LogError("Ошибка при получении полной информации о пользователе в методе ChangeScreenThemeByAdmin");
                return RedirectToAction(nameof(OnAdminControlPanel)); // Можно сделать отдельную страницу ошибки, но пока так
            }

            return View("~/Views/Profiles/AdminControlPanel.cshtml", usersModelForAdminsWithPage);
        }


        [HttpPost]
        [Authorize]  // его сократи
        public async Task<IActionResult> NotificationsByAdmin(Guid ClientId, int page)
        {
            Console.WriteLine("Метод NotificationsByAdmin вызван!");
            _logger.LogInformation("Метод NotificationsByAdmin вызван!");

            // ClaimTypes.Role это не строка "Role", а закодированная тема. Чтобы получить нужно использовать User.FindFirst(ClaimTypes.Role);
            // А не User.FindFirst("Role"); Ведь когда ты её создавал, ты делал так: new Claim(ClaimTypes.Role, "Admin")
            Claim claim = User.FindFirst(ClaimTypes.Role);

            // Проверка роли не считается изменением состояния сервера. Так как ты в базе уже был авторизован(онлайн) при переходе на это вью. Поэтому это GET метод.
            if (claim == null || claim.Value != "Admin")
            {
                Console.WriteLine($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод NotificationsByAdmin");
                _logger.LogWarning($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод NotificationsByAdmin");

                return View("~/Views/Exercises/MyIndex.cshtml"); // здесь надо return RedirectToAction("OnMyIndex", "Home");
            }

            if (ClientId == Guid.Empty)
            {
                _logger.LogError("userId пустой в NotificationsByAdmin");
                TempData["ErrorMessage"] = "Ошибка: пользователь не выбран";
                return RedirectToAction(nameof(OnAdminControlPanel));
            }

            UsersModelForAdminsWithPage usersModelForAdminsWithPage = null;

            ContainerForModels containerForModels = null;
            try
            {
                await _userPreferencesService.NotificationsService(ClientId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred during account deletion.");
                usersModelForAdminsWithPage.ErrorMessage = "Не удалось изменить статус нотификации.";
                TempData["ErrorMessage"] = usersModelForAdminsWithPage.ErrorMessage;
            }

            usersModelForAdminsWithPage = await _adminActionsService.GetAllUserService(page);
            containerForModels = await _accountService.GetContainerForModelsAsync(ClientId);
            usersModelForAdminsWithPage.containerForModels = containerForModels;

            if (usersModelForAdminsWithPage == null || usersModelForAdminsWithPage.Users == null)
            {
                Console.WriteLine("Ошибка при получении списка пользователей в методе NotificationsByAdmin");
                _logger.LogError("Ошибка при получении списка пользователей в методе NotificationsByAdmin");
                return RedirectToAction(nameof(OnAdminControlPanel)); // Можно сделать отдельную страницу ошибки, но пока так
            }
            if (usersModelForAdminsWithPage.containerForModels == null)
            {
                Console.WriteLine("Ошибка при получении полной информации о пользователе в методе NotificationsByAdmin");
                _logger.LogError("Ошибка при получении полной информации о пользователе в методе NotificationsByAdmin");
                return RedirectToAction(nameof(OnAdminControlPanel));// Можно сделать отдельную страницу ошибки, но пока так
            }

            return View("~/Views/Profiles/AdminControlPanel.cshtml", usersModelForAdminsWithPage);
        }


        [HttpPost]
        [Authorize]  // его сократи
        public async Task<IActionResult> ChangeLanguageByAdmin(Guid ClientId, int page, string language)
        {
            Console.WriteLine("Метод ChangeLanguageByAdmin вызван!");
            _logger.LogInformation("Метод ChangeLanguageByAdmin вызван!");

            // ClaimTypes.Role это не строка "Role", а закодированная тема. Чтобы получить нужно использовать User.FindFirst(ClaimTypes.Role);
            // А не User.FindFirst("Role"); Ведь когда ты её создавал, ты делал так: new Claim(ClaimTypes.Role, "Admin")
            Claim claim = User.FindFirst(ClaimTypes.Role);

            // Проверка роли не считается изменением состояния сервера. Так как ты в базе уже был авторизован(онлайн) при переходе на это вью. Поэтому это GET метод.
            if (claim == null || claim.Value != "Admin")
            {
                Console.WriteLine($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод ChangeLanguageByAdmin");
                _logger.LogWarning($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод ChangeLanguageByAdmin");

                return View("~/Views/Exercises/MyIndex.cshtml"); // здесь надо return RedirectToAction("OnMyIndex", "Home");
            }

            if (ClientId == Guid.Empty)
            {
                _logger.LogError("userId пустой в ChangeLanguageByAdmin");
                TempData["ErrorMessage"] = "Ошибка: пользователь не выбран";
                return RedirectToAction(nameof(OnAdminControlPanel));
            }

            UsersModelForAdminsWithPage usersModelForAdminsWithPage = null;

            ContainerForModels containerForModels = null;
            try
            {
                await _userPreferencesService.ChangeLanguageService(ClientId, language);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred during account deletion.");
                usersModelForAdminsWithPage.ErrorMessage = "Не удалось изменить язык.";
                TempData["ErrorMessage"] = usersModelForAdminsWithPage.ErrorMessage;
            }

            usersModelForAdminsWithPage = await _adminActionsService.GetAllUserService(page);
            containerForModels = await _accountService.GetContainerForModelsAsync(ClientId);
            usersModelForAdminsWithPage.containerForModels = containerForModels;

            if (usersModelForAdminsWithPage == null || usersModelForAdminsWithPage.Users == null)
            {
                Console.WriteLine("Ошибка при получении списка пользователей в методе ChangeLanguageByAdmin");
                _logger.LogError("Ошибка при получении списка пользователей в методе ChangeLanguageByAdmin");
                return RedirectToAction(nameof(OnAdminControlPanel)); // Можно сделать отдельную страницу ошибки, но пока так
            }
            if (usersModelForAdminsWithPage.containerForModels == null)
            {
                Console.WriteLine("Ошибка при получении полной информации о пользователе в методе ChangeLanguageByAdmin");
                _logger.LogError("Ошибка при получении полной информации о пользователе в методе ChangeLanguageByAdmin");
                return RedirectToAction(nameof(OnAdminControlPanel)); // Можно сделать отдельную страницу ошибки, но пока так
            }

            return View("~/Views/Profiles/AdminControlPanel.cshtml", usersModelForAdminsWithPage);
        }


        [HttpPost]
        [Authorize]  // его сократи
        public async Task<IActionResult> ChangeAccountStatusByAdmin(Guid ClientId, int page)
        {
            Console.WriteLine("Метод ChangeAccountStatusByAdmin вызван!");
            _logger.LogInformation("Метод ChangeAccountStatusByAdmin вызван!");

            // ClaimTypes.Role это не строка "Role", а закодированная тема. Чтобы получить нужно использовать User.FindFirst(ClaimTypes.Role);
            // А не User.FindFirst("Role"); Ведь когда ты её создавал, ты делал так: new Claim(ClaimTypes.Role, "Admin")
            Claim claim = User.FindFirst(ClaimTypes.Role);

            // Проверка роли не считается изменением состояния сервера. Так как ты в базе уже был авторизован(онлайн) при переходе на это вью. Поэтому это GET метод.
            if (claim == null || claim.Value != "Admin")
            {
                Console.WriteLine($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод ChangeAccountStatusByAdmin");
                _logger.LogWarning($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод ChangeAccountStatusByAdmin");

                return View("~/Views/Exercises/MyIndex.cshtml"); // здесь надо return RedirectToAction("OnMyIndex", "Home");
            }

            if (ClientId == Guid.Empty)
            {
                _logger.LogError("userId пустой в ChangeAccountStatusByAdmin");
                TempData["ErrorMessage"] = "Ошибка: пользователь не выбран";
                return RedirectToAction(nameof(OnAdminControlPanel));
            }

            UsersModelForAdminsWithPage usersModelForAdminsWithPage = null;

            ContainerForModels containerForModels = null;
            try
            {
                await _userPreferencesService.ChangeAccountStatusService(ClientId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred during account deletion.");
                usersModelForAdminsWithPage.ErrorMessage = "Не удалось изменить статус аккаунта.";
                TempData["ErrorMessage"] = usersModelForAdminsWithPage.ErrorMessage;
            }

            usersModelForAdminsWithPage = await _adminActionsService.GetAllUserService(page);
            containerForModels = await _accountService.GetContainerForModelsAsync(ClientId);
            usersModelForAdminsWithPage.containerForModels = containerForModels;

            if (usersModelForAdminsWithPage == null || usersModelForAdminsWithPage.Users == null)
            {
                Console.WriteLine("Ошибка при получении списка пользователей в методе ChangeAccountStatusByAdmin");
                _logger.LogError("Ошибка при получении списка пользователей в методе ChangeAccountStatusByAdmin");
                return RedirectToAction(nameof(OnAdminControlPanel)); // Можно сделать отдельную страницу ошибки, но пока так
            }
            if (usersModelForAdminsWithPage.containerForModels == null)
            {
                Console.WriteLine("Ошибка при получении полной информации о пользователе в методе ChangeAccountStatusByAdmin");
                _logger.LogError("Ошибка при получении полной информации о пользователе в методе ChangeAccountStatusByAdmin");
                return RedirectToAction(nameof(OnAdminControlPanel)); // Можно сделать отдельную страницу ошибки, но пока так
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

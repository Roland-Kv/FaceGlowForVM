using FaceApp2.Models;
using FaceApp2.services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.Data;
using System.Net;
using System.Security.Claims;


namespace FaceApp2.Controllers
{
    public class AdminController : Controller
    {
        private readonly AdminActionsService _adminActionsService;

        private readonly CultureService _cultureService;

        private readonly SendCodeOnMale _sendCodeOnMale;

        private readonly ILogger<AdminController> _logger;

        private readonly AccountService _accountService;

        private readonly UserPreferencesService _userPreferencesService;

        public AdminController(AdminActionsService adminActionsService, ILogger<AdminController> logger, CultureService cultureService, SendCodeOnMale sendCodeOnMale, AccountService accountService, UserPreferencesService userPreferencesService)
        {
            this._cultureService = cultureService;
            this._adminActionsService = adminActionsService;
            this._logger = logger;
            this._sendCodeOnMale = sendCodeOnMale;
            this._accountService = accountService;
            this._userPreferencesService = userPreferencesService;
        }
        // GET: AdminController


        private IActionResult? IsIdNormal(Guid ClientId, string nameMethod)
        {
            if (ClientId == Guid.Empty)
            {
                _logger.LogError($"userId пустой в {nameMethod}");
                TempData["ErrorMessage"] = "Ошибка: пользователь не выбран";
                return RedirectToAction(nameof(OnAdminControlPanel));
            }
            return null;
        }

        /// <summary>
        /// Загружает UsersModelForAdminsWithPage и контейнер для клиента, проверяет null
        /// Если что-то не так — редирект на OnAdminControlPanel
        /// </summary>
        private async Task<UsersModelForAdminsWithPage> LoadAdminPanelModelAsync(Guid clientId, int page)
        {
            var model = await _adminActionsService.GetAllUserService(page);
            var container = await _accountService.GetContainerForModelsAsync(clientId);
            model.containerForModels = container;

            if (model == null || model.Users == null || model.containerForModels == null)
            {
                _logger.LogError("Ошибка при загрузке данных для AdminControlPanel");
                throw new Exception("Ошибка при загрузке данных"); // можно поймать в экшене
            }

            return model;
        }

        private IActionResult? IsAdmin(string nameMethod)
        {

            // ClaimTypes.Role это не строка "Role", а закодированная тема. Чтобы получить нужно использовать User.FindFirst(ClaimTypes.Role);
            // А не User.FindFirst("Role"); Ведь когда ты её создавал, ты делал так: new Claim(ClaimTypes.Role, "Admin")
            Claim claim = User.FindFirst(ClaimTypes.Role);
            if (claim == null || claim.Value != "Admin")
            {
                Console.WriteLine($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод {nameMethod}");
                _logger.LogWarning($"Попытка не санкционированного входа oт пользователя, {User.Identity?.Name} Метод {nameMethod}");
                return View("~/Views/Exercises/MyIndex.cshtml");
            }
            return null;

            //Тут Управление ВОЗВРАЩАЕТСЯ в метод, откуда ты вызвал эту проверку, поэтому сам IsAdmin метод не перенесет тебя на вью MyIndex
            // null «Доступ разрешён, продолжай»
            // View() «Остановись и верни это клиенту»
            // А как сделать, чтобы метод САМ останавливал выполнение? Никак, если это обычный метод. Для этого существуют фильтры: [Authorize(Roles = "Admin")], IAuthorizationService, middleware
            // Там pipeline прерывается автоматически.
            // [Authorize] недостаточно, т.к. проверяет ТОЛЬКО то, что пользователь аутентифицирован, НЕ проверяет роль Admin, и если проверка не прошла, то для
            // неавторизованного: вернёт 401 / 302 на страницу логина для авторизованного, но без прав: вернёт 403 Forbidden.
            // А над самим этим методом нельзя поставить [Authorize(Roles = "Admin")] т.к. private методы не участвуют в pipeline, вызываются как обычный C#-код
            // но если мы поставим [Authorize(Roles = "Admin")], то этот метод IsAdmin ваще не нужен, middleware сам проверит. Я просто его оставлю для наглядности
        }

        [HttpPost]
        [Authorize] // Смотри, либо тут [Authorize] и внутри IsAdmin. Либо просто [Authorize(Roles = "Admin")] и всё, так как он уже сам роль проверит. и 2й варик более чистый
        public async Task<IActionResult> ChangeScreenThemeByAdmin(Guid ClientId, int page)
        {
            Console.WriteLine("Метод ChangeScreenThemeByAdmin вызван!");
            _logger.LogInformation("Метод ChangeScreenThemeByAdmin вызван!");

            var adminCheck = IsAdmin("ChangeBasicProfileInformationByAdmin");
            if (adminCheck != null)
                return adminCheck; // здесь оставим проверку для наглядности 

            var idCheck = IsIdNormal(ClientId, "ChangeScreenThemeByAdmin");
            if (idCheck != null)
                return idCheck;

            UsersModelForAdminsWithPage usersModelForAdminsWithPage = null;
            try
            {

                await _userPreferencesService.ChangeScreenThemeService(ClientId);

                usersModelForAdminsWithPage = await LoadAdminPanelModelAsync(ClientId, page);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Не удалось изменить тему обоев или загрузить модель.");
                usersModelForAdminsWithPage.ErrorMessage = "Не удалось изменить тему обоев. ";
                TempData["ErrorMessage"] = usersModelForAdminsWithPage.ErrorMessage;
                return RedirectToAction(nameof(OnAdminControlPanel));
            }

            return View("~/Views/Profiles/AdminControlPanel.cshtml", usersModelForAdminsWithPage);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> OnAdminControlPanel()
        {
            Console.WriteLine("Метод OnAdminControlPanel вызван!");
            _logger.LogInformation("Метод OnAdminControlPanel вызван!");

            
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
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetUsers(Guid userId, int page)
        {
            Console.WriteLine("Метод GetUsers вызван!");
            _logger.LogInformation("Метод GetUsers вызван!");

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

        [Authorize(Roles = "Admin")]  // в этот и объедини
        public async Task<IActionResult> GetThisUser(Guid userId, int page)
        {
            Console.WriteLine("Метод GetThisUser вызван!");
            _logger.LogInformation("Метод GetThisUser вызван!");

            var idCheck = IsIdNormal(userId, "GetThisUser");
            if (idCheck != null)
                return idCheck;

            UsersModelForAdminsWithPage usersModelForAdminsWithPage = null;
            try
            {
                usersModelForAdminsWithPage = await LoadAdminPanelModelAsync(userId, page);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при изменинии базовых данных пользователя или при загрузке модели.");
                usersModelForAdminsWithPage.ErrorMessage = "Не удалось изменить базовые данные пользователя. ";
                TempData["ErrorMessage"] = usersModelForAdminsWithPage.ErrorMessage;
                return RedirectToAction(nameof(OnAdminControlPanel));
            }

            return View("~/Views/Profiles/AdminControlPanel.cshtml", usersModelForAdminsWithPage);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteAccountByAdmin(Guid id)
        {
            _logger.LogInformation("Метод DeleteAccountByAdmin вызван!");
            Console.WriteLine("Метод DeleteAccountByAdmin вызван!");

            var idCheck = IsIdNormal(id, "DeleteAccountByAdmin");
            if (idCheck != null)
                return idCheck;

            try
            {
                // Вызываем сервис, который не возвращает ничего
                await _accountService.DeleteAccountService(null, id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred during account deletion.");
                TempData["ErrorMessage"] = "Ошибка при удалении пользователя.";
            }
            return RedirectToAction(nameof(OnAdminControlPanel));
        }


        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ChangeBasicProfileInformationByAdmin(Guid userId, int page, string FirstName, string LastName, string Email, string Role, int Age)
        {
            Console.WriteLine($"Метод ChangeBasicProfileInformationByAdmin вызван");
            _logger.LogInformation($"Метод ChangeBasicProfileInformationByAdmin вызван");

            var idCheck = IsIdNormal(userId, "ChangeBasicProfileInformationByAdmin");
            if (idCheck != null)
                return idCheck;


            UsersModelForAdminsWithPage usersModelForAdminsWithPage = null;
            try
            {
                await _adminActionsService.ChangeBasicProfileInformationByAdminServise(userId, FirstName, LastName, Email, Role, Age);
                usersModelForAdminsWithPage = await LoadAdminPanelModelAsync(userId, page);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при изменинии базовых данных пользователя или при загрузке модели.");
                usersModelForAdminsWithPage.ErrorMessage = "Не удалось изменить базовые данные пользователя. ";
                TempData["ErrorMessage"] = usersModelForAdminsWithPage.ErrorMessage;
                return RedirectToAction(nameof(OnAdminControlPanel));
            }

            return View("~/Views/Profiles/AdminControlPanel.cshtml", usersModelForAdminsWithPage);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")] // его сократи
        public async Task<IActionResult> BlockAndUnblockUser(Guid userId, string setStatus, int page)
        {
            Console.WriteLine("Метод BlockUser вызван!");
            _logger.LogInformation("Метод BlockUser вызван!");


            var idCheck = IsIdNormal(userId, "BlockAndUnblockUser");
            if (idCheck != null)
                return idCheck;

            UsersModelForAdminsWithPage usersModelForAdminsWithPage = null;
            try
            {
                await _adminActionsService.BlockAndUnblockUserServise(userId, setStatus);
                usersModelForAdminsWithPage = await LoadAdminPanelModelAsync(userId, page);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при блокировке пользователя или при загрузке модели.");
                usersModelForAdminsWithPage.ErrorMessage = "Не заблокировать пользователя. ";
                TempData["ErrorMessage"] = usersModelForAdminsWithPage.ErrorMessage;
                return RedirectToAction(nameof(OnAdminControlPanel));
            }

            return View("~/Views/Profiles/AdminControlPanel.cshtml", usersModelForAdminsWithPage);
        }

       

        [HttpPost]
        [Authorize(Roles = "Admin")]  // его сократи
        public async Task<IActionResult> NotificationsByAdmin(Guid ClientId, int page)
        {
            Console.WriteLine("Метод NotificationsByAdmin вызван!");
            _logger.LogInformation("Метод NotificationsByAdmin вызван!");

            var idCheck = IsIdNormal(ClientId, "NotificationsByAdmin");
            if (idCheck != null)
                return idCheck;

            UsersModelForAdminsWithPage usersModelForAdminsWithPage = null;
            try
            {
                await _userPreferencesService.NotificationsService(ClientId);
                usersModelForAdminsWithPage = await LoadAdminPanelModelAsync(ClientId, page);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при изменении статуса нотификации или при загрузке модели.");
                usersModelForAdminsWithPage.ErrorMessage = "Не удалось изменить статус нотификации. ";
                TempData["ErrorMessage"] = usersModelForAdminsWithPage.ErrorMessage;
                return RedirectToAction(nameof(OnAdminControlPanel));
            }

            return View("~/Views/Profiles/AdminControlPanel.cshtml", usersModelForAdminsWithPage);
        }


        [HttpPost]
        [Authorize(Roles = "Admin")]  // его сократи
        public async Task<IActionResult> ChangeLanguageByAdmin(Guid ClientId, int page, string language)
        {
            Console.WriteLine("Метод ChangeLanguageByAdmin вызван!");
            _logger.LogInformation("Метод ChangeLanguageByAdmin вызван!");


            var idCheck = IsIdNormal(ClientId, "ChangeLanguageByAdmin");
            if (idCheck != null)
                return idCheck;

            UsersModelForAdminsWithPage usersModelForAdminsWithPage = null;
            try
            {
                await _userPreferencesService.ChangeLanguageService(ClientId, language);
                usersModelForAdminsWithPage = await LoadAdminPanelModelAsync(ClientId, page);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при изменении языка или при загрузке модели.");
                usersModelForAdminsWithPage.ErrorMessage = "Не удалось изменить язык. ";
                TempData["ErrorMessage"] = usersModelForAdminsWithPage.ErrorMessage;
                return RedirectToAction(nameof(OnAdminControlPanel));
            }

            return View("~/Views/Profiles/AdminControlPanel.cshtml", usersModelForAdminsWithPage);
        }


        [HttpPost]
        [Authorize(Roles = "Admin")]  // его сократи
        public async Task<IActionResult> ChangeAccountStatusByAdmin(Guid ClientId, int page)
        {
            Console.WriteLine("Метод ChangeAccountStatusByAdmin вызван!");
            _logger.LogInformation("Метод ChangeAccountStatusByAdmin вызван!");

            var idCheck = IsIdNormal(ClientId, "ChangeAccountStatusByAdmin");
            if (idCheck != null)
                return idCheck;

            UsersModelForAdminsWithPage usersModelForAdminsWithPage = null;
            try
            {
                await _userPreferencesService.ChangeAccountStatusService(ClientId);
                usersModelForAdminsWithPage = await LoadAdminPanelModelAsync(ClientId, page);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при изменении статуса аккаунта или при загрузке модели.");
                usersModelForAdminsWithPage.ErrorMessage = "Не удалось изменить статус аккаунта. ";
                TempData["ErrorMessage"] = usersModelForAdminsWithPage.ErrorMessage;
                return RedirectToAction(nameof(OnAdminControlPanel));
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

using FaceApp2.Models;
using FaceApp2.services;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Security.Claims;

namespace FaceApp2.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        private readonly UserPreferencesService _userPreferencesService; // ЭТО ПОТОМ УДАЛИТЬ
        public HomeController(ILogger<HomeController> logger, UserPreferencesService userPreferencesService) // ЗДЕСЬ ТОЖЕ УДАЛИТЬ
        {
            _logger = logger;
            _userPreferencesService = userPreferencesService; // ЭТО ПОТОМ УДАЛИТЬ
        }

        ///////////////////////////////////////////////////////////////СДЕЛАЙ ИХ ВСЕ АСИНГОМ 
        public IActionResult OnMyIndex()
        {
            return View("~/Views/Exercises/MyIndex.cshtml");
        }
        public IActionResult OnAboutUs()
        {
            return View("~/Views/AboutUs.cshtml");
        }

        public IActionResult OnServices()
        {
            return View("~/Views/Services.cshtml");
        }

        public IActionResult OnRegistration()
        {
            return View("~/Views/Registration.cshtml");
        }

        public IActionResult OnAuthentication()
        {
            return View("~/Views/Authentication.cshtml");
        }

        public IActionResult OnSettings()  // это уже в профиле пользователя
        {
            return View("~/Views/Profiles/Settings.cshtml");
        }


        // Затестим функционал

        public async Task<IActionResult> OneMoreDayTest()  // это уже в профиле пользователя
        {
            var clientIdClaim = User.FindFirst("ClientId");

            bool result = await _userPreferencesService.OneMoreDay(Guid.Parse(clientIdClaim.Value));

            if (result == true)
            {
                return View("~/Views/Profiles/Settings.cshtml");
            }
            else 
            {
                return Content("Что-то пошло не так");
            }
        }

        public async Task<IActionResult> SetDefoultDayTest()  // это уже в профиле пользователя
        {
            var clientIdClaim = User.FindFirst("ClientId");

            bool result = await _userPreferencesService.SetDefoultDay(Guid.Parse(clientIdClaim.Value));

            if (result == true)
            {
                return View("~/Views/Profiles/Settings.cshtml");
            }
            else
            {
                return Content("Что-то пошло не так");
            }
        }

        public async Task<IActionResult> ChangeLanguageTest()  // это уже в профиле пользователя
        {
            var clientIdClaim = User.FindFirst("ClientId");

            bool result = await _userPreferencesService.ChangeLanguage(Guid.Parse(clientIdClaim.Value));
            if (result == true)
            {
                return View("~/Views/Profiles/Settings.cshtml");
            }
            else
            {
                return Content("Что-то пошло не так");
            }
        }

        public async Task<IActionResult> LastLoginDateTest()  // это уже в профиле пользователя
        {
            var clientIdClaim = User.FindFirst("ClientId");

            bool result = await _userPreferencesService.LastLoginDate(Guid.Parse(clientIdClaim.Value));
            return View("~/Views/Profiles/Settings.cshtml");
        }

        public async Task<IActionResult> NotificationsTest()  // это уже в профиле пользователя
        {
            var clientIdClaim = User.FindFirst("ClientId");

            bool result = await _userPreferencesService.Notifications(Guid.Parse(clientIdClaim.Value));

            if (result == true)
            {
                return View("~/Views/Profiles/Settings.cshtml");
            }
            else
            {
                return Content("Что-то пошло не так");
            }

            
        }

        public async Task<IActionResult> ChangeScreenThemeTest()  // это уже в профиле пользователя
        {
            var clientIdClaim = User.FindFirst("ClientId");

            bool result = await _userPreferencesService.ChangeScreenTheme(Guid.Parse(clientIdClaim.Value));

            if (result == true)
            {
                return View("~/Views/Profiles/Settings.cshtml");
            }
            else
            {
                return Content("Что-то пошло не так");
            }
        }

        public async Task<IActionResult> ChangeAccountStatusTest()  // это уже в профиле пользователя
        {
            var clientIdClaim = User.FindFirst("ClientId");

            bool result = await _userPreferencesService.ChangeAccountStatus(Guid.Parse(clientIdClaim.Value));

            if (result == true)
            {
                return View("~/Views/Profiles/Settings.cshtml");
            }
            else
            {
                return Content("Что-то пошло не так");
            }
        }



        // такой подход Надёжно, работает даже при отключённом JavaScript. Безопасно(значение не видно в URL). Минусы: - Требует формы.
        // Есть и другой варик Через параметр в URL (QueryString или Route) Подходит, если второй(т.е. вот этот) метод вызывается через GET.
        // У нас же передача значения по схеме метод -> вью -> метод


        //Если логин передаётся в URL(например, в ссылке) → Query.
        //Если логин введён в форму и отправлен POST-запросом → Form.
        //Query – для фильтрации, поиска, параметров страницы(например, ? page = 2).
        //Form – для логинов, регистраций, любых данных, которые не должны быть в URL.
        // это не "селекторы", а инструменты для работы с разными частями HTTP-запроса. относятся к ASP.NET Core
        // HttpContext — Базовый класс, представляющий HTTP - контекст запроса и ответа.
        // HttpContext.Request — Содержит информацию о входящем HTTP - запросе(заголовки, параметры, тело и т.д.).
    }
}
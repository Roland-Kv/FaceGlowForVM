
using FaceApp2.Models;
using FaceApp2.services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Globalization;
using System.Security.Claims;

namespace FaceApp2.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        private readonly UserPreferencesService _userPreferencesService; 
        private readonly AccountService _accountService;
        private readonly CultureService _cultureService;
        public HomeController(ILogger<HomeController> logger, UserPreferencesService userPreferencesService, AccountService accountService, CultureService cultureService) 
        {
            _logger = logger;
            _userPreferencesService = userPreferencesService; 
            _accountService = accountService;
            _cultureService = cultureService;
        }

        ///////////////////////////////////////////////////////////////СДЕЛАЙ ИХ ВСЕ АСИНГОМ 
        public async Task<IActionResult> OnMyIndex()
        {
            return View("~/Views/Exercises/MyIndex.cshtml");
        }
        public async Task<IActionResult> OnAboutUs()
        {
            return View("~/Views/AboutUs.cshtml");
        }

        public async Task<IActionResult> OnServices()
        {
            return View("~/Views/Services.cshtml");
        }

        public async Task<IActionResult> OnRegistration()
        {
            return View("~/Views/Registration.cshtml");
        }

        public async Task<IActionResult> OnAuthentication()
        {
            return View("~/Views/Authentication.cshtml");
        }

        //[OverrideCultureAttribute]
        //[HttpPost]
        public async Task<IActionResult> OnSettings(string userPreferencesData)  // это уже в профиле пользователя
        {
            // Десериализация JSON-строки обратно в объект UserPreferences
            UserPreferences userPreferences = Newtonsoft.Json.JsonConvert.DeserializeObject<UserPreferences>(userPreferencesData);

            // здесь мы устанавливаем культуру. Была БЫ нужна сессия, если бы каждый раз пришлось бы обращаться в БД за языком. 
            // Так как производительность иначе страдает. Но у нас язык передается в модели с пом json строки, поэтому сессию не надо. 

            if (!string.IsNullOrEmpty(userPreferences?.Language))
            {
                var cultureService = HttpContext.RequestServices.GetRequiredService<CultureService>();
                // делает то же самое, что и внедрение через конструктор, только вручную и локально. Т.е. можно не передавать CultureService в конструктор(если сервис не часто юзается в контроллере)
                // Это получение зарегистрированного в DI (Dependency Injection) контейнере сервиса CultureService из текущего HTTP-контекста.

                

                cultureService.SetLanguageService(userPreferences.Language);


                return RedirectToAction("OnViewSettings", "Home", new { ClientId = userPreferences.ClientId });
               
            }
            else 
            {
                Console.WriteLine($"Метод OnSettings. Значение {userPreferences.Language} пустое"); 
                _logger.LogError($"Метод OnSettings. Значение {userPreferences.Language} пустое");

                return RedirectToAction("OnViewSettings", "Home", new { ClientId = userPreferences.ClientId });
            }
        }

        public async Task<IActionResult> OnTheEndOfTheDay(int dayNumber)  // это уже в профиле пользователя
        {
            return View("~/Views/Exercises/TheEndOfTheDay.cshtml", dayNumber);
        }


        // Затестим функционал

        public async Task<IActionResult> PlusOneMoreDay(int dayNumber)  // это уже в профиле пользователя
        {
            var clientIdClaim = User.FindFirst("ClientId");

            bool result = await _userPreferencesService.PlusOneMoreDayService(Guid.Parse(clientIdClaim.Value), dayNumber);

            if (result == true)
            {
                return RedirectToAction("OnVideos", "Video");
            }
            else 
            {
                return Content("Что-то пошло не так");
            }
        }

        public async Task<IActionResult> SetDefoultDay()  
        {
            var clientIdClaim = User.FindFirst("ClientId");

            bool result = await _userPreferencesService.SetDefoultDayService(Guid.Parse(clientIdClaim.Value));

            if (result == true)
            {
                return View("~/Views/Profiles/Settings.cshtml");
            }
            else
            {
                return Content("Что-то пошло не так");
            }
        }

        [HttpPost]
        public async Task<IActionResult> ChangeLanguage(Guid ClientId, string language)  
        {
            Console.WriteLine($"Метод ChangeLanguage вызван");
            _logger.LogInformation($"Метод ChangeLanguage вызван");

            bool result = await _userPreferencesService.ChangeLanguageService(ClientId, language);

            UserPreferences userPreferences = new UserPreferences(); 

            if (result == true)
            {
                Console.WriteLine($"Метод ChangeLanguage. статус language изменен в БД");
                _logger.LogInformation($"Метод ChangeLanguage. статус language изменен в БД");

                userPreferences = await _accountService.GetUserPreferencesByClientIdAsync(ClientId);

                if (userPreferences == null)
                {
                    Console.WriteLine($"Не удалось получить настройки пользователя после изменения language. Метод ChangeLanguage");
                    _logger.LogError($"Не удалось получить настройки пользователя после изменения language. Метод ChangeLanguage");

                    return RedirectToAction("LoginGoOnProfile", "Account");
                }
                else
                {
                    if (!string.IsNullOrEmpty(userPreferences?.Language))
                    {
                        var cultureService = HttpContext.RequestServices.GetRequiredService<CultureService>();
                        // 1. Установка куки (происходит внутри вашего сервиса)
                        cultureService.SetLanguageService(userPreferences.Language);

                        

                        Console.WriteLine($"Метод ChangeLanguage. Локализация на основе данных из БД успешно применена");
                        _logger.LogInformation($"Метод ChangeLanguage. Локализация на основе данных из БД успешно применена");
                    }

                    // return Redirect(Request.Headers["Referer"].ToString()); перенаправляет на ту же страницу, откуда пришел запрос, однако не отображает обновленные данные 
                    // return View("~/Views/Profiles/Settings.cshtml", userPreferences);  // сюда передай осел жэс модель
                    return RedirectToAction("OnViewSettings", "Home", new { ClientId = ClientId });
                } 
            }
            else
            {
                Console.WriteLine($"Не удалось изменить статус language. Метод ChangeLanguage");
                _logger.LogError($"Не удалось изменить статус language. Метод ChangeLanguage");
                return RedirectToAction("LoginGoOnProfile", "Account");
            }
        }

        [HttpGet]
        public async Task<IActionResult> OnViewSettings(Guid ClientId)
        {
            var userPreferences = await _accountService.GetUserPreferencesByClientIdAsync(ClientId);

            if (userPreferences == null)
            {
                _logger.LogError($"Не удалось получить настройки пользователя с ID {ClientId}");
                return RedirectToAction("LoginGoOnProfile", "Account");
            }

            return View("~/Views/Profiles/Settings.cshtml", userPreferences);
        }



        public async Task<IActionResult> LastLoginDate()  // это уже в профиле пользователя
        {
            var clientIdClaim = User.FindFirst("ClientId");

            bool result = await _userPreferencesService.LastLoginDateService(Guid.Parse(clientIdClaim.Value));
            return View("~/Views/Profiles/Settings.cshtml");
        }

        [HttpPost]
        public async Task<IActionResult> Notifications(Guid ClientId)  // это уже в профиле пользователя ClientId
        {
            Console.WriteLine($"Метод Notifications вызван");
            _logger.LogInformation($"Метод Notifications вызван");

            bool result = await _userPreferencesService.NotificationsService(ClientId);

            UserPreferences userPreferences = new UserPreferences(); // создай модель

            if (result == true)
            {
                Console.WriteLine($"Метод статус Notifications изменен");
                _logger.LogInformation($"Метод статус Notifications изменен");

                userPreferences = await _accountService.GetUserPreferencesByClientIdAsync(ClientId);
                

                if (userPreferences == null)
                {
                    Console.WriteLine($"Не удалось получить настройки пользователя после изменения Notifications. Метод Notifications");
                    _logger.LogError($"Не удалось получить настройки пользователя после изменения Notifications. Метод Notifications");
                    return RedirectToAction("LoginGoOnProfile", "Account");
                }
                else
                    return View("~/Views/Profiles/Settings.cshtml", userPreferences);  // сюда передай осел жэс модель
            }
            else
            {
                Console.WriteLine($"Не удалось изменить статус Notifications. Метод Notifications");
                _logger.LogError($"Не удалось изменить статус Notifications. Метод Notifications");
                return RedirectToAction("LoginGoOnProfile", "Account");
            }
        }

        [HttpPost] // НИ В КОЕМ СЛУЧАЕ НЕ ОБЪЕДИНЯЙ ЛОГИКУ ЭТОГО МЕТОДА С МЕТОДОМ Notifications. МЕТОД Notifications обращается к своему сервису, так как он БУЛЕВЫЙ
        public async Task<IActionResult> ChangeScreenTheme(Guid ClientId)  
        {
            Console.WriteLine($"Метод ChangeScreenTheme вызван");
            _logger.LogInformation($"Метод ChangeScreenTheme вызван");

            bool result = await _userPreferencesService.ChangeScreenThemeService(ClientId);

            UserPreferences userPreferences = new UserPreferences(); // создай модель

            if (result == true)
            {
                Console.WriteLine($"Метод статус ChangeScreenTheme изменен");
                _logger.LogInformation($"Метод статус ChangeScreenTheme изменен");

                userPreferences = await _accountService.GetUserPreferencesByClientIdAsync(ClientId);


                if (userPreferences == null)
                {
                    Console.WriteLine($"Не удалось получить настройки пользователя после изменения theme. Метод ChangeScreenTheme");
                    _logger.LogError($"Не удалось получить настройки пользователя после изменения theme. Метод ChangeScreenTheme");
                    return RedirectToAction("LoginGoOnProfile", "Account");
                }
                else
                    return View("~/Views/Profiles/Settings.cshtml", userPreferences);  // сюда передай осел жэс модель
            }
            else
            {
                Console.WriteLine($"Не удалось изменить статус theme. Метод ChangeScreenTheme");
                _logger.LogError($"Не удалось изменить статус theme. Метод ChangeScreenTheme");
                return RedirectToAction("LoginGoOnProfile", "Account");
            }

            
        }




        // Пока не знаю что с этим делать, но если придумаю, то в принципе логика такая же как и с ChangeScreenTheme  их сервисы оин метод юзают 
        public async Task<IActionResult> ChangeAccountStatus(Guid ClientId)  
        {
            Console.WriteLine($"Метод ChangeAccountStatus вызван");
            _logger.LogInformation($"Метод ChangeAccountStatus вызван");

            bool result = await _userPreferencesService.ChangeAccountStatusService(ClientId);

            UserPreferences userPreferences = new UserPreferences(); // создай модель

            if (result == true)
            {
                Console.WriteLine($"Метод ChangeAccountStatus. статус account_status изменен");
                _logger.LogInformation($"Метод ChangeAccountStatus. статус account_status изменен");

                userPreferences = await _accountService.GetUserPreferencesByClientIdAsync(ClientId);


                if (userPreferences == null)
                {
                    Console.WriteLine($"Не удалось получить настройки пользователя после изменения account_status. Метод ChangeAccountStatus");
                    _logger.LogError($"Не удалось получить настройки пользователя после изменения account_status. Метод ChangeAccountStatus");
                    return RedirectToAction("LoginGoOnProfile", "Account");
                }
                else
                    return View("~/Views/Profiles/Settings.cshtml", userPreferences);  // сюда передай осел жэс модель
            }
            else
            {
                Console.WriteLine($"Не удалось изменить статус account_status. Метод ChangeAccountStatus");
                _logger.LogError($"Не удалось изменить статус account_status. Метод ChangeScrChangeAccountStatuseenTheme");
                return RedirectToAction("LoginGoOnProfile", "Account");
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
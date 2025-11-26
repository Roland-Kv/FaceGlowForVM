
using FaceApp2.Models;
using FaceApp2.services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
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

        
        public async Task<IActionResult> OnArticles()
        {
            var clientIdClaim = User.FindFirst("ClientId");
            if (clientIdClaim == null || !Guid.TryParse(clientIdClaim.Value, out Guid clientId))
            {
                Console.WriteLine("Id не найден или неверный. Метод LoginAsModerator");
                _logger.LogInformation("Id не найден или неверный. Метод LoginAsModerator");
                return RedirectToAction("Authentication", "Account");
            }

            // Так лучше или это антипатерн???
            //Client client = await _accountService.GetClientByIdAsync(clientId);
            //UserPreferences userPreferences = await _accountService.GetUserPreferencesByClientIdAsync(clientId); 
            ContainerForModels container = await _accountService.GetContainerForModelsAsync(clientId);

           
            return View("~/Views/Exercises/Articles.cshtml", container);
        }


        [HttpPost]
        public async Task<IActionResult> OnSettings(string containerForModels = null)  
        {
            // Десериализация JSON-строки обратно в объект UserPreferences
            ContainerForModels container = Newtonsoft.Json.JsonConvert.DeserializeObject<ContainerForModels>(containerForModels);


            if (container == null)
            {
                Console.WriteLine("Десериализация JSON-строки не получилась, Метод OnSettings");
                _logger.LogInformation("Десериализация JSON-строки не получилась, Метод OnSettings");
                var referer = Request.Headers["Referer"].ToString();
                if (!string.IsNullOrEmpty(referer))
                {
                    return Redirect(referer);
                }
            } 
            HttpContext.Session.SetString("UserPreferences", JsonConvert.SerializeObject(container));
          
            return RedirectToAction("OnViewSettings", "Home");
        }


        [HttpGet]
        public async Task<IActionResult> OnViewSettings() // UserPreferences userPreferences // Guid ClientId = null
        {
            var json = HttpContext.Session.GetString("UserPreferences");
            if (string.IsNullOrEmpty(json))
            {
                Console.WriteLine("UserPreferences не найден в Session");
                _logger.LogWarning("UserPreferences не найден в Session");
                return Redirect(Request.Headers["Referer"].ToString());
            }
            var containerForModels = JsonConvert.DeserializeObject<ContainerForModels>(json);

            return View("~/Views/Profiles/Settings.cshtml", containerForModels);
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

            ContainerForModels сontainerForModels = new ContainerForModels(); // создай модель

            if (result == true)
            {
                Console.WriteLine($"Метод ChangeLanguage. статус language изменен в БД");
                _logger.LogInformation($"Метод ChangeLanguage. статус language изменен в БД");

                сontainerForModels = await _accountService.GetContainerForModelsAsync(ClientId);

                if (сontainerForModels == null)
                {
                    Console.WriteLine($"Не удалось получить настройки пользователя после изменения language. Метод ChangeLanguage");
                    _logger.LogError($"Не удалось получить настройки пользователя после изменения language. Метод ChangeLanguage");

                    return Redirect(Request.Headers["Referer"].ToString());
                }
                else
                {
                    if (!string.IsNullOrEmpty(сontainerForModels.UserPreferences?.Language))
                    {
                        var cultureService = HttpContext.RequestServices.GetRequiredService<CultureService>();
                        
                        cultureService.SetLanguageService(сontainerForModels.UserPreferences.Language);

                        

                        Console.WriteLine($"Метод ChangeLanguage. Локализация на основе данных из БД успешно применена");
                        _logger.LogInformation($"Метод ChangeLanguage. Локализация на основе данных из БД успешно применена");
                    }

                    //TempData["UserPreferences"] = JsonConvert.SerializeObject(userPreferences); Но TempData пропадёт, если пользователь обновит страницу (F5) и Выдается ошибка.
                    // Часто юзается при Сценарии Post → Redirect → Get. Минимизация нагрузки на БД. Но нам не подходит
                    

                    HttpContext.Session.SetString("UserPreferences", JsonConvert.SerializeObject(сontainerForModels));

                    return RedirectToAction("OnViewSettings", "Home");
                } 
            }
            else
            {
                Console.WriteLine($"Не удалось изменить статус language. Метод ChangeLanguage");
                _logger.LogError($"Не удалось изменить статус language. Метод ChangeLanguage");
                return Redirect(Request.Headers["Referer"].ToString());
            }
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

            ContainerForModels сontainerForModels = new ContainerForModels(); // создай модель // создай модель

            if (result == true)
            {
                Console.WriteLine($"Метод статус Notifications изменен");
                _logger.LogInformation($"Метод статус Notifications изменен");

                сontainerForModels = await _accountService.GetContainerForModelsAsync(ClientId);


                if (сontainerForModels == null)
                {
                    Console.WriteLine($"Не удалось получить настройки пользователя после изменения Notifications. Метод Notifications");
                    _logger.LogError($"Не удалось получить настройки пользователя после изменения Notifications. Метод Notifications");
                    return Redirect(Request.Headers["Referer"].ToString());
                }
                else
                    return View("~/Views/Profiles/Settings.cshtml", сontainerForModels);  // сюда передай осел жэс модель
            }
            else
            {
                Console.WriteLine($"Не удалось изменить статус Notifications. Метод Notifications");
                _logger.LogError($"Не удалось изменить статус Notifications. Метод Notifications");
                return Redirect(Request.Headers["Referer"].ToString());
            }
        }

        [HttpPost] // НИ В КОЕМ СЛУЧАЕ НЕ ОБЪЕДИНЯЙ ЛОГИКУ ЭТОГО МЕТОДА С МЕТОДОМ Notifications. МЕТОД Notifications обращается к своему сервису, так как он БУЛЕВЫЙ
        public async Task<IActionResult> ChangeScreenTheme(Guid ClientId)  
        {
            Console.WriteLine($"Метод ChangeScreenTheme вызван");
            _logger.LogInformation($"Метод ChangeScreenTheme вызван");

            bool result = await _userPreferencesService.ChangeScreenThemeService(ClientId);

            ContainerForModels сontainerForModels = new ContainerForModels(); // создай модель; // создай модель

            if (result == true)
            {
                Console.WriteLine($"Метод статус ChangeScreenTheme изменен");
                _logger.LogInformation($"Метод статус ChangeScreenTheme изменен");

                сontainerForModels = await _accountService.GetContainerForModelsAsync(ClientId);


                if (сontainerForModels == null)
                {
                    Console.WriteLine($"Не удалось получить настройки пользователя после изменения theme. Метод ChangeScreenTheme");
                    _logger.LogError($"Не удалось получить настройки пользователя после изменения theme. Метод ChangeScreenTheme");
                    return Redirect(Request.Headers["Referer"].ToString());
                }
                else
                    return View("~/Views/Profiles/Settings.cshtml", сontainerForModels);  // сюда передай осел жэс модель
            }
            else
            {
                Console.WriteLine($"Не удалось изменить статус theme. Метод ChangeScreenTheme");
                _logger.LogError($"Не удалось изменить статус theme. Метод ChangeScreenTheme");
                return Redirect(Request.Headers["Referer"].ToString());
            }

            
        }




        // Пока не знаю что с этим делать, но если придумаю, то в принципе логика такая же как и с ChangeScreenTheme  их сервисы оин метод юзают 
        [HttpPost]
        public async Task<IActionResult> ChangeAccountStatus(Guid ClientId)  
        {
            Console.WriteLine($"Метод ChangeAccountStatus вызван");
            _logger.LogInformation($"Метод ChangeAccountStatus вызван");

            bool result = await _userPreferencesService.ChangeAccountStatusService(ClientId);

            ContainerForModels сontainerForModels = new ContainerForModels(); // создай модель // создай модель

            if (result == true)
            {
                Console.WriteLine($"Метод ChangeAccountStatus. статус account_status изменен");
                _logger.LogInformation($"Метод ChangeAccountStatus. статус account_status изменен");

                сontainerForModels = await _accountService.GetContainerForModelsAsync(ClientId);


                if (сontainerForModels == null)
                {
                    Console.WriteLine($"Не удалось получить настройки пользователя после изменения account_status. Метод ChangeAccountStatus");
                    _logger.LogError($"Не удалось получить настройки пользователя после изменения account_status. Метод ChangeAccountStatus");
                    return Redirect(Request.Headers["Referer"].ToString());
                }
                else
                    return View("~/Views/Profiles/Settings.cshtml", сontainerForModels);  // сюда передай осел жэс модель
            }
            else
            {
                Console.WriteLine($"Не удалось изменить статус account_status. Метод ChangeAccountStatus");
                _logger.LogError($"Не удалось изменить статус account_status. Метод ChangeAccountStatus");
                return Redirect(Request.Headers["Referer"].ToString());
            }

        }
     

        [HttpPost]
        public async Task<IActionResult> ChangeFirstAndLastName(Guid Id, string FirstName, string LastName)
        {
            Console.WriteLine($"Метод ChangeFirstAndLastName вызван");
            _logger.LogInformation($"Метод ChangeFirstAndLastName вызван");

            bool result = await _userPreferencesService.ChangeFirstAndLastNameService(Id, FirstName, LastName);

            ContainerForModels сontainerForModels = new ContainerForModels(); // создай модель

            if (result == true)
            {
                Console.WriteLine($"Метод ChangeFirstAndLastName. статус account_status изменен");
                _logger.LogInformation($"Метод ChangeFirstAndLastName. статус account_status изменен");


                сontainerForModels = await _accountService.GetContainerForModelsAsync(Id);


                if (сontainerForModels == null)
                {
                    Console.WriteLine($"Не удалось получить настройки пользователя после изменения account_status. Метод ChangeFirstAndLastName");
                    _logger.LogError($"Не удалось получить настройки пользователя после изменения account_status. Метод ChangeFirstAndLastName");
                    return Redirect(Request.Headers["Referer"].ToString());
                }
                else
                    return View("~/Views/Profiles/Settings.cshtml", сontainerForModels);  // сюда передай осел жэс модель*/
            }
            else
            {
                Console.WriteLine($"Не удалось изменить статус FirstAndLastName. Метод ChangeFirstAndLastName");
                _logger.LogError($"Не удалось изменить статус FirstAndLastName. Метод ChangeFirstAndLastName");
                return Redirect(Request.Headers["Referer"].ToString());
            }

        }

        [HttpPost]
        public async Task<IActionResult> ChangeLogin(Guid Id, string Email)
        {
            Console.WriteLine($"Метод ChangeLogin вызван");
            _logger.LogInformation($"Метод ChangeLogin вызван");

            bool result = await _userPreferencesService.ChangeLoginService(Id, Email);

            ContainerForModels сontainerForModels = new ContainerForModels(); ; // создай модель

            if (result == true)
            {
                Console.WriteLine($"Метод ChangeLogin. Login изменен");
                _logger.LogInformation($"Метод ChangeLogin. Login изменен");



                сontainerForModels = await _accountService.GetContainerForModelsAsync(Id);


                if (сontainerForModels == null)
                {
                    Console.WriteLine($"Не удалось получить настройки пользователя после изменения account_status. Метод ChangeFirstAndLastName");
                    _logger.LogError($"Не удалось получить настройки пользователя после изменения account_status. Метод ChangeFirstAndLastName");
                    return Redirect(Request.Headers["Referer"].ToString());
                }
                else
                    return View("~/Views/Profiles/Settings.cshtml", сontainerForModels);  // сюда передай осел жэс модель*/
            }
            else
            {
                Console.WriteLine($"Не удалось изменить статус Login. Метод ChangeLogin");
                _logger.LogError($"Не удалось изменить статус Login. Метод ChangeLogin");
                return Redirect(Request.Headers["Referer"].ToString());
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
using FaceApp2.Models;
using FaceApp2.services;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using static Org.BouncyCastle.Crypto.Engines.SM2Engine;

namespace FaceApp2.Controllers
{
    // DI (Dependency Injection) внедрение зависимостей - мы нигде явно не создаем экземплекр контроллера, и не передаем ему параметры. ASP.NET Core делает это за нас
  
    public class CultureController : Controller
    {
        private readonly ILogger<CultureController> _logger;
        private readonly CultureService _cultureService;

        public CultureController(ILogger<CultureController> logger, CultureService cultureService)
        {
            _logger = logger;
            _cultureService = cultureService;
        }

        // не нужно явно писать HttpContext.Request.Form в контроллере, потому что ASP.NET Core делает это за вас.  Когда вы создаёте метод контроллера,
        // ASP.NET Core автоматически ищет значение для параметра lan в теле запроса(в том числе и в форме). Это называется модель-связывание(model binding).
        [HttpPost]
        public IActionResult SetLanguage(string language)
        {
            var currentCulture = CultureInfo.CurrentCulture.Name;
            var currentUICulture = CultureInfo.CurrentUICulture.Name;
            Console.WriteLine($"Current culture: {currentCulture}, UI culture: {currentUICulture}");

            if (string.IsNullOrEmpty(language))
            {
                // Вернуть ошибку или перенаправить на главную
                return RedirectToAction("OnMyIndex", "Home");

            }
            _cultureService.SetLanguageService(language);

            var referer = Request.Headers["Referer"].ToString(); // перенаправляет пользователя обратно на ту же страницу, с которой он пришел

            if (!string.IsNullOrEmpty(referer))
            {
                Console.WriteLine("Контроллер отработал нормально");
                return Redirect(referer);
            }

            //return View("~/Views/Exercises/MyIndex.cshtml"); 
            return RedirectToAction("OnMyIndex", "Home");
        }
    }
}

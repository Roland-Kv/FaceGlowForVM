using FaceApp2.Models;
using FaceApp2.services;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace FaceApp2.Controllers
{
    public class HomeController : Controller
    {
        /*private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }*/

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
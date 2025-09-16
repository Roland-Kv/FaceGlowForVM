using FaceApp2.Models;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;

namespace FaceApp2.services
{
    public class CultureService
    {
        // в некоторые в классах-сервисах я просто передаю что то в их методы, а в некоторых классах-сервисах я создаю событие
        // Вызов метода — это прямой способ взаимодействия. Событие — это косвенный - когда нужно, чтобы несколько методов реагировали на одно и то же действие.
        // но в сервисе пишем не событие. Так как  прямая задачу: установить язык. Используем  IHttpContextAccessor. Но почему из контроллера
        // мы используем HttpContext.Request.Form[]; чтоб получить результат от какой то кнопки а в сервисах IHttpContextAccessor. Контроллеры тоже прямой доступ.
        // А Сервисы косвенный. И если понадобится использовать этот сервис в другой момент, без HTTP-запросоа, то просто не будете передавать ничего в конструктор. 
        // Но передача IHttpContextAccessor не является жесткой связью, так как может прийти разное.
        // IHttpContextAccessor — это способ получить данные из веб-запроса, а событие — это способ уведомить другие части приложения о том, что что-то произошло.
        // Это два разных инструмента для разных задач. то есть событие может реагировать на то, что пришло в IHttpContextAccessor это не взаимоисключающее
        // Это это принципиальное архитектурное решение - создать событие если надо, чтобы несколько методов реагировали на полученное из IHttpContextAccessor
        private IHttpContextAccessor _HttpContextAccessor;
        public CultureService(IHttpContextAccessor httpContextAccessor)
        {
            _HttpContextAccessor = httpContextAccessor;
        }

        public void SetLanguege(string languege)
        {
            try
            {
                /*if (string.IsNullOrEmpty(languege))
                {
                    languege = "en"; // по умолчанию английский
                }
                var supportedCultures = new[] { "en", "ru", "fr", "de", "es", "it", "zh", "ja" }; // поддерживаемые языки
                if (!supportedCultures.Contains(languege))
                {
                    languege = "en"; // если пришел неподдерживаемый язык, ставим по умолчанию английский
                }
                var cultureInfo = new CultureInfo(languege);
                CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
                CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;
                // Устанавливаем куку с выбранным языком на 30 дней
                _HttpContextAccessor.HttpContext.Response.Cookies.Append(
                    "AppLang",
                    languege,
                    new CookieOptions { Expires = DateTimeOffset.UtcNow.AddDays(30) }
                );*/

                var httpContext = _HttpContextAccessor.HttpContext;
                // у IHttpContextAccessor есть доступ к HttpContext, который содержит информацию о текущем HTTP-запросе 
                if (httpContext == null)
                {
                    // Обработка случая, когда нет HTTP-контекста
                    // это по сути  По сути, это "промолчать" и ничего не вернуть. но это и ошибку не словить при этом
                    // мы не ловим здесь ошибку в классическом смысле(try-catch). Так как здесь мы ожидаем и обрабатываем некорректные данные
                    // Ловить исключение (try-catch): Этот механизм предназначен для неожиданных сбоев, например, когда файл не найден или отсутствует подключение к базе данных.
                    // Использование try-catch для валидации данных считается плохой практикой, потому что это делает код менее читаемым и производительным.
                    // Но прийти может нал, если форму не выбрали, а кнопку Ок нажали. Но можно сделать Кнопку Ок, чтобы она не отправлялась без выбора/вписанного. И нал не придет
                    return;
                    // а если допустить вводить всё что угодно, то набо обрабатывать типо:  return BadRequest("Unsupported culture.");
                    // return BadRequest("Unsupported culture."); отправляет клиенту ответ HTTP 400 Bad Request с сообщением об ошибке.
                    // return; просто прекращает выполнение метода без отправки ответа клиенту.
                }

                // Эта строка записывает куки с выбранным языком //////////////////////////////////////////////////////////
                httpContext.Response.Cookies.Append( // а почмему тут не в сессию. Что это тут за куки такой?
                    CookieRequestCultureProvider.DefaultCookieName,
                    CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(languege)),
                    new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1) }
                );
            }
            catch (Exception ex)
            {
                // Логируем ошибку, если нужно
                Console.WriteLine($"Error setting language: {ex.Message}");
            }
        }
        

        
    }
}

using FaceApp2.Controllers;
using FaceApp2.Models;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using static System.Formats.Asn1.AsnWriter;

namespace FaceApp2.services
{
    // Просто вернуть return это Обработка случая, когда нет HTTP-контекста
    // это по сути  По сути, это "промолчать" и ничего не вернуть. но это и ошибку не словить при этом
    // мы не ловим здесь ошибку в классическом смысле(try-catch). Так как здесь мы ожидаем и обрабатываем некорректные данные
    // Ловить исключение (try-catch): Этот механизм предназначен для неожиданных сбоев, например, когда файл не найден или отсутствует подключение к базе данных.
    // Использование try-catch для валидации данных считается плохой практикой, потому что это делает код менее читаемым и производительным.
    // Но прийти может нал, если форму не выбрали, а кнопку Ок нажали. Но можно сделать Кнопку Ок, чтобы она не отправлялась без выбора/вписанного. И нал не придет

    // а если допустить вводить всё что угодно, то набо обрабатывать типо:  return BadRequest("Unsupported culture.");
    // return BadRequest("Unsupported culture."); отправляет клиенту ответ HTTP 400 Bad Request с сообщением об ошибке.
    // return; просто прекращает выполнение метода без отправки ответа клиенту.

    // в некоторые в классах-сервисах я просто передаю что то в их методы, а в некоторых классах-сервисах я создаю событие
    // Вызов метода — это прямой способ взаимодействия. Событие — это косвенный - когда нужно, чтобы несколько методов реагировали на одно и то же действие.
    // но в сервисе пишем не событие. Так как  прямая задачу: установить язык. Используем  IHttpContextAccessor. Но почему из контроллера
    // мы используем HttpContext.Request.Form[]; чтоб получить результат от какой то кнопки а в сервисах IHttpContextAccessor. Контроллеры тоже прямой доступ.
    // А Сервисы косвенный. И если понадобится использовать этот сервис в другой момент, без HTTP-запросоа, то просто не будете передавать ничего в конструктор. 
    // Но передача IHttpContextAccessor не является жесткой связью, так как может прийти разное.
    // IHttpContextAccessor — это способ получить данные из веб-запроса, а событие — это способ уведомить другие части приложения о том, что что-то произошло.
    // Это два разных инструмента для разных задач. то есть событие может реагировать на то, что пришло в IHttpContextAccessor это не взаимоисключающее
    // Это это принципиальное архитектурное решение - создать событие если надо, чтобы несколько методов реагировали на полученное из IHttpContextAccessor
    // Но даже при IHttpContextAccessor контроллер нужем. Просто если HttpContext доступен в контроллере, это не означает, что его нужно передавать дальше.
    // тТакой подход нужно применять со многими сервисами НО тем сервисам, которым действительно нужен доступ к данным из HTTP-запроса или
    // которые должны что-то записать в HTTP-ответ (например, куки).
    // Юзай IHttpContextAccessor когда надо записать что в куки получить инфу о пользователе из HTTP-контекста.
    // Не юзай IHttpContextAccessor когда работа с БД, сендишь электронные письма.
    // В контроллере можно использовать HttpContext.Request.Form, а в сервисе — IHttpContextAccessor. Эти два подхода не исключают друг друга.
    // Контроллер использует HttpContext.Request.Form для получения. Сервис использует IHttpContextAccessor для доступа к контексту,(напр, чеб сохранить эти данные в куках).


    //private readonly IServiceScopeFactory _scopeFactory; в сервисе это: // не нужно регистрировать вручную в програмс. Он регистрируется автоматически
    // Если напрямую внедрить Scoped-сервис в Singleton-сервис, возникнет проблема: Scoped-сервис не существует, когда Singleton создаётся.
    // о сути, ваш Singleton "захватывает" экземпляр Scoped-сервиса, и этот экземпляр становится постоянным.
    // Это значит, что Singleton-сервис сохраняет ссылку на один-единственный экземпляр. Поэтому надо юзать IServiceScopeFactory
    // Поэтому не внедряйте Scoped-сервисы в Singleton-сервисы напрямую через конструктор, даже тот же IHttpContextAccessor
    // но это считается антипаттерном Singleton сервис получает ссылку на фабрику, которая умеет создавать новые "области видимости" (scopes) для каждого вызова.
    // это считается антипаттерном потому что Нарушение принципа ясности(скрывает истинный жизненный цикл), сложность, расшияемость

    public class CultureService 
    {
        
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<CultureService> _logger;

        public CultureService(IHttpContextAccessor httpContextAccessor, ILogger<CultureService> logger)  // Внедряем только IServiceScopeFactory  
        {
            _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
            _logger = logger as ILogger<CultureService> ?? throw new ArgumentNullException(nameof(logger));
            //_scopeFactory = scopeFactory;
        }

        public void SetLanguageService(string language)
        {

            try
            {
                // Получаем IHttpContextAccessor из созданной области видимости
                //var httpContextAccessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
                var httpContext = _httpContextAccessor.HttpContext;
                // у IHttpContextAccessor есть доступ к HttpContext, который содержит информацию о текущем HTTP-запросе

                if (httpContext == null)
                {
                    Console.WriteLine("HttpContext is null. Cannot set language cookie.");
                    _logger.LogWarning("HttpContext is null. Cannot set language cookie.");
                    return;
                }

                // Получаем текущий куки 
                var existingCookie = httpContext.Request.Cookies[CookieRequestCultureProvider.DefaultCookieName];
                // получаем культуру из куки
                var parsedCulture = CookieRequestCultureProvider.ParseCookieValue(existingCookie);
                //Извлекаем строку языка из него(например, "en", "ru", "fr")
                var existingCulture = parsedCulture?.Cultures.FirstOrDefault().Value;


                // Если куки нет или язык в куках не совпадает с переданным языком
                if (string.IsNullOrEmpty(existingCulture) || !string.Equals(existingCulture, language, StringComparison.OrdinalIgnoreCase))
                {
                    // Удаляем старую куку, если есть
                    if (!string.IsNullOrEmpty(existingCulture))
                    {
                        httpContext.Response.Cookies.Delete(CookieRequestCultureProvider.DefaultCookieName);
                        Console.WriteLine($"Удалена старая кука культуры: {existingCulture}");
                        _logger.LogInformation($"Удалена старая кука культуры: {existingCulture}");

                    }



                    // Устанавливаем новую культуру
                    // кука установлена в ответе — но ее учтут только при следующем запросе (браузер сохранит куку после ответа)
                    var culture = new CultureInfo(language);
                    CultureInfo.DefaultThreadCurrentCulture = culture;
                    CultureInfo.DefaultThreadCurrentUICulture = culture;

                    httpContext.Response.Cookies.Append(
                        CookieRequestCultureProvider.DefaultCookieName,
                        CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(language)),
                        new CookieOptions
                        {
                            Expires = DateTimeOffset.UtcNow.AddYears(1),
                            IsEssential = true // Важно для GDPR
                        }
                    );


                    Console.WriteLine($"Кука культуры обновлена/создана. Новый язык: {language}");
                    _logger.LogInformation($"Кука культуры обновлена/создана. Новый язык: {language}");
                    Console.WriteLine($"Сервис SetLanguageService отработал нормально, установлено значение {language} ");
                    _logger.LogInformation($"Сервис SetLanguageService отработал нормально, установлено значение {language} ");
                    //ВООТ зачем нужен IHttpContextAccessor. Ты не можежешь записать данные в куку, просто имея строковую переменную.
                    //Кука является частью HTTP-ответа, а значит, нужен доступ к объекту HttpContext
                    // Как только куки добавлены, метод вашего сервиса завершается. Затем пользователь перенаправляется на ту страницу, на которой он был. 
                    // При следующем запросе браузер автоматически отправит эти куки обратно на сервер, включая в заголовки запроса новые куки.
                    // Middleware-компонент локализации ASP.NET Core перехватывает этот запрос, считывая установленные вами куки.
                    // На основе значения из куки (ru-RU или en-US) middleware автоматически устанавливает CurrentCulture и CurrentUICulture для потока этого запроса.
                    // И представления или контроллеры  автоматически загружают соответствующий .resx-файл для культуры. Но почему не сессии HttpContext.Session.SetString()
                    // Прсто HttpContext.Session.SetString() и httpContext.Response.Cookies.Append() — это разные вещи. А куки для языка норма подход.
                    // Куки хранятся на стороне браузера пользователя, без сохранения состояния (stateless). Неконфиденциальные данные( темы или язык).
                    // Сессия на стороне веб-сервера с сохранением состояния (stateful). Временные, конфиденциальные данные(товары в корзине или состояние аутентификации)
                    // Сессии забудут языковые предпочтение через короткое время. Ваще HttpContext.Session можно использовать в сервисах, но это не подходящий инструмент
                }
                else
                {
                    // Язык совпадает — ничего не делаем
                    Console.WriteLine($"Кука уже установлена с нужным языком: {language}. Обновление не требуется.");
                    _logger.LogInformation($"Кука уже установлена с нужным языком: {language}. Обновление не требуется.");
                }
            }
            catch (Exception ex)
            {
                // Логируем ошибку, если нужно
                Console.WriteLine($"Error setting language: {ex.Message}");
                _logger.LogError($"Error setting language: {ex.Message}");
            }
        }
    }
}

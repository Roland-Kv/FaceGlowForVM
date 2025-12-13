using FaceApp2.Models;
using FaceApp2.services;
using FaceApp2.Sources;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MimeKit.Cryptography;
using Npgsql;
using System;
using System.ComponentModel;
using System.Data;
using System.Reflection.Metadata;
using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;

namespace FaceApp2.Controllers
{
    // "ConnectionStrings": {"PostgresConnection": "Host=localhost;Port=5433;Username=postgres;Password=shpak333;Database=postgres"},
    public class AccountController : Controller
    {
        private readonly AccountService _accountService;

        private readonly CultureService _cultureService;

        private readonly SendCodeOnMale _sendCodeOnMale;

        private readonly ILogger<AccountController> _logger;

        public AccountController(AccountService accountService, ILogger<AccountController> logger, CultureService cultureService, SendCodeOnMale sendCodeOnMale)
        {
            this._cultureService = cultureService;
            this._accountService = accountService;
            this._logger = logger;
            this._sendCodeOnMale = sendCodeOnMale;
        }

        // Контроллер не живёт между запросами, поэтому никакого кэширования ты не получишь. Это к тому, что статистически вряд ли получится создать модели, один раз в бд обратиться и 
        // присвоить значения(мол типо чтоб кажый раз из методов контроллера не дергать сервисы, которые дергают бд). Это антипатерн. Контроллеры - это просто обработчики запросов.
        // Плюс Конструктор контроллера не может быть async, поэтому если твой сервис возвращает Task или Task<T>, ты не сможешь await его в конструкторе.
        // Просто кэшируй, чтоб в бд не обращаться постоянно, если это данные, которые не часто меняются. Но кэшить в в сервисе (бизнес-логике) надо а не в контроллере (веб-уровне).
        // так как Принцип единственной ответственности (SRP). 
        // Регистрация
        [HttpPost]
        public async Task<IActionResult> ProfileCreate(string FirstName, string LastName, string UserEmail, string Password, string RepeatPassword, string Age)   // вызываем ProfileCreateServices из сервиса AccountService
        {
            try
            {
                Client client = new Client();
                UserPreferences userPreferences = new UserPreferences();

                Console.WriteLine("Метод ProfileCreate вызван!");
                _logger.LogInformation("Метод ProfileCreate вызван!");

                // Подключение к Postgres (замени строку подключения на свою)
                //string connectionString = "Host=localhost; Port=5433; Username=postgres;Password=shpak333;Database=postgres";      //Port=5433 
                // Для работы с БД можно использовать EF Core и нативный драйвер(Npgsql, SqlClient и т.д.).
                // EF Core требует специального провайдера для каждой СУБД, и для PostgreSQL как раз используется Npgsql

                // Заполнение данных клиента
                /*client.FirstName = HttpContext.Request.Form["FirstName"];
                client.LastName = HttpContext.Request.Form["LastName"];;*/

                client.FirstName = FirstName;
                client.LastName = LastName;
                client.Email = UserEmail;
                client.Password = Password;
                client.RepeatPassword = RepeatPassword;

                if (!int.TryParse(Age, out int ageNumber))
                {
                    Console.WriteLine($"Исключение в методе ProfileCreate: Не верный тип данных");
                    _logger.LogError($"Исключение в методе ProfileCreate: Не верный тип данных");
                    return View("~/Views/Registration.cshtml");
                }

                if (ageNumber < 10 || ageNumber > 99)
                {
                    Console.WriteLine($"Исключение в методе ProfileCreate: Не верный диапазон данных");
                    _logger.LogError($"Исключение в методе ProfileCreate: Не верный диапазон данных");
                    return View("~/Views/Registration.cshtml");
                }
                client.Age = ageNumber;

                

                bool isStrongOr = await _accountService.IsPasswordStrongOrNot(client.Password); // проверяем сильный ли пароль(наш метод)
                if (isStrongOr == false)
                {
                    Console.WriteLine($"Исключение в методе ProfileCreate: Слабый или пустой пароль");
                    _logger.LogError($"Исключение в методе ProfileCreate: Слабый или пустой пароль");
                    return View("~/Views/Registration.cshtml");
                    //return BadRequest("Слабый пароль"); // визуально вернул то, же что и Content, но они возвращают разные типы HTTP-ответов. 400 Bad Request, 200 OK Content
                } // когда нужно вернуть произвольный текст, простое сообщение

                /////////////////////////////////////////////////////////ПОЧЕМУ У ТЕБЯ ЭТИ ДАННЫЕ ВООБЩЕ ПРИСВАИВАЮТСЯ ТУТ????????

                userPreferences.Theme = "light"; // по умолчанию
                userPreferences.Language = "en"; // по умолчанию
                userPreferences.NotificationsEnabled = true; // по умолчанию
                userPreferences.LastCompletedDay = 1; // по умолчанию
                userPreferences.LastLoginDate = DateTime.UtcNow; // по умолчанию
                userPreferences.AccountStatus = "active"; // по умолчанию
                userPreferences.LastWatchedVideoId = null; // по умолчанию

                var container = await _accountService.ProfileCreateServices(client, userPreferences, "Admin");
                if (container.ErrorMessage != null) // Проверяем, есть ли сообщение об ошибке в контейнере
                {
                    TempData["ErrorMessage"] = container.ErrorMessage;
                    return View("~/Views/Registration.cshtml");
                }

                if (container != null)
                {
                    AuthenticationResult authenticationResult = new AuthenticationResult
                    {
                        ClientId = container.Client.Id,
                        Email = container.Client.Email,
                        Role = container.Client.Role,
                        Language = "en",
                        AccountStatus = container.UserPreferences.AccountStatus
                    };
                    
                    await SignInUser(authenticationResult);
                  
                    return RedirectToAction("LoginGoOnProfile", "Account");
                }
                else
                {
                    Console.WriteLine("Ошибка при создании профиля. Метод ProfileCreate");
                    _logger.LogError("Ошибка при создании профиля. Метод ProfileCreate");
                    return View("~/Views/Registration.cshtml");
                }  // так как просто ASP.NET не может найти представление (View) "Registration" в ожидаемых местах.

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Исключение в методе ProfileCreate: {ex.Message}");
                _logger.LogError($"Исключение в методе ProfileCreate: {ex.Message}");
                return View("~/Views/Registration.cshtml");
            }
            
            // Допустим, у сервера 4 потока, и 4 пользователя одновременно вызывают метод, и 5-й пользователь не может обработаться сразу — его запрос ждёт в очереди.
            // Если таких запросов много, сервер начинает лагать. Это и есть блокировка потока, если часть кода не асинг.  Как понять, есть ли блокировка?
            // при нагрузке сервер медленно отвечает, хотя CPU не загружен на 100%.  Добавь логи, Если между сообщениями большой промежуток, но CPU не загружен — возможно, есть синхронная блокировка.
        }

        // Если клиентское приложение (не MVC), то: return auth != null ? Json(auth)  : Unauthorized();  
        // Возвращаем и клиента, и токен в JSON. Клиент сохраняет токен в localStorage и использует для последующих запросов.

        // А вообще в чистом MVC без API/SPA это не нужно. Вместо JWT используйте стандартную куки-аутентификацию (SignInManager в ASP.NET Core Identity).
        // Но если всё же JWT то:
        // Для традиционного MVC (рендеринг на сервере) можно сохранять токен в куки, или передать токен в View, или комбинированный подход(рекомендуется)
        // Но зачем JWT-токен сохраняют в куки, даже в чистом MVC. Защита от XSS. Если хранишь JWT в localStorage его можно украсть через XSS-атаку(например, вставив вредоносный JS - код).
        // Сохраняешь JWT в HttpOnly-куки → JavaScript не может его прочитать (значит, украсть сложнее). Сервер автоматически подставляет куки в заголовки при API-запросах.
        // Если у тебя гибрид (MVC + API) Пользователь логинится → сервер кладёт JWT в HttpOnly-куки. При загрузке страницы браузер автоматически отправляет куки с токеном.
        // Твой backend(MVC-контроллер или API) проверяет куки и разрешает доступ. ➡ Итог: Один токен работает и для MVC, и для API.
        //  Если твой фронтенд и бэкенд на разных доменах. Браузеры блокируют передачу JWT в заголовках между разными доменами(CORS). Но куки могут передаваться, если настроить SameSite и Secure.
        // ➡ Итог: Куки — простой способ авторизации в распределённых системах.
        // Когда это НЕ нужно? Если у тебя чистое MVC(нет API, нет SPA) → используй обычные авторизационные куки(сессионные для другого). 
        // Если фронтенд полностью отделён(SPA +API) → тогда localStorage +заголовок Authorization.
        // Но так же JWT несёт в себе данные (например, UserId, Role), и если вы их декодируете на клиенте (через JavaScript), то можете показывать/скрывать UI-элементы 
        // без запросов к серверу, а в классической сессии так не получится — статус аутентификации проверяется только на сервере.


        // Рендеринг на сервере: Сервер генерирует полный HTML для каждой страницы. Каждая ссылка = новый запрос к серверу:
        // Пользователь кликает на ссылку → браузер отправляет новый HTTP-запрос → сервер возвращает новую HTML-страницу → браузер полностью перезагружает документ.
        // Сервер полностью контролирует отображение, клиент (браузер) лишь показывает готовый HTML.  Нет сложного клиентского JS, который мог бы обновлять контент
        // без перезагрузки. Поэтому МVC это часто перезапуск страниц. Браузер каждый раз ходит к серверу за HTMLем. Браузер не имеет встроенного мозга
        // для динамических обновлений (если только не добавить JS вручную).Браузер просто выкидывает старую страницу и грузит новую

        // А вот SPA (Single Page Application) нет. Это Client-Side Rendering. Сервер только отдаёт данные (JSON), а не HTML. Здесь браузер грузит index.html + app.js 
        // всего один раз(как скачал приложение на телефон). Ты кликаешь на ссылку → JS не даёт браузеру перезагрузиться (блокирует стандартное поведение).
        // Вместо этого JS тихо запрашивает данные у сервера(как мессенджер шлёт сообщения без перезапуска). Получив данные, JS быстро меняет только нужный блок на стр.
        // JS подменяет куски страницы изнутри (без перезагрузки). Да, после первой загрузки JS код(React/Vue/Angular) становится «хозяином» браузера:
        // Перехватывает клики по ссылкам.  Делает фоновые запросы к API(без перезагрузки).  Самостоятельно решает, как обновить интерфейс(меняет DOM).
        // Браузер просто исполняет JS-код и отображает результат.


        // В чистом MVC, где весь UI рендерится на сервере, юзание JWT (хранимого в куках) будет работать, но с некоторыми особенностями.
        // Пользователь вводит логин/пароль → сервер проверяет их и генерирует JWT. Сервер записывает JWT в HTTP-only куку (для защиты от XSS).
        // Кука отправляется браузеру и автоматически прикрепляется к каждому запросу. Потом Проверка токена: При каждом запросе сервер читает JWT из куки, 
        // проверяет подпись и срок действия. Если токен валиден → пользователь аутентифицирован.  Если нет → редирект на страницу входа.
        // Доступ к данным пользователя.  В отличие от сессии, JWT содержит данные(например, UserId, Role) прямо в токене.
        // Сервер может декодировать JWT и использовать данные без запроса в БД.

        // Если в ASP.NET MVC использовать JWT без HttpOnly-куки, то механизм работы будет отличаться. Пользователь вводит логин/пароль → сервер генерирует JWT.
        // Сервер записывает JWT в обычную куку(без HttpOnly). Браузер сохраняет куку и может читать её через JavaScript. При каждом запросе сервер: 
        // Либо читает JWT из куки (если Middleware настроен на это). Либо ожидает токен в заголовке Authorization (если API-запросы).
        // Оба типа кук(обычные и HttpOnly) передаются в HTTP-запросах одинаково, но различаются в доступности через JavaScript.

        // В SPA (Single Page Application), где рендеринг происходит на клиенте, JWT работает иначе, чем в MVC. Пользователь вводит логин/пароль → SPA отправляет запрос
        // на бэкенд (обычно POST). Сервер проверяет данные и возвращает JWT (обычно в JSON-ответе). SPA сохраняет токен (обычно в localStorage или sessionStorage).
        // При каждом запросе к API SPA добавляет JWT в заголовок. Сервер проверяет токен и возвращает данные (или ошибку 401 Unauthorized)
        // SPA может декодировать JWT (без проверки подписи!) для получения данных пользователя (например, роли). На основе этих данных показывается/скрывается интерфейс.
        // Минусы JWT в SPA  Уязвимость к XSS(если токен в localStorage, его может украсть вредоносный JS). Как улучшить безопасность - юзать куки вместо localStorage
        // (если SPA и API на одном домене). А если не на одном?

        // Если в SPA используется JWT, сохранённый в куках (вместо localStorage), механизм работы меняется. Такое уже ближе к традиционным веб-приложениям,
        // но с клиентским рендерингом. Пользователь вводит логин/пароль → SPA отправляет запрос на бэкенд. Сервер проверяет данные генерирует JWT и устанавливает его
        // в HttpOnly-куку: При каждом запросе к API (даже из SPA) кука jwt отправляется автоматически. Сервер проверяет JWT из куки и возвращает данные или 401 Unauthorized.
        // Лучшая защита от XSS  Кука с HttpOnly недоступна для JavaScript → токен не украдут через XSS. Автоотправка токена(не нужно вручную добавлять в запрос)
        // Минусы SPA не видит JWT - клиент не может декодировать токен для быстрого получения ролей/логина. 
        // Вывод: когда использовать JWT в куках в SPA? Если безопасность важнее удобства (нет доступа к токену из JS → защита от XSS).
        // Если SPA и API на одном домене (иначе будут проблемы с CORS + куками). Если не нужен мгновенный доступ к данным пользователя 
        // Альтернативы
        // 1) JWT в localStorage а не в HttpOnly-куках. - Eсли токен нужен в JS (например, для WebSockets) - Проще для SPA, но уязвим к XSS. 
        // 2) Сессии (классические куки)

        // CORS (Cross-Origin Resource Sharing) — это механизм безопасности в браузерах, который ограничивает межсайтовые HTTP-запросы.
        // межсайтовые запросы - это отправляемые с одного сайта (домена) к другому.
        // Напр: Загрузка изображений с другого домена, или AJAX-запросы к API другого сайта 
        // AJAX (Asynchronous JavaScript And XML) — технология отправления данных на сервер и получать их с сервера без перезагрузки страницы.
        // Несмотря на название, сегодня AJAX чаще работает с JSON, а не XML. Асинхронность — страница не блокируется во время запроса, т.е. это
        // динамическая загрузка контента (например, бесконечная лента в соцсетях), отправка форм без перезагрузки (например, комментарии на сайте).


        // ВОЗМОЖНО СДЕЛАТЬ и использование сессии для хранения JWT-токена. Не знаю насколько это норм) Сессия и JWT-токен — это разные аутентификации, но возможно
        // комбинировать. Генерится JWT-токен, но не отдаёте его клиенту напрямую, а сохраняете в серверной сессии. Это значит что 
        // Клиент получает только идентификатор сессии (обычно в cookie ASP.NET_SessionId). Сервер хранит JWT в своей памяти (или Redis, если сессии распределённые)
        // При каждом запросе сервер достаёт JWT из сессии и проверяет его.
        // Плюсы: токен не доступен из JavaScript (защита от XSS). не нужно думать, куда класть JWT у клиента (localStorage/cookie). Совместимость с MVC 
        // Минусы: Потеря преимуществ JWT: если токен хранится на сервере, то это уже не stateless. Зависимость от сессии: если сервер перезапустится, сессия (и токен) пропадут.
        // если будете делать кластер серверов, нужно настраивать распределённое хранилище сессий, например, Redis
        // Вывод: это "гибрид", который не использует все плюсы JWT. Если MVC — можно и вовсе использовать обычные сессии без JWT.

        // ЗАПОМНИ Куки всегда используются в сессиях (MVC), но не всегда в JWT (особенно в SPA).
        // MVC + сессии Куки обязательны (идентификатор сессии ASP.NET_SessionId хранится в куке). Без кук сессии не работают.
        // MVC/SPA + JWT в HTTP-only куках. Куки обязательны(JWT хранится в защищённой куке).
        // SPA + JWT в localStorage/sessionStorage. Куки не нужны(токен хранится в браузере и передаётся в заголовке Authorization).
        // SPA + JWT в обычных куках (без HttpOnly). Куки есть, но они уязвимы к XSS(редко используется).
        // Вывод: В чистом API (без браузера) токен может передаваться только в заголовках. JWT может работать без кук (если токен в localStorage/headers)



        //////////////// КОРОЧЕ
        // если mvc с использование jwt то в http куках, а еще лучше просто сессию, и не делать мозги. А если spa то jwt  не в  http куках, а в lokalStorage
        // 1.Если у тебя чистое MVC(серверный рендеринг) Лучший вариант: Обычные сессии(Session в ASP.NET). Почему? Проще, безопаснее(нет XSS / CSRF - рисков, как с JWT).
        // Не требует лишней сложности с токенами. Если MVP — не заморачивайся с JWT без реальной нужды. ➡ Альтернатива: JWT в HttpOnly + Secure куках(если прям очень хочется).
        // Но зачем? Сессии делают то же самое без головной боли.
        // 2.Если у тебя SPA(клиентский рендеринг) Лучший вариант: JWT в localStorage + отправка в заголовке Authorization: Bearer. Почему? Стандартный подход для SPA.
        // Не нужно возиться с куками и CORS. Но: Уязвимо к XSS(если злоумышленник внедрит вредоносный JS, он украдет токен). Для MVP это допустимо, но в продакшене
        // добавь: Короткий срок жизни токена(15 - 30 минут). Refresh - токены(для продления сессии).
        // 3.Гибрид(MVC + немного SPA) ?  Если основной код — MVC, но есть парочка AJAX-запросов: Используй сессии для MVC +JWT для API(если запросы редкие).
        // Если SPA - часть растёт — переходи на полноценный JWT в localStorage.
        // Итог для твоего MVP:  MVC(серверный рендеринг) ? → Сессии(проще и безопаснее). SPA(клиентский рендеринг) ? → JWT в localStorage(стандарт для API).
        // Сомневаешься? Выбирай сессии — всегда можно добавить JWT позже. Главное — не усложняй без необходимости. MVP должен работать, а не быть идеально масштабируемым сходу.

        // HttpOnly — это параметр куки(true/false), который запрещает доступ к ней из JavaScript. Невидимы для JavaScript → их нельзя прочитать или изменить через document.cookie.
        // Куки всегда отправляются в HTTP-запросах. HttpOnly не предотвращает отправку, но скрывает куки от JS.
        // Для полной защиты нужен комплекс: HttpOnly + Secure + SameSite + CSRF-токены. Короче сессию делай, и мозги не парь.

        // AJAX-запросы (Asynchronous JavaScript and XML) — это технология, позволяющая отправлять и получать данные с сервера без перезагрузки страницы.
        // JavaScript создает запрос к серверу (например, за новыми данными). Сервер обрабатывает запрос и возвращает ответ (обычно в JSON или XML).
        // Браузер получает ответ и динамически обновляет страницу.


        // Атрибуты HTTP-методов ([HttpPost], [HttpGet] и т. д.) ставятся только над методами контроллеров, а не над сервисами. Т.к. контроллеры обрабатывают HTTP-запросы.
        // В случае входа в систему тоже HttpPost заюзаем, т.к. передаём логин и пароль через Request.Form, а это POST-данные (обычно отправляются через <form method="post">).
        // Если не указать[HttpPost], метод может быть вызван GET-запросом(например, через URL), и тогда Request.Form будет пустым, и это ошибка. Потому на нал и чекаем
        // Короче, когда метод контроллера принимает какие то данные на вход, из форм, атрибут всегда post
        // Когда использовать [HttpGet]? Если данные приходят через URL (например, /user?id=123) или если метод просто загружает страницу (без отправки данных) 

        // Через [HttpGet] не работает // паттерн Post-Redirect-Get. соблюдай и везде сможешь возвращаться назад походу
        [HttpPost]
        public async Task<IActionResult> Authentication(string UserEmail, string Password)
        {
            Console.WriteLine("Метод Authentication вызван!");
            _logger.LogInformation("Метод Authentication вызван!");

            AuthenticationResult authenticationResult = await _accountService.AuthenticationService(UserEmail, Password);

            if (authenticationResult.ErrorMessage != null) // Проверяем, есть ли ошибка в контейнере
            {
                authenticationResult.ErrorMessage = Resources.Incorrect_login_or_password;
                TempData["ErrorMessage"] = authenticationResult.ErrorMessage;
                return View("~/Views/Authentication.cshtml");
            }
            if (authenticationResult.AccountStatus == "blocked") // Проверяем, есть ли сообщение об ошибке в контейнере blocked
            {
                authenticationResult.ErrorMessage = Resources.Account_is_blocked;
                TempData["ErrorMessage"] = authenticationResult.ErrorMessage; //= "blocked"; // Resources.Account_is_blocked;
                return View("~/Views/Authentication.cshtml");
            }

            if (authenticationResult != null)
            {
                // Сохраняем данные в сессию
                //HttpContext.Session.SetString("UserId", client.Id.ToString());
                //HttpContext.Session.SetString("UserLogin", client.Login); // а логин в сессию для логирования или быстрого доступа без запроса к БД(ну так, для чего то)
                //HttpContext.Session.SetString("UserRole", client.Role); // Вы не храните пароль в сессии (это правильно), но в классе Client он есть. Убедитесь, что: Пароль не логируется и не возвращается в API-ответах.

                await SignInUser(authenticationResult);

                return RedirectToAction("LoginGoOnProfile", "Account");
            }
            else
            {
                Console.WriteLine("Ошибка при получении профиля. Метод Authentication");
                _logger.LogError("Ошибка при получении профиля. Метод Authentication");
                return View("~/Views/Authentication.cshtml");  // если клиент налл. но это может быть и что хэши разные и логина такого нет, смотри сервис. 

            }
        }

        private async Task SignInUser(AuthenticationResult authResult)
        {
            var claims = new List<Claim>
            {
                // почему не new Claim(ClaimTypes.Email, authResult.Email). Так как ClaimTypes.Email желательно, для валидного, трушного email юзать. 
                // а в ClaimTypes.Name можно и email и логин юзать(т.е. строку). Ваще ASP.NET Identity/ClaimsPrincipal не проверяет формат, но некоторые библиотеки могут заругаться, т.к. ждут валидность
                new Claim(ClaimTypes.Name, authResult.Email),
                new Claim(ClaimTypes.Role, authResult.Role),
                new Claim("ClientId", authResult.ClientId.ToString())
            };

            var claimsIdentity = new ClaimsIdentity(claims, "Cookies");
            var authProperties = new AuthenticationProperties { IsPersistent = false };

            await HttpContext.SignInAsync(
                new ClaimsPrincipal(claimsIdentity),
                authProperties
            );

            _cultureService.SetLanguageService(authResult.Language ?? "en");

        }
        // В Claims (а, соотв. и в cookie) следует хранить только минимально необходимую инфу для идентиф и авториз пользователя.
        // Использовать Claims для хранения всего объекта Client — это плохая практика(Размер куки, производительность, безопасность(мало данных при перехвате куки)).
        // cookie с клаймами передаётся при каждом запросе на сервер; большие клаймы = больше размер cookie = нагрузка на сеть и это антипатерн.
        // Клаймы по смыслу — это часть системы безопасности, а не механизм передачи состояния. Это разные уровни ответственности.

        // Session требует выделения памяти на сервере для каждого пользователя. Это может стать проблемой, когда у вас будет много активных пользователей.
        // Claims же работают на стороне клиента (браузера) и не создают такой нагрузки на сервер. Поэтому их зачеркнем 
        /* HttpContext.Session.SetString("UserId", client.Id.ToString());
         HttpContext.Session.SetString("UserLogin", client.Login); 
         HttpContext.Session.SetString("UserRole", client.Role);*/

        // Создаем аутентификационные куки (обязательно и для [Authorize]). это не JWT
        // JWT — это  (JSON Web Token), представляет собой строку в формате xxxxx.yyyyy.zzzzz, содержащую данные в JSON-формате.
        // Кука в SignInAsync — это зашифрованные/бинарные данные, созданный ASP.NET Core. Её нельзя прочитать на клиенте(в отличие от JWT).
        // JWT хранится	в Кука/LocalStorage/заголовок, а ASP.NET Cookie Auth хранится только в куке (HttpOnly)

        // // Сессии не нужны, если данные есть в Claims! Убери дублирование.
        // Смотри - возвращается вью профиля, вроде юзер в систему зашел, но данные сессии доступны только во время текущего взаимодействия (до закрытия браузера).
        // но вошедший пользователь не аутентифицирован для системы[Authorize], и вот он обновляет страницу и получит ошибку 401 (не авторизован)
        // Потому что куки аутентификации не установлены, а [Authorize] их проверяет.

        // TempData для временного хранения данных между двумя последовательными запросами. Идеально для передачи сообщений (например, ошибок) при редиректах.
        // Допустим, пользователь заходит в систему, но роль не совпадает, и перенаправляется опять на вход. И чтоб сообщение вышло, мол прав доступа нет, а то не поймет
        // TempData Время жизни	до следующего запроса. После редиректа сохраняется. Тип данных object.
        // ViewBag/ViewData Время жизни только текущий запрос. После редиректа теряется. Тип данных динамический.
        // Если без редиректа, а сразу вью возвращаем то юзаем ViewBag/ViewData, потому что второго запроса нет/
        // Зачем редирект, если просто метод можно вызвать? Т.к. без него плохо: URL в браузере не меняется (там остается/Login, хотя вы уже на странице профиля).
        // И При обновлении страницы (F5) форма логина отправится снова (дублирование действий, клиент оплатил, обновил страницу, и у него второй раз снялось "круто").
        // А с редиректом URL меняется на /Profile — и страницу можно обновлять без дублирования действий, и браузер не кэширует данные формы (безопаснее).
        // И с ним Пост-запросы (POST) будут перенаправлять на GET — это правило HTTP (иначе возможны ошибки). Но редирект не передает в метод сложный объект(класс)
        // HTTP-редиректы предназначены для перенаправления браузера на новый URL, и сложные объекты не могут быть сериализованы в параметры URL напрямую.

        // Session и TempData больше подходят для временных данных, которые не относятся к идентичности пользователя. Claims — это часть вашей идентичности. Все, что касается аутентификации и авторизации пользователя (его ID, имя, роль), должно быть в Claims. 
        // Получаем Id из Claims И КСТАТИ, так именно браузерная кнопка назад работает, куки клаймс же на клиенте хранятся
        // User — это свойство класса Controller в ASP.NET. Это объект ClaimsPrincipal, который содержит один или несколько ClaimsIdentity, а те содержат коллекцию Claims.
        // Свойству User ничего не присваивается напрямую, а фреймворком. HttpContext.SignInAsync(...) создаёть защищенный файл cookie с данными(Claims) и отправляет его в браузер.
        // Браузер сохраняет этот cookie. При каждом новом запросе к нашему сайту он автоматически отправляет этот cookie обратно на сервер. middleware перехватывает входящий запрос,
        // считывает cookie, расшифровывает его и восстанавливает объект ClaimsPrincipal

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> LoginGoOnProfile()  
        {
            Console.WriteLine("Метод LoginGoOnProfile вызван!");
            _logger.LogInformation("Метод LoginGoOnProfile вызван!");

            var clientIdClaim = User.FindFirst("ClientId");
            Guid clientId = Guid.Empty;

            // если нал или не получилось присвоить 
            if (clientIdClaim == null || !Guid.TryParse(clientIdClaim.Value, out clientId)) 
            {
                Console.WriteLine("Id не найден или неверный. Метод LoginGoOnProfile");
                _logger.LogInformation("Id не найден или неверный. Метод LoginGoOnProfile");
                return RedirectToAction("Authentication", "Account");
            }

            // убери здесь повторное использование БД, И юзай сессию. Так ты и БД не нагружаешь, и клаймс-cookie не раздул, и настройки не теряются.
            //Client client = await _accountService.GetClientByIdAsync(clientId);
            //UserPreferences userPreferences = await _accountService.GetUserPreferencesByClientIdAsync(clientId);
            ContainerForModels container = await _accountService.GetContainerForModelsAsync(clientId);

            if (container == null)
            {
                Console.WriteLine("Что то пошло не так. Метод LoginGoOnProfile");
                _logger.LogInformation("Что то пошло не так. Метод LoginGoOnProfile");

                await HttpContext.SignOutAsync("Cookies");
                return RedirectToAction("Authentication", "Account");
            }
            //ContainerForModels container = new ContainerForModels {Client = client, UserPreferences = userPreferences };

            if (container.Client.Role == "Admin")
                return View("~/Views/Profiles/AdminProfile.cshtml", container);

            else if (container.Client.Role == "Moderator")
                return View("~/Views/Profiles/ModeratorProfile.cshtml", container);

            else if (container.Client.Role == "User")
                return View("~/Views/Profiles/UserProfile.cshtml", container);

            else
            {
                Console.WriteLine("Не правильная роль. Метод LoginGoOnProfile");
                _logger.LogInformation("Не правильная роль. Метод LoginGoOnProfile");
                return RedirectToAction("Authentication", "Account");
            }
        }

       

        [HttpPost]
        public async Task<IActionResult> LogOut()
        {
            Console.WriteLine("Метод LogOut вызван!");
            _logger.LogInformation("Метод LogOut вызван!");

            // Получаем логин текущего пользователя из Claims 
            var userLoginClaim = User.FindFirst(ClaimTypes.Name);

            if (userLoginClaim != null)
            {
                await HttpContext.SignOutAsync("Cookies");
            }

            _cultureService.SetLanguageService("en"); // сбрасываем язык на английский при логауте


            return RedirectToAction("OnMyIndex", "Home");
            // Логаут — это действие, которое изменяет состояние пользователя на сервере (вы удаляете его аутентификационные данные) поэтому RedirectToAction и поэтому [HttpPost]
            // При изменении данных на сервере стоит делать редирект, чтобы избежать повторной отправки формы при обновлении страницы.
            // Использование RedirectToAction() после POST-запроса — это реализация стандартного паттерна Post-Redirect-Get (PRG).
            // Браузер отправляет новый GET-запрос на указанный в редиректе адрес. Если обновить страницу, то просто она перезагрузится, так как get. 

            //return View("~/Views/Exercises/MyIndex.cshtml");
            // ЭТО РАНЬШЕ БЫЛО HttpContext.Session.Clear();
            //Response.Cookies.Delete(".AspNetCore.Session"); //.AspNetCore.Session стандартное название сессионной куки.
        }



        // Удаление клиента
        [HttpPost]
        public async Task<IActionResult> DeleteAccount()
        {
            _logger.LogInformation("Метод DeleteAccount вызван!");

            string loginToDelete = User.FindFirst(ClaimTypes.Name)?.Value;

            if (string.IsNullOrEmpty(loginToDelete))
            {
                await HttpContext.SignOutAsync("Cookies");
                return RedirectToAction("Authentication", "Account");
            }

            try
            {
                // Вызываем сервис, который не возвращает ничего
                await _accountService.DeleteAccountService(loginToDelete);

                // Если метод завершился без ошибок, разлогиниваем пользователя
                await HttpContext.SignOutAsync("Cookies");
                return RedirectToAction("OnMyIndex", "Home");
            }
            catch (ArgumentException ex)
            {
                _logger.LogError(ex, "Login to delete account was null or empty.");
                // Обрабатываем конкретный тип исключения
                TempData["ErrorMessage"] = "Ошибка в данных для удаления.";
                return RedirectToAction("Error", "Home");
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "User to delete was not found.");
                // Обрабатываем другой тип исключения
                TempData["ErrorMessage"] = "Не удалось найти пользователя для удаления.";
                return RedirectToAction("Error", "Home");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred during account deletion.");
                // Обрабатываем все остальные исключения
                TempData["ErrorMessage"] = "Произошла непредвиденная ошибка. Попробуйте снова.";
                return RedirectToAction("Error", "Home");
            }
        }


        public async Task<IActionResult> ForgotPassword()
        {
            Console.WriteLine("Метод ForgotPassword вызван!");
            _logger.LogInformation("Метод ForgotPassword вызван!");

            return View("~/Views/GetCode.cshtml");
        }

        [HttpPost]
        public async Task<IActionResult> GetCode(string userEmail, Guid? ClientId = null)
        {
            Console.WriteLine("Метод GetCode вызван!");
            _logger.LogInformation("Метод GetCode вызван!");

            // Если guidId передан — получаем email по нему
            if (ClientId.HasValue)
            {
                Client client = new Client();
                client = await _accountService.GetClientByIdAsync(ClientId.Value);
                userEmail = client.Email;
                Console.WriteLine($"Email получен по guidId. Метод GetCode");
                _logger.LogInformation($"Email получен по guidId. Метод GetCode");
            }
            if (!ClientId.HasValue && string.IsNullOrEmpty(userEmail))
            {
                TempData["ErrorMessage"] = "E-mail не может быть пустым";
                return View("~/Views/GetCode.cshtml");
            }

            bool exists = await _accountService.ExistMailOrNotAsync(userEmail);
            if (!exists)
            {
                TempData["ErrorMessage"] = "Такой e-mail не найден";
                return View("~/Views/GetCode.cshtml");
            }


            string code = await _sendCodeOnMale.GenerateAndCacheCode(userEmail); // Генерируем и кэшируем код по ключу login. Юзаем наш сервис
            bool iHaveTheCode = await _sendCodeOnMale.SendCodeByEmail(userEmail, code); // Отправляем код на почту login

            if (iHaveTheCode == true)
            {
                Console.WriteLine("Код сгенерирован и отправлен на почту. Метод GetCode");
                _logger.LogInformation("Код сгенерирован и отправлен на почту. Метод GetCode");

                return RedirectToAction("OnViewSendAndCheckCode", new { userEmail = userEmail });
            }
            else 
            {
                Console.WriteLine("Произошла ошибка. Метод GetCode");
                _logger.LogError("Произошла ошибка. Метод GetCode");

                var referer = Request.Headers["Referer"].ToString();
                return Redirect(referer);
            }
        }
        public async Task<IActionResult> OnViewSendAndCheckCode(string userEmail)
        {
            Console.WriteLine("Метод OnViewSendAndCheckCode вызван!");
            _logger.LogInformation("Метод OnViewSendAndCheckCode вызван!");

            if (userEmail != null)
            {
                return View("~/Views/SendAndCheckCode.cshtml", userEmail);
            }
            else
            {
                Console.WriteLine("Произошла ошибка. Метод OnViewSendAndCheckCode");
                _logger.LogError("Произошла ошибка. Метод OnViewSendAndCheckCode");
                var referer = Request.Headers["Referer"].ToString();
                return Redirect(referer);
            }
        }

        [HttpPost]
        public async Task<IActionResult> SendAndCheckCode(string userEmail, string userInputCode)
        {
            Console.WriteLine("Метод SendAndCheckCode вызван!");
            _logger.LogInformation("Метод SendAndCheckCode вызван!");

            //string userInputCode = HttpContext.Request.Form["Code"];
            //это делает код менее тестируемым (надо мокать HttpContext). Лучше передавать userInputCode как параметр метода. А не ковыряться в HttpContext внутри метода.
            // т.к. ASP.NET сам может достать значения из Form, Query, Route, Body и Header. И конвертирует их в нужные типы (string, int и т.д.)
            // главное совпадали значения атрибутов name и имена параметров метода контроллера.

            bool codeValid = await _sendCodeOnMale.IsCodeValid(userEmail, userInputCode);


            if (codeValid == true)
            {
                Console.WriteLine("Код валидный. Метод SendAndCheckCode");
                _logger.LogInformation("Код валидный. Метод SendAndCheckCode");

                return RedirectToAction("OnViewResetOldAndCreateNewPassword", new { userEmail = userEmail });
            }
            else
            {
                Console.WriteLine("Код НЕ валидный. Метод SendAndCheckCode");
                _logger.LogError("Код НЕ валидный. Метод SendAndCheckCode");

                TempData["ErrorMessage"] = "Код НЕ валидный";

                var referer = Request.Headers["Referer"].ToString();
                return Redirect(referer);
            }
        }
        public async Task<IActionResult> OnViewResetOldAndCreateNewPassword(string userEmail)
        {
            Console.WriteLine("Метод OnViewResetOldAndCreateNewPassword вызван!");
            _logger.LogInformation("Метод OnViewResetOldAndCreateNewPassword вызван!");

            if (userEmail != null)
            {
                return View("~/Views/ResetOldAndCreateNewPassword.cshtml", userEmail);
            }
            else
            {
                Console.WriteLine("Произошла ошибка. Метод OnViewResetOldAndCreateNewPassword");
                _logger.LogError("Произошла ошибка. Метод OnViewResetOldAndCreateNewPassword");
                var referer = Request.Headers["Referer"].ToString();
                return Redirect(referer);
            }
        }

        // Сброс пароля
        [HttpPost]
        public async Task<IActionResult> ResetOldAndCreateNewPassword(string userEmail, string newPassword, string newPasswordRepeat)
        {
            if (newPassword != newPasswordRepeat)
            {
                Console.WriteLine("Пароли не совпадают. Метод ResetOldAndCreateNewPassword");
                _logger.LogError("Пароли не совпадают. Метод ResetOldAndCreateNewPassword");
                var referer = Request.Headers["Referer"].ToString();
                return Redirect(referer);
            }

            bool passwordIsStrong = await _accountService.IsPasswordStrongOrNot(newPassword);

            if (passwordIsStrong == false)
            {
                Console.WriteLine("Слабый пароль. Метод ResetOldAndCreateNewPassword");
                _logger.LogError("Слабый пароль. Метод ResetOldAndCreateNewPassword");
                var referer = Request.Headers["Referer"].ToString();
                return Redirect(referer);
            }

            bool passwordIsReset = await _accountService.ResetPasswordService(userEmail, newPassword);

            if (passwordIsReset == false)
            {
                Console.WriteLine("Не удалось сменить пароль. Метод ResetOldAndCreateNewPassword");
                _logger.LogError("Не удалось сменить пароль. Метод ResetOldAndCreateNewPassword");
                var referer = Request.Headers["Referer"].ToString();
                return Redirect(referer);
            }

            // Получаем пользователя 
            AuthenticationResult authResult = await _accountService.AuthenticationService(userEmail, newPassword);
            if (authResult == null)
            {
                Console.WriteLine("Не удалось получить данные пользователя для входа. Метод ResetOldAndCreateNewPassword");
                _logger.LogError("Не удалось получить данные пользователя для входа. Метод ResetOldAndCreateNewPassword");
                return RedirectToAction("Authentication", "Account");
            }

            // Авторизуем
            await SignInUser(authResult);

            // Редирект на профиль (GET)
            return RedirectToAction("LoginGoOnProfile", "Account");
        }

        // OkObjectResult и BadRequestObjectResult — это встроенные классы из ASP.NET Core, которые наследуются от ActionResult и используются для возврата HTTP-ответов с разными статус - кодами и данными.
        // В ASP.NET BadRequest, Content, Ok, OkObjectResult и BadRequestObjectResult эти способы возвращают HTTP-ответ с разными статус-кодами, форматами данных и семантикой.
        // BadRequest статус: 400 Тип ответа: JSON (по умолчанию) Когда ошибка валидации или некорректный запрос.
        // Content статус: 200 OK (по умолчанию, но можно изменить)Тип ответа: Простой текст (text/plain) Возвращает сырой текст(без JSON - обёртки), юзают когда
        // нужно вернуть не JSON а там (HTML, XML, plain text). Для простых сообщений, где не нужна структура ошибки.
        // Ok статус: 200 OK, тип JSON, юзают когда успешный ответ API, даже если это просто строка
        // OkObjectResult(false) статус: 200 OK тип JSON, юзают когда и Ok(false), но в явном виде. Когда нужно явно создать OkObjectResult например кастомный
        // BadRequestObjectResult(false) статус: 400, тип JSON, юзают когда ошибка, но с возвратом конкретного объекта. Когда нужно не строку, а объект(false, null)
        // Эти классы относятся к API-контроллерам, они для возврата  HTTP-ответов (JSON/XML) вместо HTML-страниц(MVC). Их юзают, когда Клиент — отдельное SPA-приложение. Можно гибрид.
        // View()             HTTP-статус 200   Тип контента HTML      это классический MVC (рендеринг страниц)
        // Ok(object)         HTTP-статус 200	Тип контента JSON      это когда успешный API-ответ 
        // BadRequest(object) HTTP-статус 400   Тип контента JSON      это когда ошибка валидации/запроса
        // NotFound()	      HTTP-статус 404	Тип контента JSON/HTML это когда ресурс не найден
        // Redirect()	      HTTP-статус 302	-----------------	   это когда перенаправление
    }
}

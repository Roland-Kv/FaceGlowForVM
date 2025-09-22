using BCrypt.Net; 
using FaceApp2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using Npgsql;
using System;
using System.Data;
using System.Net.Http;
using System.Security.Claims;

namespace FaceApp2.services
{
    public class AccountService
    {
        private readonly string _connectionString;
        private readonly SendCodeOnMale _sendCodeOnMale;
        private readonly GenerateJWTtokenService _generateJWTtokenService; // а это мне надо?
        private readonly ILogger<AccountService> _logger;
        private readonly UserPreferencesService _userPreferencesService;
        public AccountService(string connectionString, SendCodeOnMale sendCodeOnMale, GenerateJWTtokenService generateJWTtokenService, ILogger<AccountService> logger, UserPreferencesService userPreferencesService)
        {
            _connectionString = connectionString;      //конекшн стринг то вытащи из переменной окружения
            _sendCodeOnMale = sendCodeOnMale;
            _generateJWTtokenService = generateJWTtokenService;
            _logger = logger;
            _userPreferencesService = userPreferencesService;
        }

        public async Task<ContainerForModels> ProfileCreateServices(Client client, UserPreferences userPreferences, string role = "User")   
        {
            // Возвращать ContainerForModels — это отличное решение, и это не стоит менять. Это делает код в контроллере очень чистым.

            // ТАК ЧТО НАМ НАДО ТУТ РЕАЛИЗОВАТЬ НА СТОРОНЕ КЛИЕНТА, И НЕ ТОЛЬКО, КАКИЕ ТЕМЫ: 
            // 1. при регистрации, чтоб все поля были заполнены, и только так профиль создавался СДЕЛАНО
            // 2. если такой логин или пароль уже юзается то должно (всплыть вью/или надпись крассным что это уже есть), или обновить страницу СДЕЛАНО(второе) но надпись добавь
            // 3. если при авторизации неверный логин, или пароль, чтоб красным всплыло  попробуй снова
            // 4. проверка всех данных на корректность, регистр пароля, несколько символов чтоб было и тд. 
            // 5. систематизировать код, сделать его читаемее и понятнее.
            // 6. чтоб данные создавались строго упорядоченно, не нарушая нумерацию(id), возмжно рил добавить обращение к json файлу

            // В ASP.NET(MVC / Razor Pages) сервер сам генерирует готовый HTML и отправляет его браузеру. (серверный рендеринг)
            // В обычных сайтах(визитках) тобишь в SPA(React/ Angular / Vue + API) сервер отдаёт только данные(JSON/ XML), а HTML собирается уже в браузере с помощью JavaScript.
            // На самом деле, безопасность не зависит напрямую от того, передаётся ли HTML или JSON, но на аспНет сложнее реализовать real-time (чат, уведомления) — нужен SignalR.
            // Лайки, комментарии, плейлисты должны обновляться без перезагрузки страницы (иначе UX будет "дерганным").
            // То есть в ASP.NET MVC для этого придётся писать много AJAX или подключать Blazor/SignalR, что усложнит код.
            // Да, можно! Связка ASP.NET(бэкенд) + React(фронтенд) — это популярный и мощный стек.Они отлично работают вместе, но есть нюансы интеграции.


            // При регистрации JWT не нужен, так как пользователь еще не аутентифицирован. Однако:  Если после регистрации сразу выполняется вход, сервер может вернуть JWT.

            Console.WriteLine("Метод ProfileCreateServices вызван!"); 
            _logger.LogInformation("Метод ProfileCreateServices вызван!");

            // Подключение к Postgres (замени строку подключения на свою)
            //string connectionString = "Host=localhost; Port=5433; Username=postgres;Password=shpak333;Database=postgres";      //Port=5433 
            // Для работы с БД можно использовать EF Core и нативный драйвер(Npgsql, SqlClient и т.д.).
            // EF Core требует специального провайдера для каждой СУБД, и для PostgreSQL как раз используется Npgsql

            if (client.Password != client.PasswordRepeat)  //  если 
            {
                Console.WriteLine("Введенный пароль не равен повторно введенному паролю. Метод ProfileCreateServices");
                _logger.LogWarning("Введенный пароль не равен повторно введенному паролю. Метод ProfileCreateServices");
                return new ContainerForModels { ErrorMessage = "Введенный пароль не равен повторно введенному паролю" }; 
            }

            string HashedPassword = BCrypt.Net.BCrypt.HashPassword(client.Password, workFactor: 12);  //  метод HashPassword является статическим. Полный путь указал
            client.Password = HashedPassword;

            string dataOfClientsTable = "dataofclients";
            string userPreferencesTable = "userpreferences";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();  // вместо connection.Open(); чтоб был асинхронным 

                    // Проверяем, есть ли пользователь с таким логином
                    // Это делается вне транзакции, так как это просто чтение данных
                    string checkLoginQuery = $"SELECT login FROM {dataOfClientsTable} WHERE login = @login";
                    using (var command = new NpgsqlCommand(checkLoginQuery, connection))
                    {
                        command.Parameters.AddWithValue("@login", client.Email);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                Console.WriteLine("Такой пользователь уже зарегистрирован");
                                _logger.LogWarning("Пользователь с таким логином уже существует. Метод ProfileCreateServices");
                                return new ContainerForModels { ErrorMessage = "Пользователь с таким логином уже существует." }; 
                            }
                        }
                    }

                    // Начинаем транзакцию
                    using (var transaction = await connection.BeginTransactionAsync())
                    {
                        try
                        {
                            // Вставляем данные в таблицу об основных данных клиента
                            string insertClientQuery = $@"INSERT INTO {dataOfClientsTable} (Id, FirstName, LastName, Login, Password, Age, Role) VALUES (@Id, @firstName, @lastName, @login, @password, @age, @role)";

                            client.Role = role; // присваиваем клиенту роль при регистрации. И в БД кладем
                            using (var insertClientCommand = new NpgsqlCommand(insertClientQuery, connection))
                            {
                                insertClientCommand.Parameters.AddWithValue("@Id", client.Id);
                                insertClientCommand.Parameters.AddWithValue("@firstName", client.FirstName);
                                insertClientCommand.Parameters.AddWithValue("@lastName", client.LastName);
                                insertClientCommand.Parameters.AddWithValue("@login", client.Email);
                                insertClientCommand.Parameters.AddWithValue("@password", client.Password);
                                insertClientCommand.Parameters.AddWithValue("@age", client.Age);
                                insertClientCommand.Parameters.AddWithValue("@role", client.Role);
                                // insertCommand.Parameters.AddWithValue(new NpgsqlParameter("@age", client.Age)); так он тип указать потребует, верхние же методы автоматические
                                await insertClientCommand.ExecuteNonQueryAsync(); 
                            }
                            
                            // Вставляем данные в таблицу UserPreferences
                            string insertPrefQuery = $@" INSERT INTO {userPreferencesTable} (client_id, last_completed_day, last_watched_video_id, theme, language, notifications_enabled, last_login_date, account_status) VALUES (@client_id, @last_completed_day, @last_watched_video_id, @theme, @language,@notifications_enabled, @last_login_date, @account_status)";

                            userPreferences.ClientId = client.Id; // связываем предпочтения с клиентом
                            using (var insertPrefCommand = new NpgsqlCommand(insertPrefQuery, connection, transaction))
                            {
                                insertPrefCommand.Parameters.AddWithValue("@client_id", userPreferences.ClientId);
                                insertPrefCommand.Parameters.AddWithValue("@last_completed_day", userPreferences.LastCompletedDay);
                                insertPrefCommand.Parameters.AddWithValue("@last_watched_video_id", (object)userPreferences.LastWatchedVideoId ?? DBNull.Value);
                                insertPrefCommand.Parameters.AddWithValue("@theme", userPreferences.Theme);
                                insertPrefCommand.Parameters.AddWithValue("@language", userPreferences.Language);
                                insertPrefCommand.Parameters.AddWithValue("@notifications_enabled", userPreferences.NotificationsEnabled);
                                insertPrefCommand.Parameters.AddWithValue("@last_login_date", userPreferences.LastLoginDate);
                                insertPrefCommand.Parameters.AddWithValue("@account_status", userPreferences.AccountStatus);
                                await insertPrefCommand.ExecuteNonQueryAsync(); // Вот это критически важно!  // вместо insertPrefCommand.ExecuteNonQuery
                                // ExecuteNonQueryAsync() говорит БДшке: "Выполни этот запрос и скажи мне, сколько строк было затронуто".
                                // Используется для INSERT, UPDATE, DELETE запросов, которые не возвращают данные, а только изменяют состояние БД.
                                // Здесь не нужно проверять это число затронутых строк, потому что сама транзакция гарантирует, что либо все команды сработают, либо ничего.
                                // Но в других случаях (например, при обновлении данных) проверка этого значение может быть полезна
                            }

                            // Если все операции успешны, фиксируем транзакцию
                            await transaction.CommitAsync();

                            Console.WriteLine("Пользователь успешно зарегистрирован. Метод ProfileCreateServices");
                            _logger.LogInformation("Пользователь успешно зарегистрирован. Метод ProfileCreateServices");

                            ContainerForModels container = new ContainerForModels();
                            container.Client = client;
                            container.UserPreferences = userPreferences;
                            

                            return container;
                        }
                        catch (Exception ex) 
                        {
                            await transaction.RollbackAsync();  // Если что-то пошло не так, откатываем все изменения
                            Console.WriteLine($"Произошла ошибка при записи данных в БД:  {ex.Message}");
                            _logger.LogError($"Произошла ошибка при записи данных в БД:  {ex.Message}");
                            return new ContainerForModels { ErrorMessage = "Произошла ошибка при регистрации" };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
                Console.WriteLine($"Стек вызова: {ex.StackTrace}");
                _logger.LogError($"Произошла ошибка при записи данных в БД:  {ex.Message}");
                return new ContainerForModels { ErrorMessage = "Произошла ошибка при регистрации"};
                // Возвращать null из сервисного метода — это не самый лучший способ сигнализировать об ошибке
                // Это делает ошибку более явной и код более чище. это простой, но очень эффективный паттерн проектирования
            }

        }

        public async Task<AuthenticationResult> AuthenticationService(string login, string password) // Использование БД Добавь NuGet-пакет Npgsql (официальный .NET-драйвер для Postgres).
        {

            Console.WriteLine("Метод AuthenticationService вызван!"); 
            _logger.LogInformation("Метод AuthenticationService вызван!");
            // Подключение к Postgres (замени строку подключения на свою)
            //string connectionString = "Host=localhost; Port=5433; Username=postgres;Password=shpak333;Database=postgres";      //Port=5433 


            // Это чистый ADO.NET, а не Entity Framework. Уровень абстракции Низкий(ручной SQL), а у Entity Framework высокий (LINQ)
            // у чистого ADO.NET(Npgsql) производительность максимальная(быстрая), т.к. нет накладных расходов ORM. Выполняет ровно тот SQL, который написали. Контроль полный
            // у EF Core медленнее, но оптимальная, но с оверхедом из-за абстракций. Откуда оверхед? LINQ → SQL трансляция. Контроль не полный(ограничен ORM), но защищен от инъекций
            string dataOfClientsTable = "dataofclients";
            using (var connection = new NpgsqlConnection(_connectionString)) 
            {
                await connection.OpenAsync();

                // Проверяем, есть ли пользователь с таким логином и паролем
                string query = $"SELECT id, login, password, role FROM {dataOfClientsTable} WHERE login = @login ";

                //string query2 = "SELECT id FROM DataOfClients WHERE login = @login AND password = @password";
                

                using (var command = new NpgsqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@login", login);
                    //command.Parameters.AddWithValue("@password", password);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync()) // Если есть совпадение по логину
                        {
                            bool isСorrectPasswordHash = BCrypt.Net.BCrypt.Verify(password, reader.GetString(2)); // Сверяем хэши

                            if(isСorrectPasswordHash == true)    // хэши паролей соответствуют @@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@
                            {
                                var authenticationResult = new AuthenticationResult //Сервис должен возвращать полные данные пользователя
                                {
                                    //Id = reader.GetInt32("id"), // для jwt это надо и для сесии тоже.
                                    //Это ручной маппинг полей, т.к. явно указываем, как преобразовать данные из БД в объект. Лучше использовать имена: reader.GetInt32("id") чем по индексам
                                    // а автомапинг - когда ORM сам заполняет свойства объекта: var user = await _db.Users.FirstAsync(u => u.Id == 1); 
                                    ClientId = reader.GetGuid(0), 
                                    Login = reader.GetString(1),
                                    Role = reader.GetString(3)
                                };

                                // Где взять userId? После аутентификации(логина) вы получаете пользователя из БД:
                                // roles – роли пользователя (например, ["Admin", "User"]) Роль – это метка, которая даёт доступ к определённым действиям.
                                // Admin – может удалять пользователей.
                                // User – может только читать данные.
                                //  Manager – может редактировать, но не удалять.
                                // у меня в бд у столбца id тип данных IDENTITY, так как SERIAL устарел. Плюс Можно отключить автоинкремент, тогда как SERIAL жёстко привязан,
                                // а еще скрыто создает SEQUENCE(последовательность) а IDENTITY явное объявление
                                // Если последовательность(IDENTITY или SERIAL) не синхронизирована с таблицей, новые записи могут получать дублирующиеся ID но вроде такое только с SERIAL
                                // НО ЗДЕСЬ ТЫ НЕ ИЗБЕГАЕШЬ БОКСИНГА И АНБОКСИНГА, ТАК КАК ToString 

                                Console.WriteLine("Данные пользователя успешно получены. Метод AuthenticationService");
                                _logger.LogInformation("Данные пользователя успешно получены. Метод AuthenticationService");

                                return authenticationResult;           
                            }
                            else 
                            {
                                Console.WriteLine("Xэш-коды паролей не совпали. Метод AuthenticationService");
                                _logger.LogError("Xэш-коды паролей не совпали. Метод AuthenticationService");
                                return new AuthenticationResult { ErrorMessage = "Не правильный логин или пароль"};
                            }
                        }
                        else 
                        {
                            Console.WriteLine("Нет совпадения в базе данных по логину, или не правильный запрос в БД. Метод AuthenticationService");
                            _logger.LogError("Нет совпадения в базе данных по логину, или не правильный запрос в БД. Метод AuthenticationService");
                            return new AuthenticationResult { ErrorMessage = "Не правильный логин или пароль" };
                        }
                    }
                }
            }

            // (JS — единственный язык браузеров 20+ лет).
            // Миграции БД сделай, это – Для удобства можно добавить Entity Framework Core или Dapper.
            // Пароли хранить только в хешированном виде Используйте BCrypt.Net(самый простой и надёжный вариант для.NET).   Никогда не храните пароли в открытом виде!
            // Защита от SQL-инъекций  Всегда используйте параметризованные запросы(Dapper, EF Core или NpgsqlCommand с параметрами).
            // Базовая валидация ввода  Проверяйте длину логина / пароля, запрещайте опасные символы(например, ', ", ;).
            //  HTTPS(обязательно даже для MVP) Без HTTPS злоумышленник может перехватить логин и пароль.
            // Если нужно, могу помочь с простым примером на Dapper + PostgreSQL или подсказать, как добавить сессии
        }
        public async Task<Client> GetClientByIdAsync(Guid guidId) 
        {
            Console.WriteLine("Метод GetClientByIdAsync вызван!");
            _logger.LogInformation("Метод GetClientByIdAsync вызван!");

            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                string query = "SELECT id, firstname, lastname, login, password, age, role FROM DataOfClients WHERE id = @guidId ";

                using (var command = new NpgsqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@guidId", guidId);
 
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync()) // Если есть совпадение
                        {
                            var client = new Client //Сервис должен возвращать полные данные пользователя
                            {
                                Id = reader.GetGuid(0),
                                FirstName = reader.GetString(1),
                                LastName = reader.GetString(2),
                                Email = reader.GetString(3),
                                Password = reader.GetString(4),
                                Age = reader.GetInt32(5),
                                Role = reader.GetString(6)
                            };
                            Console.WriteLine($"Объект {client} успешно получен Метод GetClientByIdAsync");
                            _logger.LogInformation($"Объект {client} успешно получен Метод GetClientByIdAsync");
                            return client;
                        }
                        else
                        {
                            Console.WriteLine("Нет совпадения в базе данных по Id, или не правильный запрос в БД. Метод GetClientByIdAsync");
                            _logger.LogError("Нет совпадения в базе данных по Id, или не правильный запрос в БД. Метод GetClientByIdAsync");
                            return null; 
                        }
                    }
                }
            }
        }
        public async Task<UserPreferences> GetUserPreferencesByClientIdAsync(Guid guidId)
        {
            Console.WriteLine("Метод GetUserPreferencesByClientIdAsync вызван!");
            _logger.LogInformation("Метод GetUserPreferencesByClientIdAsync вызван!");

            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                string query = "SELECT client_id, last_completed_day, last_watched_video_id, theme, language, notifications_enabled, last_login_date, account_status FROM userpreferences WHERE client_id = @guidId ";

                using (var command = new NpgsqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@guidId", guidId);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync()) // Если есть совпадение
                        {
                            var userPreferences = new UserPreferences //Сервис должен возвращать полные данные пользователя
                            {
                                
                                ClientId = reader.GetGuid(0),
                                LastCompletedDay = reader.GetInt32(1),
                                LastWatchedVideoId = reader.IsDBNull(2) ? (int?)null : reader.GetInt32(2),
                                // ИЛИ более современный способ с методом GetFieldValue<T>():
                                // LastWatchedVideoId = reader.GetFieldValue<int?>(2),
                                // Просто если в БД NULL, то GetInt32 вызовет ошибку. А так мы проверяем и присваиваем null в свойство, если в БД NULL
                                Theme = reader.GetString(3),
                                Language = reader.GetString(4),
                                NotificationsEnabled = reader.GetBoolean(5),
                                LastLoginDate = reader.GetDateTime(6),
                                AccountStatus = reader.GetString(7)
                            };
                            Console.WriteLine($"Объект {userPreferences} успешно получен Метод GetUserPreferencesByClientIdAsync");
                            _logger.LogInformation($"Объект {userPreferences} успешно получен Метод GetUserPreferencesByClientIdAsync");
                            return userPreferences;
                        }
                        else
                        {
                            Console.WriteLine("Нет совпадения в базе данных по Id, или не правильный запрос в БД. Метод GetUserPreferencesByClientIdAsync");
                            _logger.LogError("Нет совпадения в базе данных по Id, или не правильный запрос в БД. Метод GetUserPreferencesByClientIdAsync");
                            return null; 
                        }
                    }
                }
            }
        }

        public async Task<ContainerForModels> GetFullDataAsync(ClaimsPrincipal user) // ПОКА НЕ ИСПОЛЬЗУЕТСЯ ДЛЯ ПОЛУЧЕНИЯ ПОЛНЫХ ДАННЫХ ПОЛЬЗОВАТЕЛЯ 
        {
            Console.WriteLine("Метод GetFullDataAsync вызван!");
            _logger.LogInformation("Метод GetFullDataAsync вызван!");

            var clientIdClaim = user.FindFirst("ClientId");
            Guid clientId = Guid.Empty;

            // если нал или не получилось присвоить 
            if (clientIdClaim == null || !Guid.TryParse(clientIdClaim.Value, out clientId))
            {
                Console.WriteLine("Id не найден или неверный. Метод GetFullDataAsync");
                _logger.LogInformation("Id не найден или неверный. Метод GetFullDataAsync");
                return new ContainerForModels { ErrorMessage = "Id не найден или неверный" };
            }

            Client client = await GetClientByIdAsync(clientId);
            UserPreferences userPreferences = await GetUserPreferencesByClientIdAsync(clientId);

            if (client == null || userPreferences == null)
            {
                Console.WriteLine("Что то пошло не так. Метод GetFullDataAsync");
                _logger.LogInformation("Что то пошло не так. Метод GetFullDataAsync");
            }
            ContainerForModels container = new ContainerForModels { Client = client, UserPreferences = userPreferences };

            return container;
        }


        public async Task<bool> IsPasswordStrongOrNot(string password) // Проверка пароля на валидацию
        {
            //Такую логику проверки пароля часто реализуют на клиентской части.
            //чтобы сразу давать пользователю обратную связь о надежности пароля. Как это обычно делают?
            // 1.Валидация в реальном времени(при вводе пароля).
            // 2.Визуальная индикация(цвет, шкала сложности, подсказки).
            // 3.Блокировка отправки формы, если пароль слабый.
            // На бэкенде обязательно нужно дублировать проверку пароля на надежность, даже если она уже есть на фронтенде
            // Клиентскую валидацию можно отключить (например, отправив запрос напрямую через curl/Postman). 

            if (string.IsNullOrEmpty(password) || password.Length < 6 || password.Length > 12)
                return false;

            bool hasDigit = password.Any(char.IsDigit);
            if (!hasDigit)
                return false;

            bool hasSpecialChar = password.Any(c => !char.IsLetterOrDigit(c));
            bool hasUpper = password.Any(char.IsUpper);

            if (hasSpecialChar || hasUpper)  // это просто проверяем ли Высокой ли сложности пароль
                return true;

            return true;   // а так, если он средний по сложности то возвращаем тоже true
        }

        public async Task  DeleteAccountService(string clientLogin)
        {
            if (string.IsNullOrEmpty(clientLogin))
            {
                _logger.LogError("Error: Login is not specified!");
                throw new ArgumentException("Login cannot be null or empty.");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    string query = "DELETE FROM dataofclients WHERE login = @login";
                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@login", clientLogin);
                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        if (rowsAffected == 0)
                        {
                            _logger.LogWarning($"User {clientLogin} not found");
                            throw new InvalidOperationException("User not found.");
                        }
                    }
                }
                _logger.LogInformation($"User deleted: {clientLogin}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"An error occurred while deleting user: {clientLogin}.");
                throw; // Перебрасываем исключение наверх, чтобы контроллер мог его обработать в блоке трай кэтч
            }
        }


        /////// дальше идет вся логика для сброса пароля/////////////////////////////////////////////////////////////////////////////////////////////////////

        //[HttpPost]
        public async Task<bool> CallGenerateAndSendCodeOnMaleService(string login)
        {
            // Добавьте CancellationToken для отмены операций (например, если пользователь закрыл страницу):

            if (!string.IsNullOrEmpty(login))
            {
                string code = await _sendCodeOnMale.GenerateAndCacheCode(login); // Генерируем и кэшируем код по ключу login. Юзаем наш сервис
                bool isSent = await _sendCodeOnMale.SendCodeByEmail(login, code); // Отправляем код на почту login

                if (!isSent)
                {
                    //_logger.LogError("Не удалось отправить код на {Login}", login);
                    // return BadRequest("Не удалось отправить код");     // HTTP 400 ЛОООГ 
                    Console.WriteLine("Не удалось отправить код");   //ЛОООООГ     @@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@ @@@
                    return false;
                }

                //return ("Код отправлен на почту"); // HTTP 200
                return true;
            }

            return false;
        }

        //[HttpPost]
        public async Task<bool> CallServiceSendCodeOnMaleService2(string login, string? userInputCode = null)
        {
            // Добавьте CancellationToken для отмены операций (например, если пользователь закрыл страницу):

            if (string.IsNullOrEmpty(userInputCode)) // Этап 1: Если код не передан в метод, значит пользователь его в форму не вводил, значит генерим и сендим ему код 
            {
                string code = await _sendCodeOnMale.GenerateAndCacheCode(login); // Генерируем и кэшируем код по ключу login. Юзаем наш сервис
                bool isSent = await _sendCodeOnMale.SendCodeByEmail(login, code); // Отправляем код на почту login

                if (!isSent)
                {
                    //_logger.LogError("Не удалось отправить код на {Login}", login);
                    // return BadRequest("Не удалось отправить код");     // HTTP 400 ЛОООГ 
                    Console.WriteLine("Не удалось отправить код");   //ЛОООООГ     @@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@ @@@
                    return false;
                }

                //return ("Код отправлен на почту"); // HTTP 200
                return true;
            }

            bool isCodeValid = await _sendCodeOnMale.IsCodeValid(login, userInputCode); // Этап 2: Если код передан - проверяем его
            if (isCodeValid == false)
            {
                //_logger.LogWarning("Неверный код для {Login}", login);
                //return BadRequest("Неверный код или срок его действия истёк"); // HTTP 400 не то Клиент всегда получит HTTP 200, даже при ошибках. Сообщения об ошибках не дойдут до фронтенда.
                Console.WriteLine("Неверный код или срок его действия истёк");   //ЛОООООГ @@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@ @@@
                return false;
            }
            //return Ok("Код верный, пароль можно сбрасывать"); // HTTP 200
            return true;
        }

        //[HttpPost]
        public async Task<bool> ResetPasswordService(string login, string? newPassword = null, string? codeFromUser = null)
        {
            //string connectionString = "Host=localhost; Port=5433; Username=postgres;Password=shpak333;Database=postgres";
            // Вариант (лучший): Внедрять строку подключения через IOptions (рекомендуемый способ в ASP.NET Core)
            // Если есть env перменная, и с ней что то не так, то  ASP.NET автоматически возьмет значение из jsonки. env-переменные)? Это системные переменные(не файлы!), 
            // которые можно задать вручную в терминале или автоматически (через Docker, облако, CI/CD). Хранится env в операционной системе/Docker(не попадает в Git), а не в файле в проекте как json. 
            // Её варик динамическое измененить(без перезапуска приложения). Но и отдельно джейсонку нах создавать чист для одной коннекшн строки, у тебя ж не очень сложные настройки БД (например, 10+ строк подключения к разным сервисам).
            // В Git-репозиторий нельзя коммитить appsettings.json с паролями! Т.е. Добавьте appsettings.json в .gitignore. и создайте шаблон appsettings.Example.json(без паролей) и закоммитьте его.


            //в ASP.NET Core является одним из стандартных типов результатов действий (action results) контроллера. Он используется для возврата HTTP-ответа с кодом состояния 200 OK

            if (string.IsNullOrEmpty(newPassword) && string.IsNullOrEmpty(codeFromUser)) // тут чисто стучимся к генерации кода и отправки её на почту
            {
                var result = await CallServiceSendCodeOnMaleService2(login);
                if (result == true)
                {
                    return true;
                }
                else if (result == false)
                {
                    return false; // "Что то не так с генерацией кода сброса, добавлением его в кэш или отправкой его на почту"); ЛОООООООООООООООГ@@@@@@@@@@@@@@@@@@@@@@@@@
                }
            }


            var result2 = await CallServiceSendCodeOnMaleService2(login, codeFromUser);  // тут проверяем код на валидность 
            if (result2 == false)
            {
                return false; // Неверный код или срок его действия истёк ЛОООООООООООООООГ@@@@@@@@@@@@@@@@@@@@@@@@@
            }

            bool normOrNot = await IsPasswordStrongOrNot(newPassword); // Проверяется, что newPassword не пустой или соответствует политике безопасности (длина, сложность).ВЫШЕ ГЛЯНЬ
            if (normOrNot == false)
            {
                return false;
            }


            string reset = "UPDATE DataOfClients SET password = @password WHERE Login = @login";
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                connection.Open();

                using (var command = new NpgsqlCommand(reset, connection))
                {
                    command.Parameters.AddWithValue("@login", login);        // Эти строки подставляют значения в SQL-запрос безопасным способом, защищая от SQL-инъекций.
                    command.Parameters.AddWithValue("@password", newPassword);// не то чел может ввести ' OR '1'='1 в поле login и получить доступ к любым аккаунтам!

                    // Логика выполнения: Вы используете ExecuteReader() для UPDATE-запроса, который не возвращает строки. Для UPDATE нужно использовать ExecuteNonQuery().
                    // Проверка результата: UPDATE не возвращает данные, поэтому проверка reader.Read() не имеет смысла.
                    int rowsAffected = command.ExecuteNonQuery(); //выполняет SQL-команду(UPDATE) и возвращает количество изменённых строк(1, если пароль обновился, или 0 то нет)

                    if (rowsAffected > 0) // Если обновлена хотя бы одна строка
                    {
                        //Возвращаем пользователя на страницу профиля
                        return true;
                    }
                    else // Если пользователь не найден
                    {
                        return false;
                    }
                }
            }

            //Добавьте проверку существования пользователя перед обновлением пароля
            //Храните пароли в хешированном виде, а не в открытом

            // Критические проблемы:
            //Пароли хранятся в открытом виде → Нужно хешировать(BCrypt.Net)

            //Нет HTTPS → Без него логины / пароли можно перехватить.

            //Нет валидации на клиенте → Можно отправить пустую форму.

            //Нет обработки дубликатов логинов → Можно зарегистрировать два одинаковых.

            //Нет сессий / JWT → После входа пользователь не "запоминается".

            //Хеширование паролей(BCrypt.Net-Next)

            //HTTPS(включить в appsettings.json и на сервере)

            //Клиентская валидация(JavaScript +HTML5 required)

            //Проверка уникальности логина(перед регистрацией)

            //ессии / JWT(чтобы пользователь оставался авторизованным)

            //Логирование ошибок(чтобы видеть, что ломается) в логах должено быть сначала дата и время лога, потом  сама суть 
            // логируем и эксепшены, хорошая база данных чтоб их записывать туда назыввается elasticsearch. Короче библиотека для логирования нужна. 
            // ну в общем и в файл логов, и в бд для логов запиши. Просто метод библиотеки вызови, передай ей текст, а всю доп инфу она сама добавит и запишет
            // но надо еще сделать файл настройки логирования так? Есть еще уровни логирования info, debug, error, warn 
            // в info логируем, если напрм прислали файл, мы его обрабатываем, видео скачалось, и т д. 
            // в debug пишутся промежуточные шаги между верхними действиями, т.е.как именно обрабатывалось, какие строчки отработали, в этот момент 
            // в error все исключения, ошибки логики, валидации и всё такое. 
            // warn - операцию выполняли, но она сильно больше потребовала ресурсов. 
            // И потом напишем код, пропускающий в elasticsearch все логи, кроме debug, пользовватели много клацают, и все эти оги не ососбо нужны нам 
        }
    }
}

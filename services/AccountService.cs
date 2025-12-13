using BCrypt.Net; 
using FaceApp2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Memory;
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
        private readonly ILogger<AccountService> _logger;
        private readonly UserPreferencesService _userPreferencesService;
        private readonly IMemoryCache _cache;
        public AccountService(IMemoryCache cache, string connectionString, SendCodeOnMale sendCodeOnMale,  ILogger<AccountService> logger, UserPreferencesService userPreferencesService)
        {
            _cache = cache;
            _connectionString = connectionString;      //конекшн стринг то вытащи из переменной окружения
            _sendCodeOnMale = sendCodeOnMale;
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

            if (client.Password != client.RepeatPassword)  //  если 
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
                            string insertClient = $@"INSERT INTO {dataOfClientsTable} (Id, FirstName, LastName, Login, Password, Age, Role) VALUES (@Id, @firstName, @lastName, @login, @password, @age, @role)";

                            client.Role = role; // присваиваем клиенту роль при регистрации. И в БД кладем
                            using (var insertClientCommand = new NpgsqlCommand(insertClient, connection))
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
                            string insertPref = $@" INSERT INTO {userPreferencesTable} (client_id, last_completed_day, last_watched_video_id, theme, language, notifications_enabled, last_login_date, account_status) VALUES (@client_id, @last_completed_day, @last_watched_video_id, @theme, @language,@notifications_enabled, @last_login_date, @account_status)";

                            userPreferences.ClientId = client.Id; // связываем предпочтения с клиентом
                            using (var insertPrefCommand = new NpgsqlCommand(insertPref, connection, transaction))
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
        // Использование БД Добавь NuGet-пакет Npgsql (официальный .NET-драйвер для Postgres).
        public async Task<AuthenticationResult> AuthenticationService(string email, string password)
        {
            try
            {
                Console.WriteLine("Метод AuthenticationService вызван!");
                _logger.LogInformation("Метод AuthenticationService вызван!");
                // Подключение к Postgres (замени строку подключения на свою)
                //string connectionString = "Host=localhost; Port=5433; Username=postgres;Password=shpak333;Database=postgres";      //Port=5433

                // Это чистый ADO.NET, а не Entity Framework. Уровень абстракции Низкий(ручной SQL), а у Entity Framework высокий (LINQ)
                // у чистого ADO.NET(Npgsql) производительность максимальная(быстрая), т.к. нет накладных расходов ORM. Выполняет ровно тот SQL, который написали. Контроль полный
                // у EF Core медленнее, но оптимальная, но с оверхедом из-за абстракций. Откуда оверхед? LINQ → SQL трансляция. Контроль не полный(ограничен ORM), но защищен от инъекций
                string dataOfClientsTable = "dataofclients";
                string userPreferences = "userpreferences";
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Проверяем, есть ли пользователь с таким логином и паролем
                    string query = $"SELECT c.id, c.login, c.password, c.role, i.language, i.account_status FROM {dataOfClientsTable} AS c JOIN {userPreferences} AS i ON c.id = i.client_id WHERE login = @login ";

                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@login", email);
                        //command.Parameters.AddWithValue("@password", password);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync()) // Если есть совпадение по логину
                            {

                                // Проверка на NULL для каждого поля
                                var dbEmail = reader.IsDBNull(1) ? null : reader.GetString(1);
                                var dbPassword = reader.IsDBNull(2) ? null : reader.GetString(2);
                                var dbRole = reader.IsDBNull(3) ? null : reader.GetString(3);
                                var dbLanguage = reader.IsDBNull(4) ? null : reader.GetString(4);
                                var dbAccountStatus = reader.IsDBNull(5) ? null : reader.GetString(5);

                                if (dbPassword == null || dbRole == null || dbEmail == null )
                                {
                                    return new AuthenticationResult { ErrorMessage = "В БД отсутствует необходимые данные" };
                                }

                                bool isСorrectPasswordHash = BCrypt.Net.BCrypt.Verify(password, reader.GetString(2));
                                // Сверяем хэши операция верификации хэша выполняется в памяти и не требует I/O.

                                if (isСorrectPasswordHash == true)
                                {
                                    var authenticationResult = new AuthenticationResult
                                    {
                                        //Id = reader.GetInt32("id"), // для jwt это надо и для сесии тоже.
                                        //Это ручной маппинг полей, т.к. явно указываем, как преобразовать данные из БД в объект. Лучше использовать имена: reader.GetInt32("id") чем по индексам
                                        // а автомапинг - когда ORM сам заполняет свойства объекта: var user = await _db.Users.FirstAsync(u => u.Id == 1); 
                                        ClientId = reader.GetGuid(0),
                                        Email = reader.GetString(1),
                                        Role = reader.GetString(3),
                                        Language = reader.GetString(4),
                                        AccountStatus = reader.GetString(5)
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
                                    return new AuthenticationResult { ErrorMessage = "Не правильный логин или пароль" };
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
            }
            catch (Exception ex)
            {

                _logger.LogError(ex, "Ошибка при аутентификации пользователя");
                return new AuthenticationResult { ErrorMessage = "Ошибка при аутентификации пользователя" };
            }

        }
        // (JS — единственный язык браузеров 20+ лет).
        // Миграции БД сделай, это – Для удобства можно добавить Entity Framework Core или Dapper.
        // Пароли хранить только в хешированном виде Используйте BCrypt.Net(самый простой и надёжный вариант для.NET).   Никогда не храните пароли в открытом виде!
        // Защита от SQL-инъекций  Всегда используйте параметризованные запросы(Dapper, EF Core или NpgsqlCommand с параметрами).
        // Базовая валидация ввода  Проверяйте длину логина / пароля, запрещайте опасные символы(например, ', ", ;).
        //  HTTPS(обязательно даже для MVP) Без HTTPS злоумышленник может перехватить логин и пароль.
        // Если нужно, могу помочь с простым примером на Dapper + PostgreSQL или подсказать, как добавить сессии
        public async Task<Client> GetClientByIdAsync(Guid Id) 
        {
            Console.WriteLine("Метод GetClientByIdAsync вызван!");
            _logger.LogInformation("Метод GetClientByIdAsync вызван!");

            if (Id == Guid.Empty)
            {
                Console.WriteLine("Ошибка: Пустой Guid передан в GetClientByIdAsync");
                _logger.LogError("Ошибка: Пустой Guid передан в GetClientByIdAsync");
                return null;
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    string dataofclients = "dataofclients";

                    string query = $"SELECT id, firstname, lastname, login, password, age, role FROM {dataofclients} WHERE id = @guidId ";

                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@guidId", Id);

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
            catch (Exception ex) 
            {
                Console.WriteLine($"Ошибка в GetClientByIdAsync: {ex.Message}");
                _logger.LogError($"Ошибка в GetClientByIdAsync: {ex.Message}");
                return null;
            }
        }

        public async Task<UserPreferences> GetUserPreferencesByClientIdAsync(Guid Id)
        {
            Console.WriteLine("Метод GetUserPreferencesByClientIdAsync вызван!");
            _logger.LogInformation("Метод GetUserPreferencesByClientIdAsync вызван!");

            if (Id == Guid.Empty)
            {
                Console.WriteLine("Ошибка: Пустой Guid передан в GetUserPreferencesByClientIdAsync");
                _logger.LogError("Ошибка: Пустой Guid передан в GetUserPreferencesByClientIdAsync");
                return null;
            }

            try
            {
                string cacheKey = $"user_pref_{Id}";

                // 1. Проверяем кэш
               /* if (_cache.TryGetValue(cacheKey, out UserPreferences cachedPreferences))
                {
                    _logger.LogInformation("UserPreferences взяты из кэша.");
                    return cachedPreferences;
                }
                _logger.LogInformation("Кэша нет. Читаем UserPreferences из БД.");
                Console.WriteLine("Кэша нет. Читаем UserPreferences из БД.");*/

                // 2. Если в кэше нет — читаем из БД
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    string userpreferences = "userpreferences";

                    string query = $"SELECT client_id, last_completed_day, last_watched_video_id, theme, language, notifications_enabled, last_login_date, account_status FROM {userpreferences} WHERE client_id = @guidId ";

                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@guidId", Id);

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
                                

                                /*// 3. Сохраняем в кэш
                                _cache.Set(cacheKey, userPreferences, new MemoryCacheEntryOptions
                                {
                                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15)
                                });
                                _logger.LogInformation("UserPreferences записаны в кэш.");*/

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
            catch (Exception ex) 
            {
                Console.WriteLine($"Ошибка в GetUserPreferencesByClientIdAsync: {ex.Message}");
                _logger.LogError($"Ошибка в GetUserPreferencesByClientIdAsync: {ex.Message}");
                return null;
            }
        }

        public async Task<ContainerForModels> GetContainerForModelsAsync(Guid Id)
        {
            Console.WriteLine("Метод GetContainerForModelsAsync вызван!");
            _logger.LogInformation("Метод GetContainerForModelsAsync вызван!");

            try
            {
                if (Id == Guid.Empty)
                {
                    Console.WriteLine("Ошибка: Пустой Guid передан в GetContainerForModelsAsync");
                    _logger.LogError("Ошибка: Пустой Guid передан в GetContainerForModelsAsync");
                    return null;
                }

                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    string query = @" SELECT c.id, c.firstname, c.lastname, c.login, c.password, c.age, c.role,  
                               p.client_id, p.last_completed_day, p.last_watched_video_id,  p.theme, p.language, p.notifications_enabled, p.last_login_date, p.account_status 
                              FROM dataofclients c LEFT JOIN userpreferences p ON p.client_id = c.id  WHERE c.id = @Id;";

                    // Здесь используется LEFT JOIN, чтобы получить данные клиента даже если у него нет связанных предпочтений пользователя, исключит NullReferenceException 
                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Id", Id);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (!await reader.ReadAsync())
                            {
                                Console.WriteLine("Нет данных. Метод GetContainerForModelsAsync");
                                _logger.LogError("Нет данных. Метод GetContainerForModelsAsync");
                                return null;
                            }

                            // ---------- CLIENT ----------
                            var client = new Client
                            {
                                Id = reader.GetGuid(0),
                                FirstName = reader.GetString(1),
                                LastName = reader.GetString(2),
                                Email = reader.GetString(3),
                                Password = reader.GetString(4),
                                Age = reader.GetInt32(5),
                                Role = reader.GetString(6)
                            };

                            // ---------- USER PREFERENCES ----------
                            UserPreferences userPrefs = null;

                            // Если подчинённой строки нет — reader[7] = NULL
                            if (!reader.IsDBNull(7))
                            {
                                userPrefs = new UserPreferences
                                {
                                    //КАК НЕЬЗЯ: смотри если бы приходило какое нибудь null значение, то можно сделать сервис починки, он отправлялся бы туда, и абдейтил бы этот null на дефолт
                                    // а здесь ставили бы дефолт значение и так бы убивали двух зайцев. Но это антипатерн. Т.к.это это метод Query(чтение). нарушается CQRS-принцип (Command ≠ Query)
                                    // Это приводит к: трудноотлавливаемым багам
                                    ClientId = reader.GetGuid(7),
                                    LastCompletedDay = reader.IsDBNull(8) ? 0 : reader.GetInt32(8),
                                    LastWatchedVideoId = reader.IsDBNull(9) ? null : reader.GetInt32(9),
                                    Theme = reader.IsDBNull(10) ? "light": reader.GetString(10),
                                    Language = reader.IsDBNull(11)? "en": reader.GetString(11),
                                    NotificationsEnabled = reader.IsDBNull(12) ? true : reader.GetBoolean(12),
                                    LastLoginDate = reader.IsDBNull(13) ? DateTime.UtcNow: reader.GetDateTime(13),
                                    AccountStatus = reader.IsDBNull(14)? "active": reader.GetString(14)
                                };
                            }
                            Console.WriteLine("Данные о пользователе успешно получены. Метод GetContainerForModelsAsync!");
                            _logger.LogInformation("Данные о пользователе успешно получены. Метод GetContainerForModelsAsync!");

                            return new ContainerForModels
                            {
                                Client = client,
                                UserPreferences = userPrefs,
                                ErrorMessage = null
                            };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка в GetContainerForModelsAsync: {ex.Message}");
                _logger.LogError($"Ошибка в GetContainerForModelsAsync: {ex.Message}");
                return null;
            }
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

        public async Task DeleteAccountService(string clientLogin = null, Guid? id = null)
        {
            // <-Сервис может принимать заявку от двух контроллеров, это не спагети, это DRY-подход (Don't Repeat Yourself) это норм. А вот контроллеры объединять нельзя, там сценарии разные->

            if (string.IsNullOrEmpty(clientLogin) && (id == null || id == Guid.Empty))
            {
                _logger.LogError("Error: Parameter is not specified!");
                throw new ArgumentException("Parameter cannot be null or empty.");
                // Если clientLogin пустой – выбрасывается ArgumentException. Это логично: метод не может работать без логина.
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    string query;
                    if (id != null && id != Guid.Empty)
                    {
                        query = "DELETE FROM dataofclients WHERE id = @id";
                    }
                    else
                    {
                        query = "DELETE FROM dataofclients WHERE login = @login";
                    }
                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        if (id != null && id != Guid.Empty)
                            command.Parameters.AddWithValue("@id", id.Value);
                        else
                            command.Parameters.AddWithValue("@login", clientLogin);

                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        if (rowsAffected == 0)
                        {
                            _logger.LogWarning($"User {clientLogin} not found");
                            throw new InvalidOperationException("User not found.");
                            // Если DELETE не затронул ни одной строки – сейчас кидается InvalidOperationException. Цель: чтобы контроллер узнал, что такой пользователь не найден.
                            // Если твоя бизнес-логика должна информировать вызывающий код, что пользователь не найден, то да, выбрасывать исключение здесь имеет смысл.
                            // Если же ты хочешь, чтобы метод просто возвращал true/false, без исключений, чтобы контроллер решал, что делать, то выбрасывать исключение не нужно.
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

        public async Task<bool> ExistMailOrNotAsync(string clientLogin)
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

                    // Проверяем, есть ли такой логин
                    string query = "SELECT 1 FROM dataofclients WHERE login = @login LIMIT 1";
                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@login", clientLogin);

                        var result = await command.ExecuteScalarAsync(); // вернёт 1, если есть, или null
                        return result != null; // true, если найден, false — если нет
                        // Для проверки, есть ли e-mail в базе, исключения выбрасывать не нужно.
                        // Обычная ситуация: пользователь мог ввести несуществующий e-mail — это не ошибка программы, а ожидаемое условие, которое нужно просто обработать.
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"An error occurred while checking user: {clientLogin}.");
                throw;
            }
        }

        public async Task<bool> ResetPasswordService(string userEmail, string newPassword)
        {
            Console.WriteLine("Метод ResetPasswordService вызван!");
            _logger.LogInformation("Метод ResetPasswordService вызван!");

            string dataOfClientsTable = "dataofclients";
            string HashedNewPassword = BCrypt.Net.BCrypt.HashPassword(newPassword, workFactor: 12);

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Проверяем, есть ли пользователь с таким логином и паролем
                    string query = $"UPDATE dataofclients SET Password = @password WHERE Login = @userEmail;";


                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@password", HashedNewPassword);
                        command.Parameters.AddWithValue("@userEmail", userEmail);

                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            Console.WriteLine($"Пароль успешно сменен");
                            _logger.LogWarning($"Пароль успешно сменен");
                            return true;
                        }
                        else
                        {
                            Console.WriteLine($"Не удалось сменить пароль");
                            _logger.LogWarning($"Не удалось сменить пароль");
                            return false;
                        }
                    }
                }
            }
            catch (Exception ex) 
            {
                Console.WriteLine($"Ошибка в методе ResetPasswordService: {ex}");
                _logger.LogWarning($"Ошибка в методе ResetPasswordService: {ex}");
                return false;
            }

            

            //string connectionString = "Host=localhost; Port=5433; Username=postgres;Password=shpak333;Database=postgres";
            // Вариант (лучший): Внедрять строку подключения через IOptions (рекомендуемый способ в ASP.NET Core)
            // Если есть env перменная, и с ней что то не так, то  ASP.NET автоматически возьмет значение из jsonки. env-переменные)? Это системные переменные(не файлы!), 
            // которые можно задать вручную в терминале или автоматически (через Docker, облако, CI/CD). Хранится env в операционной системе/Docker(не попадает в Git), а не в файле в проекте как json. 
            // Её варик динамическое измененить(без перезапуска приложения). Но и отдельно джейсонку нах создавать чист для одной коннекшн строки, у тебя ж не очень сложные настройки БД (например, 10+ строк подключения к разным сервисам).
            // В Git-репозиторий нельзя коммитить appsettings.json с паролями! Т.е. Добавьте appsettings.json в .gitignore. и создайте шаблон appsettings.Example.json(без паролей) и закоммитьте его.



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

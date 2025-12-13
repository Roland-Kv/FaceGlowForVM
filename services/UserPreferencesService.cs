using FaceApp2.Models;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System;
using System.Reflection;

namespace FaceApp2.services
{
    public class UserPreferencesService
    {
        private readonly ILogger<UserPreferencesService> _logger;
        private readonly string _connectionString;
        private readonly AccountService _accountService;



        public UserPreferencesService(string connectionString, ILogger<UserPreferencesService> logger) //AccountService accountService
        {
            _connectionString = connectionString;
            _logger = logger;
            //_accountService = accountService;
        }
        // МЕТОДЫ, КОТОРЫЕ ПОЛУЧАЮТ ДАННЫЕ ИЗ БАЗЫ ДАННЫХ



        // МЕТОДЫ, КОТОРЫЕ МЕНЯЮТ ЧТО -ТО В БАЗЕ ДАННЫХ

        // 0 меняет последний пройденный день
        public async Task<bool> SetDefoultValuesService(Guid ClientId) // ЭТО ПОКА ВРОДЕ НИГДЕ НЕ ЮЗАЕТСЯ, НО ХЗ, ПРОВЕРЬ ЕСЛИ ДЕЛИТИТЬ ДУМАЕШЬ
        {

            // Есть такая Команда ALTER TABLE в PostgreSQL позволяет изменять структуру уже существующей таблицы:
            // добавлять / удалять колонки  менять тип данных ставить DEFAULT значения ставить или убирать NOT NULL ограничения
            // alter table userpreferences 
            // ALTER COLUMN last_completed_day SET DEFAULT 1,
            // alter column notifications_enabled set default true,
            // alter column theme set default 'light',
            // alter column language SET DEFAULT 'en',
            // alter column last_login_date SET DEFAULT now(),
            // ALTER COLUMN account_status SET DEFAULT 'active'; а то пользователь не сможет по нашей вине зайти в аккаунт и он по идее если что то нал, вернет дефолтные значения,
            // но сами значения в бд не починятся, самим апдейтить придется
            // некоторые вещи не обязательно делать именно в коде, а можно и в самой бд

            Console.WriteLine($"Метод SetDefoultValuesService вызван");
            _logger.LogInformation($"Метод SetDefoultValuesService вызван");
            try
            {
                string userpreferences = "userpreferences"; // Tables name

                UserPreferences userPref = new UserPreferences
                {
                    ClientId = ClientId,
                    LastCompletedDay = 1, // Начальный день
                    LastWatchedVideoId = null, // Нет просмотренных видео
                    Theme = "light", // Тема по умолчанию
                    Language = "eng", // Язык по умолчанию
                    NotificationsEnabled = true, // Уведомления включены по умолчанию
                    LastLoginDate = DateTime.UtcNow, // Текущая дата и время
                    AccountStatus = "active" // Статус аккаунта по умолчанию
                };
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    string insertQuery = $@"INSERT INTO {userpreferences} (client_id, last_completed_day, last_watched_video_id, theme, language, notifications_enabled, last_login_date, account_status) VALUES (@client_id, @last_completed_day, @last_watched_video_id, @theme, @language, @notifications_enabled, @last_login_date, @account_status)";

                    using (var insertCommand = new NpgsqlCommand(insertQuery, connection))
                    {
                        insertCommand.Parameters.AddWithValue("@client_id", ClientId);
                        insertCommand.Parameters.AddWithValue("@last_completed_day", userPref.LastCompletedDay);
                        insertCommand.Parameters.AddWithValue("@last_watched_video_id", (object)userPref.LastWatchedVideoId ?? DBNull.Value);
                        // Здесь нужно явно преобразовать null в DBNull.Value, а то Npgsql не знает, как обработать null
                        insertCommand.Parameters.AddWithValue("@theme", userPref.Theme);
                        insertCommand.Parameters.AddWithValue("@language", userPref.Language);
                        insertCommand.Parameters.AddWithValue("@notifications_enabled", userPref.NotificationsEnabled);
                        insertCommand.Parameters.AddWithValue("@last_login_date", userPref.LastLoginDate);
                        insertCommand.Parameters.AddWithValue("@account_status", userPref.AccountStatus);

                        int rowsAffected = await insertCommand.ExecuteNonQueryAsync(); // Вот это критически важно!  // вместо insertCommand.ExecuteNonQuery

                        if (rowsAffected > 0)
                        {
                            Console.WriteLine($"Запись в таблице {userpreferences} создана. Метод SetDefoultValuesService");
                            _logger.LogInformation($"Запись в таблице {userpreferences} создана. Метод SetDefoultValuesService");
                            return true;
                        }
                        else
                        {
                            Console.WriteLine($"Не удалось создать запись в таблице {userpreferences}. Метод SetDefoultValuesService");
                            _logger.LogWarning($"Не удалось создать запись в таблице {userpreferences}. Метод SetDefoultValuesService");
                            return false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка в методе SetDefoultValuesService: {ex}");
                _logger.LogError($"Ошибка в методе SetDefoultValuesService: {ex}");
                return false;
            }
        }

       

        // меняет последний пройденный день
        public async Task<bool> PlusOneMoreDayService(Guid ClientId, int dayNumber)
        {
            Console.WriteLine($"Метод PlusOneMoreDayService вызван");
            _logger.LogInformation($"Метод PlusOneMoreDayService вызван");
            Console.WriteLine($"Передалось число: {dayNumber}, метод PlusOneMoreDayService");

            string userpreferences = "userpreferences"; // Tables name

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    string query;
                    if (dayNumber >= 31) // 31 просто чтоб шкала прогресса доходила до конца, все равно в цикле вью она до 30 обрезается и больше 30 кнопок не покажет
                    {
                        query = $"UPDATE {userpreferences} SET last_completed_day = 31 WHERE client_id = @client_id ";
                    }
                    else
                    {
                        query = $"UPDATE {userpreferences} SET last_completed_day = " +
                                "CASE " +
                                "WHEN @dayNumber = last_completed_day THEN @dayNumber + 1 " +
                                "ELSE last_completed_day " +
                                "END " +
                                "WHERE client_id = @client_id";
                    }

                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@client_id", ClientId);
                        command.Parameters.AddWithValue("@dayNumber", dayNumber);

                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            Console.WriteLine($"Успешно пройден еще один день");
                            _logger.LogInformation($"Успешно пройден еще один день");
                            return true;
                        }
                        else
                        {
                            Console.WriteLine($"Не удалось добавить день");
                            _logger.LogWarning($"Не удалось добавить день");
                            return false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка в методе PlusOneMoreDayService: {ex}");
                _logger.LogError($"Ошибка в методе PlusOneMoreDayService: {ex}");
                return false;
            }
           
        }

        public async Task<bool> SetDefoultDayService(Guid ClientId)
        {
            Console.WriteLine($"Метод SetDefoultDayService вызван");
            _logger.LogInformation($"Метод SetDefoultDayService вызван");

            string userpreferences = "userpreferences"; // Tables name

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    int actualDay = 0;

                    await connection.OpenAsync();


                    string query = $"UPDATE {userpreferences} SET last_completed_day = 0 WHERE client_id = @client_id";

                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@client_id", ClientId);

                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            Console.WriteLine($"Успешно пройден еще один день");
                            _logger.LogInformation($"Успешно пройден еще один день");
                            return true;
                        }
                        else
                        {
                            Console.WriteLine($"Не удалось добавить день");
                            _logger.LogWarning($"Не удалось добавить день");
                            return false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка в методе SetDefoultDayService: {ex}");
                _logger.LogError($"Ошибка в методе SetDefoultDayService: {ex}");
                return false;
            }

        }

        public async Task<bool> ChangeFirstAndLastNameService(Guid Id, string FirstName, string LastName)
        {
            Console.WriteLine($"Метод ChangeFirstAndLastNameService вызван");
            _logger.LogInformation($"Метод ChangeFirstAndLastNameService вызван");

            string dataofclients = "dataofclients"; // Tables name

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    int actualDay = 0;

                    await connection.OpenAsync();


                    string query = $"UPDATE {dataofclients} SET firstName = @FirstName, lastName = @LastName WHERE id = @id";

                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@id", Id);
                        command.Parameters.AddWithValue("@FirstName", FirstName);
                        command.Parameters.AddWithValue("@LastName", LastName);

                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            Console.WriteLine($"FirstName и LastName успешно изменены");
                            _logger.LogInformation($"FirstName и LastName успешно изменены");
                            return true;
                        }
                        else
                        {
                            Console.WriteLine($"Не удалось изменить FirstName и LastName");
                            _logger.LogWarning($"Не удалось изменить FirstName и LastName");
                            return false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка в методе ChangeFirstAndLastNameService: {ex}");
                _logger.LogError($"Ошибка в методе ChangeFirstAndLastNameService: {ex}");
                return false;
            }
        }

        public async Task<bool> ChangeLoginService(Guid Id, string Email)
        {
            Console.WriteLine($"Метод ChangeLoginService вызван");
            _logger.LogInformation($"Метод ChangeLoginService вызван");

            Console.WriteLine($"Id: {Id}");
            _logger.LogInformation($"Id: {Id}");
            Console.WriteLine($"Email: {Email}");
            _logger.LogInformation($"Email: {Email}");

            string dataofclients = "dataofclients"; // Tables name

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    int actualDay = 0;

                    await connection.OpenAsync();


                    string query = $"UPDATE {dataofclients} SET login = @Login WHERE id = @id";

                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@id", Id);
                        command.Parameters.AddWithValue("@Login", Email);

                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            Console.WriteLine($"Login успешно изменен");
                            _logger.LogInformation($"Login успешно изменен");
                            return true;
                        }
                        else
                        {
                            Console.WriteLine($"Не удалось изменить Login");
                            _logger.LogWarning($"Не удалось изменить Login");
                            return false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка в методе ChangeLoginService: {ex}");
                _logger.LogError($"Ошибка в методе ChangeLoginService: {ex}");
                return false;
            }
        }


        // меняет язык приложения. Здесь языков может быть несколько, поэтому в этом методе свой запрос //////ПРОСТО БЫЛ НЕ ВЕРНЫЙ СИНТАКСИС В SQL ЗАПРОСЕ ПРОБЕЛА НЕ БЫЛО 
        public async Task<bool> ChangeLanguageService(Guid ClientId, string language)  
        {
            Console.WriteLine($"Метод ChangeLanguageService вызван");
            _logger.LogInformation($"Метод ChangeLanguageService вызван");

            string userpreferences = "userpreferences"; // Tables name
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    string query = $"UPDATE {userpreferences} SET language = @language WHERE client_id = @client_id;";
                        

                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@client_id", ClientId);
                        command.Parameters.AddWithValue("@language", language);  // мы делаем это так, чтобы избежать SQL инъекций

                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            Console.WriteLine($"Язык успешно сменен");
                            _logger.LogInformation($"Язык успешно сменен");
                            return true;
                        }
                        else
                        {
                            Console.WriteLine($"Не удалось сменить язык");
                            _logger.LogWarning($"Не удалось сменить язык");
                            return false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка в методе ChangeLanguageService: {ex}");
                _logger.LogError($"Ошибка в методе ChangeLanguageService: {ex}");
                return false;
            }
        }


        //  меняет дату последнего входа
        public async Task<bool> LastLoginDateService(Guid ClientId)
        {
            Console.WriteLine($"Метод LastLoginDateService вызван");
            _logger.LogInformation($"Метод LastLoginDateService вызван");

            string userpreferences = "userpreferences"; // Tables name
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    int actualDay = 0;

                    await connection.OpenAsync();

                    string query = $"UPDATE {userpreferences} SET last_login_date = {DateTime.UtcNow} WHERE client_id = @client_id";

                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@client_id", ClientId);

                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            Console.WriteLine($" Дата последнего входа успешно обновлена");
                            _logger.LogInformation($" Дата последнего входа успешно обновлена");
                            return true;
                        }
                        else
                        {
                            Console.WriteLine($"Не удалось обновить дату последнего входа");
                            _logger.LogWarning($"Не удалось обновить дату последнего входа");
                            return false;
                        }
                    }
                   
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка в методе LastLoginDateService: {ex}");
                _logger.LogError($"Ошибка в методе LastLoginDateService: {ex}");
                return false;
            }
            
        }

        // меняет настройки уведомлений.Здесь булевое значение, поэтому в этом методе свой запрос
        public async Task<bool> NotificationsService(Guid ClientId)
        {
            
            Console.WriteLine($"Метод NotificationsService вызван");
            _logger.LogInformation($"Метод NotificationsService вызван");

            string userpreferences = "userpreferences"; // Tables name
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    string query = $"UPDATE {userpreferences} SET notifications_enabled = " +
                        "CASE " +
                        "WHEN notifications_enabled = true THEN false " +
                        "WHEN notifications_enabled = false THEN true " +
                        "END " +
                        "WHERE client_id = @client_id";
                    // это не текст а булевое значение, поэтому false и true не в одинарных ковычках ''

                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@client_id", ClientId);

                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            Console.WriteLine($"Настройка notifications_enabled(уведомления) успешно обновлена");
                            _logger.LogInformation($"Настройка notifications_enabled(уведомления) успешно обновлена");
                            return true;
                        }
                        else
                        {
                            Console.WriteLine($"Не удалось обновить настройку notifications_enabled");
                            _logger.LogWarning($"Не удалось обновить настройку notifications_enabled");
                            return false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка в методе NotificationsService: {ex}");
                _logger.LogError($"Ошибка в методе NotificationsService: {ex}");
                return false;
            }
        }

        //  меняет тему обоев 
        public async Task<bool> ChangeScreenThemeService(Guid ClientId)
        {
            string MethodName = "ChangeScreenThemeService";
            string columnName = "theme";
            string value1 = "light";
            string value2 = "dark";
            bool isDone = await UpdateSomePreferenceService(ClientId, MethodName, columnName, value1, value2);
            if (isDone) 
                return true;
            else
                return false;
        }

        public async Task<string> GetAccountStatusService(Guid ClientId)
        {
            // Сначала получаем текущий статус пользователя
            string userpreferences = "userpreferences"; // Tables name

            string resultStatus = null;

            try
            {
                Console.WriteLine($"Метод GetAccountStatusService вызван");
                _logger.LogInformation($"Метод GetAccountStatusService вызван");

                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    string query = $"SELECT account_status FROM {userpreferences} WHERE client_id = @client_id";
                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@client_id", ClientId);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync()) // Если есть совпадение
                            {
                                resultStatus = reader.GetString(0);

                                Console.WriteLine($"Статус успешно получен. Метод GetAccountStatusService");
                                _logger.LogInformation($"Статус успешно получен. Метод GetAccountStatusService");

                                return resultStatus;
                            }
                            else
                            {
                                Console.WriteLine("Нет совпадения в базе данных по Id, или не правильный запрос в БД. Метод GetAccountStatusService");
                                _logger.LogError("Нет совпадения в базе данных по Id, или не правильный запрос в БД. Метод GetAccountStatusService");
                                return null;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при вызове метода GetAccountStatusService: {ex}");
                _logger.LogError($"Ошибка при вызове метода GetAccountStatusService: {ex}");
                return null;
            }
        }

        //  меняет статус аккаунта
        public async Task<bool> ChangeAccountStatusService(Guid ClientId)
        {
            // Сначала получаем текущий статус пользователя
            string status = await GetAccountStatusService(ClientId);

            // Проверяем бизнес-правило: если заблокирован, отменяем действие
            if (status == "blocked")
            {
                _logger.LogWarning($"Невозможно изменить статус заблокированного пользователя: {ClientId}");
                return false;
            }

            string MethodName = "ChangeAccountStatusService";
            string columnName = "account_status";
            string value1 = "active";
            string value2 = "not active";
            bool isDone = await UpdateSomePreferenceService(ClientId, MethodName, columnName, value1, value2);
            if (isDone)
                return true;
            else
                return false;
        }

        public async Task<bool> UpdateSomePreferenceService(Guid ClientId, string MethodName, string columnName, string value1, string value2)
        {
            Console.WriteLine($"Метод {MethodName} вызван");
            _logger.LogInformation($"Метод {MethodName} вызван");

            string userpreferences = "userpreferences"; // Tables name

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    string query = $"UPDATE {userpreferences} SET {columnName} = " +
                        "CASE " +
                        $"WHEN {columnName}  is null THEN @value1 " +
                        $"WHEN {columnName} = @value1 THEN @value2 " +
                        $"WHEN {columnName} = @value2 THEN @value1 " +
                        "END " +
                        "WHERE client_id = @client_id";

                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@client_id", ClientId);
                        command.Parameters.AddWithValue("@value1", value1);
                        command.Parameters.AddWithValue("@value2", value2);

                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            Console.WriteLine($"Настройка '{columnName}' успешно обновлена");
                            _logger.LogWarning($"Настройка '{columnName}' успешно обновлена");
                            return true;
                        }
                        else
                        {
                            Console.WriteLine($"Не удалось обновить настройку '{columnName}'");
                            _logger.LogInformation($"Не удалось обновить настройку '{columnName}'");
                            return false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при обработке методом UpdateSomePreferenceService, данных из метода {MethodName}: {ex}");
                _logger.LogError($"Ошибка при обработке методом UpdateSomePreferenceService, данных из метода {MethodName}: {ex}");
                return false;
            }
            
        }
    }

    
}

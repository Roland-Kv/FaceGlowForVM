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


        public UserPreferencesService(string connectionString, ILogger<UserPreferencesService> logger)
        {
            _connectionString = connectionString;
            _logger = logger;
        }
        // МЕТОДЫ, КОТОРЫЕ ПОЛУЧАЮТ ДАННЫЕ ИЗ БАЗЫ ДАННЫХ



        // МЕТОДЫ, КОТОРЫЕ МЕНЯЮТ ЧТО -ТО В БАЗЕ ДАННЫХ

        // 0 меняет последний пройденный день
        public async Task<bool> SetDefoultValues(Guid ClientId)
        {
            Console.WriteLine($"Метод SetDefoultValues вызван");
            _logger.LogInformation($"Метод SetDefoultValues вызван");

            string userpreferences = "userpreferences"; // Tables name

            UserPreferences userPref = new UserPreferences
            {
                ClientId = ClientId,
                LastCompletedDay = 0, // Начальный день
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
                        Console.WriteLine($"Запись в таблице {userpreferences} создана. Метод SetDefoultValues");
                        _logger.LogInformation($"Запись в таблице {userpreferences} создана. Метод SetDefoultValues");
                        return true;
                    }
                    else
                    {
                        Console.WriteLine($"Не удалось создать запись в таблице {userpreferences}. Метод SetDefoultValues"); 
                        _logger.LogWarning($"Не удалось создать запись в таблице {userpreferences}. Метод SetDefoultValues");
                        return false;
                    }
                }
            }
        }

        // меняет последний пройденный день

        
        public async Task<bool> OneMoreDay(Guid ClientId)
        {
            Console.WriteLine($"Метод OneMoreDay вызван");
            _logger.LogInformation($"Метод OneMoreDay вызван");

            string userpreferences = "userpreferences"; // Tables name

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    int actualDay = 0;

                    await connection.OpenAsync();

                    string query = "UPDATE userpreferences SET last_completed_day = last_completed_day + 1 WHERE client_id = @client_id";

                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@client_id", ClientId);

                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            Console.WriteLine($"Пройден еще один день");
                            _logger.LogWarning($"Пройден еще один день");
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
                Console.WriteLine($"Ошибка {ex}");
                _logger.LogWarning($"Ошибка {ex}");
                return false;
            }
           
        }

        //  меняет последний просмотренный видoc
        public async Task<bool> WatchedAnotherVideo(string login)
        {
            return false;
        }


        // меняет язык приложения
        public async Task<bool> ChangeLanguage(Guid ClientId)  //////ПРОСТО БЫЛ НЕ ВЕРНЫЙ СИНТАКСИС В SQL ЗАПРОСЕ ПРОБЕЛА НЕ БЫЛО 
        {
            Console.WriteLine($"Метод ChangeLanguage вызван");
            _logger.LogInformation($"Метод ChangeLanguage вызван");

            string userpreferences = "userpreferences"; // Tables name
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    string query = $"UPDATE userpreferences SET language  = " +
                        "CASE " +
                        "WHEN language = 'ru' THEN 'eng' " +
                        "WHEN language = 'eng' THEN 'ru' " +
                        "END " +
                        "WHERE client_id = @client_id";

                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@client_id", ClientId);

                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            Console.WriteLine($"Язык сменен");
                            _logger.LogWarning($"Язык сменен");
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
                Console.WriteLine($"Ошибка {ex}");
                _logger.LogWarning($"Ошибка {ex}");
                return false;
            }
        }


        //  меняет дату последнего входа
        public async Task<bool> LastLoginDate(Guid ClientId)
        {
            Console.WriteLine($"Метод LastLoginDate вызван");
            _logger.LogInformation($"Метод LastLoginDate вызван");

            string userpreferences = "userpreferences"; // Tables name

            using (var connection = new NpgsqlConnection(_connectionString))
            {
                int actualDay = 0;

                await connection.OpenAsync();

                string query = $"UPDATE userpreferences SET last_login_date = {DateTime.UtcNow} WHERE client_id = @client_id";

                using (var command = new NpgsqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@client_id", ClientId);

                    int rowsAffected = await command.ExecuteNonQueryAsync();

                    if (rowsAffected > 0)
                    {
                        Console.WriteLine($"Обновлена дата последнего входа");
                        _logger.LogWarning($"Обновлена дата последнего входа");
                        return true;
                    }
                }
                Console.WriteLine($"Не удалось обновить дату последнего входа");
                _logger.LogWarning($"Не удалось обновить дату последнего входа");
                return false;
            }
        }

        // меняет настройки уведомлений
        public async Task<bool> Notifications(Guid ClientId)
        {
            Console.WriteLine($"Метод Notifications вызван");
            _logger.LogInformation($"Метод Notifications вызван");

            string userpreferences = "userpreferences"; // Tables name
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    string query = $"UPDATE userpreferences SET notifications_enabled = " +
                        "CASE " +
                        "WHEN notifications_enabled = TRUE THEN FALSE " +
                        "WHEN notifications_enabled = FALSE THEN TRUE " +
                        "END " +
                        "WHERE client_id = @client_id";
                    // это не текст а булевое значение, поэтому false и true не в одинарных ковычках ''

                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@client_id", ClientId);

                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            Console.WriteLine($"Настройка notifications_enabled успешно обновлена");
                            _logger.LogWarning($"Настройка notifications_enabled успешно обновлена");
                            return true;
                        }
                    }
                    Console.WriteLine($"Не удалось обновить настройку notifications_enabled");
                    _logger.LogWarning($"Не удалось обновить настройку notifications_enabled");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка {ex}");
                _logger.LogWarning($"Ошибка {ex}");
                return false;
            }
        }

        //  меняет тему обоев 
        public async Task<bool> ChangeScreenTheme(Guid ClientId)
        {
            string MethodName = "ChangeScreenTheme";
            string columnName = "theme";
            string value1 = "light";
            string value2 = "dark";
            bool isDone = await UpdateSomePreference(ClientId, MethodName, columnName, value1, value2);
            if (isDone) 
                return true;
            else
                return false;
        }

        //  меняет статус аккаунта
        public async Task<bool> ChangeAccountStatus(Guid ClientId)
        {
            string MethodName = "ChangeAccountStatus";
            string columnName = "account_status";
            string value1 = "active";
            string value2 = "not_active";
            bool isDone = await UpdateSomePreference(ClientId, MethodName, columnName, value1, value2);
            if (isDone)
                return true;
            else
                return false;
        }

        public async Task<bool> UpdateSomePreference(Guid ClientId, string MethodName, string columnName, string value1, string value2)
        {
            Console.WriteLine($"Метод {MethodName} вызван");
            _logger.LogInformation($"Метод {MethodName} вызван");

            string userpreferences = "userpreferences"; // Tables name

            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                string query = $"UPDATE userpreferences SET {columnName} = " +
                    "CASE " +
                    "WHEN theme = @value1 THEN @value2 " +
                    "WHEN theme = @value2 THEN @value1 " +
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
                }
                Console.WriteLine($"Не удалось обновить настройку '{columnName}'");
                _logger.LogWarning($"Не удалось обновить настройку '{columnName}'");
                return false;
            }
        }
    }

    
}

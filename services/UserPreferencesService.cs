using FaceApp2.Models;
using Npgsql;
using System;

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
                Theme = "Default", // Тема по умолчанию
                Language = "English", // Язык по умолчанию
                NotificationsEnabled = true, // Уведомления включены по умолчанию
                LastLoginDate = DateTime.UtcNow, // Текущая дата и время
                AccountStatus = "Active" // Статус аккаунта по умолчанию
            };
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                string insertQuery = $@"INSERT INTO {userpreferences} (сlient_id, last_completed_day, last_watched_video_id, theme, language, notifications_enabled, last_login_date, account_status) VALUES (@client_id, @last_completed_day, @last_watched_video_id, @theme, @language, @notifications_enabled, @last_login_date, @account_status)";

                using (var insertCommand = new NpgsqlCommand(insertQuery, connection))
                {
                    insertCommand.Parameters.AddWithValue("@сlient_id", ClientId);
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
                        Console.WriteLine($"Не удалось создать запись в таблице {userpreferences}. Метод ProfileCreateServices"); 
                        _logger.LogWarning($"Не удалось создать запись в таблице {userpreferences}. Метод ProfileCreateServices");
                        return false;
                    }
                }
            }
        }

        // 1 меняет последний пройденный день

        public async Task<bool> AnotherВayHasPassed(string login)
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                string query = "SELECT id, firstname, lastname, login, password, age, role FROM DataOfClients WHERE id = @guidId ";

                using (var command = new NpgsqlCommand(query, connection))
                {
                   // command.Parameters.AddWithValue("@guidId", guidId);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync()) // Если есть совпадение
                        {
                            var client = new Client //Сервис должен возвращать полные данные пользователя
                            {
                                Id = reader.GetGuid(0),
                                FirstName = reader.GetString(1),
                                LastName = reader.GetString(2),
                                Login = reader.GetString(3),
                                Password = reader.GetString(4),
                                Age = reader.GetInt32(5),
                                Role = reader.GetString(6)
                            };
                            return false;
                        }
                        else
                        {
                            return false; // Если нет совпадения @@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@
                        }
                    }
                }
            }
            return false;
        }

        // 2 меняет последний просмотренный видoc
        public async Task<bool> WatchedAnotherVideo(string login)
        {
            return false;
        }

        // 3 меняет тему обоев 
        public async Task<bool> ChangeScreenTheme(string login)
        {
            return false;
        }

        // 4 меняет язык приложения
        public async Task<bool> ChangeLanguage(string login)
        {
            return false;
        }

        // 5 меняет настройки уведомлений
        public async Task<bool> Notifications(string login)
        {
            return false;
        }

        // 6 меняет дату последнего входа
        public async Task<bool> LastLoginDate(string login)
        {
            return false;
        }

        // 7 меняет статус аккаунта
        public async Task<bool> AccountStatus(string login)
        {
            return false;
        }

    }
}

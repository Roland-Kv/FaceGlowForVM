using FaceApp2.Models;
using Npgsql;
using System;

namespace FaceApp2.services
{
    public class UserPreferencesService
    {
        private readonly ILogger<AccountService> _logger;
        private readonly string _connectionString;


        public UserPreferencesService(string connectionString, ILogger<UserPreferencesService> logger)
        {
            _connectionString = connectionString;
            _logger = logger;
        }
        // МЕТОДЫ, КОТОРЫЕ ПОЛУЧАЮТ ДАННЫЕ ИЗ БАЗЫ ДАННЫХ



        // МЕТОДЫ, КОТОРЫЕ МЕНЯЮТ ЧТО -ТО В БАЗЕ ДАННЫХ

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

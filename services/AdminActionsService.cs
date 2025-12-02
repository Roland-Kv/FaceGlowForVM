using FaceApp2.Models;
using Npgsql;
using System.Reflection.Metadata.Ecma335;

namespace FaceApp2.services
{
    public class AdminActionsService
    {
        private readonly string _connectionString;
        private readonly ILogger<AdminActionsService> _logger;
        public AdminActionsService(string connectionString, ILogger<AdminActionsService> logger)
        {
            this._connectionString = connectionString;
            this._logger = logger;
        }

        public async Task<UsersModelForAdminsWithPage> GetAllUserService(int page)
        {
            Console.WriteLine("Метод GetAllUserService вызван!");
            _logger.LogInformation("Метод GetAllUserService вызван!");

            try
            {
                page = page <= 0 ? 1 : page; // гарантируем, что page >= 1

                UsersModelForAdminsWithPage usersModelForAdminsWithPage = new UsersModelForAdminsWithPage();

                List<UsersModelForAdmins> users = new List<UsersModelForAdmins>();

                using (NpgsqlConnection connection = new NpgsqlConnection(_connectionString))
                {
                    string query = null;
                    int limit = 5; // Количество записей на страницу
                    int offset = (page - 1) * limit;
                    

                    if (page == 1)
                    {
                        query = "SELECT id, firstname, lastname, login, role, COUNT(*) OVER() AS total_rows FROM dataofclients LIMIT @limit";
                    }
                    else 
                    {
                        query = "SELECT id, firstname, lastname, login, role, COUNT(*) OVER() AS total_rows FROM dataofclients LIMIT @limit OFFSET @offset;";
                    }

                    await connection.OpenAsync();

                    using (NpgsqlCommand command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@limit", limit); // параметры добавляй перед ExecuteReaderAsync

                        if (page > 1)  // добавляем только если нужно
                            command.Parameters.AddWithValue("@offset", offset); 

                        using (NpgsqlDataReader reader = await command.ExecuteReaderAsync())
                        {

                            while (await reader.ReadAsync())
                            {
                                UsersModelForAdmins user = new UsersModelForAdmins
                                {
                                    id = reader.GetGuid(0),
                                    firstname = reader.GetString(1),
                                    laststname = reader.GetString(2),
                                    email = reader.GetString(3),
                                    role = reader.GetString(4),
                                    totalrows = reader.GetInt32(5)
                                };

                                users.Add(user);
                            }
                        }
                    }

                    int totalCount = users.FirstOrDefault()?.totalrows ?? 0;
                    bool hasNextPage = totalCount > offset + limit;


                    usersModelForAdminsWithPage.Users = users;
                    usersModelForAdminsWithPage.Page = page;
                    usersModelForAdminsWithPage.HasNextPage = hasNextPage;
                }
                Console.WriteLine("Пользователи успешно получены. Метод GetAllUserService!");
                _logger.LogInformation("Пользователи успешно получены. Метод GetAllUserService!");

                return usersModelForAdminsWithPage;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при выполнении GetAllUserService");
                Console.WriteLine(ex + "Ошибка при выполнении GetAllUserService");
                return null;
            }
        }

    }
}
        
    


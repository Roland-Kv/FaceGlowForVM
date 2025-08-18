using Microsoft.Extensions.Options;

namespace FaceApp2.wwwroot
{
    public class DatabaseSettingsService
    {
        public string PostgresConnection { get; set; }
    }

    public class MyDatabaseService
    {
        private readonly string _connectionString;

        public MyDatabaseService(IOptions<DatabaseSettingsService> databaseSettings) //что если IOptions убрать отсюда
        {
            _connectionString = databaseSettings.Value.PostgresConnection;
            // _connectionString = databaseSettings["ConnectionStrings:PostgresConnection"]; а можно так, но это без IOptions<HHHH>, а через IConfiguration 
            // IOptions<T> позволяет добавить проверку настроек при старте приложения. Если PostgresConnection не указан, приложение упадёт сразу при запуске,
            // а не в середине работы. Горячая перезагрузка (Hot Reload) с IOptions < T >. Если изменить appsettings.json во время работы приложения, новые значения
            // автоматически подхватятся(полезно в Development). А для IConfiguration чтобы обновить значения, нужно перезагрузить конфигурацию вручную.
            // с IConfiguration, вы получаете доступ к данным конфигурации (например, из appsettings.json) через строковые ключи и там нет проверки типов, значение
            // всегда возвращается как string, даже если в конфиге число, т.е. вернет налл, и ты не поймеш в чем дело, а оптионс ошику даст. 
            // Рефакторинг усложнён без IOptions - если переименовать поле в appsettings.json, нужно вручную искать все ключи в коде. Как IOptions<T> решает эти проблемы?
            // Вместо строковых ключей вы работаете с типизированным объектом:


        }

        // Если Дбивер не работает: и Сообщение "Connection refused: getsockopt" означает, что программа DBeaver попыталась подключиться к серверу PostgreSQL, но сам сервер отклонил это
        // Проверьте, запущен ли сервер PostgreSQL. Нажмите Win + R, введите services.msc и нажмите Enter. Найдите в списке службу с названием PostgreSQL.
        // Убедитесь, что её статус — "Running" (Работает). Если нет, нажмите пкм и выберите "Start" (Запустить).
        public string GetConnectionString()  
        {
            return _connectionString;
        }

        // ... другие методы работы с базой данных.  Всякие обращения например сюда. 
    }
}

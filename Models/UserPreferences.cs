namespace FaceApp2.Models
{
    public class UserPreferences
    {
        public int Id { get; set; }

        // Внешний ключ для связи с таблицей клиентов
        public Guid ClientId { get; set; }

        // Прогресс
        public int LastCompletedDay { get; set; }
        public int? LastWatchedVideoId { get; set; }

        // Настройки
        public string Theme { get; set; }
        public string Language { get; set; }
        public bool NotificationsEnabled { get; set; }

        // Другие данные
        public DateTime LastLoginDate { get; set; }
        public string AccountStatus { get; set; }
    }
}

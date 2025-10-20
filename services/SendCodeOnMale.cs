using Microsoft.Extensions.Caching.Memory;
using MailKit.Net.Smtp;    // а этот не устарел, но там тоже SmtpClient юзается
using MailKit.Security;
using MimeKit;
using MimeKit.Text;
//using System.Net;        // это для SmtpClient а он уже устарел
//using System.Net.Mail;   // это для SmtpClient

namespace FaceApp2.services
{
    public class SendCodeOnMale
    {
        private readonly IMemoryCache _cache;
        private readonly TimeSpan _codeExpiry = TimeSpan.FromMinutes(5);  // код живет 5 минут // DI внедрит IMemoryCache автоматически

        private readonly ILogger<SendCodeOnMale> _logger;
        public SendCodeOnMale(IMemoryCache cache, ILogger<SendCodeOnMale> logger)
        {
            _cache = cache;
            _logger = logger;
        }

        // 1. Генерация кода + сохранение в кэш
        public async Task<string> GenerateAndCacheCode(string userEmail)
        {
            Console.WriteLine(" Метод GenerateAndCacheCode вызван!");
            _logger.LogInformation(" Метод GenerateAndCacheCode вызван!");

            string code = new Random().Next(100000, 999999).ToString();  // можно сделать другую строку генерации кода, более надежную. 
            await Task.Run(() => _cache.Set(userEmail, code, _codeExpiry)); // делает запись в кэш по ключу userEmail. Ключом  доступа к значению code выступает userEmail

            Console.WriteLine("Код сгенерирован. Метод GenerateAndCacheCode");
            _logger.LogInformation("Код сгенерирован. Метод GenerateAndCacheCode");
            return code;
            
        }

        // 2. Отправка кода на почту (вызывается после GenerateAndCacheCode)  /// Вроде включил двухфакторную аутентификацию и вот какой то код он мне дал AEBU6-LS69S-L8JSF-X6E3T-GAHF6
        public async Task<bool> SendCodeByEmail(string userEmail, string code)   
        {
            Console.WriteLine(" Метод SendCodeByEmail вызван!");
            _logger.LogInformation(" Метод SendCodeByEmail вызван!");
            try 
            {
                MimeMessage message = new MimeMessage();

                message.From.Add(new MailboxAddress("FaceApp2", "justrolick@gmail.com"));
                message.To.Add(new MailboxAddress("User", userEmail));
                message.Subject = "Verification code";
                message.Body = new TextPart(TextFormat.Plain) {Text = $"your code {code}"};

                using SmtpClient smtp = new SmtpClient();
                //синтаксис using тут автоматически освобождает ресурсы после использования объекта. Когда ты создаёшь объект smtp, он открывает соединение с сервером(TCP-сокет, шифрование и т.д.).
                // После завершения блока using (или при выходе из метода) вызывается Dispose(), который закрывает соединение и освобождает ресурсы.
                // Без using, то соединение с почтовым сервером может остаться "висящим". через некоторое время ты бы получил ошибки вроде: "Too many connections" или "Socket already in use".
                // Поэтому using — обязателен для таких классов, которые используют сетевые ресурсы или файлы.

                await smtp.ConnectAsync("smtp.gmail.com", 587, SecureSocketOptions.StartTls);
                // Outlook и Gmail, это разные почтовые провайдеры. smtp.office365.com - это SMTP сервер для Outlook
                await smtp.AuthenticateAsync("justrolick@gmail.com", "vmursejqigderjeu");  // Аутентификация 
                await smtp.SendAsync(message);    // Отправляем письмо
                await smtp.DisconnectAsync(true); // Отключаемся

                Console.WriteLine("Код отправлен на почту. Метод SendCodeByEmail");
                _logger.LogInformation("Код отправлен на почту. Метод SendCodeByEmail");

                return true;
            }
            catch(Exception ex) 
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
                _logger.LogError($"Ошибка: {ex.Message}");
                return false; 
            }
        }

        // 3. Проверка кода
        public async Task<bool> IsCodeValid(string userEmail, string userInputCode)
        {
            Console.WriteLine(" Метод IsCodeValid вызван!");
            _logger.LogInformation(" Метод IsCodeValid вызван!");

            // 1. Пытаемся получить код из кэша по email пользователя 
            // 2. Если код найден И он совпадает с введённым → возвращаем true
            bool codeExists = await Task.Run(() => _cache.TryGetValue(userEmail, out string cachedCode) && cachedCode == userInputCode); // Ищет в кэше запись по ключу userEmail.

            if (codeExists == true)
            {
                Console.WriteLine("Код совпадает. Метод IsCodeValid");
                _logger.LogInformation("Код совпадает. Метод IsCodeValid");

                return true;
            }
            else
            {
                Console.WriteLine("Код не найден, или не совпадает. Метод IsCodeValid");
                _logger.LogError("Код не найден, или не совпадает. Метод IsCodeValid");
                return false;
            }
        }
    }
}

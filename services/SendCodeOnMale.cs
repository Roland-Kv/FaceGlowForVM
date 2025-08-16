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

        ILogger<SendCodeOnMale> _logger;
        public SendCodeOnMale(IMemoryCache cache, ILogger<SendCodeOnMale> logger)
        {
            _cache = cache;
            _logger = logger;
        }

        // 1. Генерация кода + сохранение в кэш
        public async Task<string> GenerateAndCacheCode(string userEmail)
        {
            string code = new Random().Next(100000, 999999).ToString();  // можно сделать другую строку генерации кода, более надежную. 
            await Task.Run(() => _cache.Set(userEmail, code, _codeExpiry)); // делает запись в кэш по ключу userEmail. Ключом  доступа к значению code выступает userEmail
            return code;
        }

        // 2. Отправка кода на почту (вызывается после GenerateAndCacheCode)  /// Вроде включил двухфакторную аутентификацию и вот какой то код он мне дал AEBU6-LS69S-L8JSF-X6E3T-GAHF6
        public async Task<bool> SendCodeByEmail(string userEmail, string code)   
        {
            try 
            {
                MimeMessage message = new MimeMessage();

                message.From.Add(new MailboxAddress("FaceApp2", "justrolick@outlook.com"));
                message.To.Add(new MailboxAddress("User", userEmail));
                message.Subject = "Код восстановления";
                message.Body = new TextPart(TextFormat.Plain) {Text = $"ваш код {code}"};

                using SmtpClient smtp = new SmtpClient();        ////////////////////////////////////еще раз прочитай зачем юзинг, и что за ресурсы? Подробнее, и зачем трай кетч тут
                await smtp.ConnectAsync("smtp.office365.com", 587, SecureSocketOptions.StartTls);  // Подключаемся к Gmail с шифрованием
                await smtp.AuthenticateAsync("justrolick@outlook.com", "aqqgkecjhcrvvxqv");  // Аутентификация 
                await smtp.SendAsync(message);    // Отправляем письмо
                await smtp.DisconnectAsync(true); // Отключаемся

                return true;

            }
            catch(Exception ex) 
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
                return false; 
            }
            

           /* using var smtp = new SmtpClient("smtp.gmail.com", 587)  // а это стандартный порт и почта, при использовании gmail(для других почт своё)
            {
                EnableSsl = true, // Шифрование
                Credentials = new NetworkCredential(userName: "justrolick@gmail.com", password: "vfvdijbesvarxbcyvfvd"),  // MyFirstAppPassword3333 vfvd ijbe svar xbcy vfvd 
                // а это с какой почты будем отправлять на почту пользователю, обяз.
                // Нужен хотя бы один реальный ящик-отправитель (Gmail/Yandex/корпоративный). Это как "плата" за отправку писем через SMTP.
                // обычно корпоративная почта юзается. Щас пока заюзаем обычную, но тогда это в спам может попадать. 
                // ну или Временные/одноразовые ящики Mailtrap(для тестов) — не требует реального ящика, но письма никуда не уходят.
                // одноразовый ящик вроде Temp-Mail только для получения писем. 
                // Cделай вообще здесь безопасное хранение пароля с пом переменной окружения
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false  // Важно!
            };

            var message = new MailMessage(from: "justrolick@gmail.com", to: userEmail, subject: "Код восстановления", body: $"Ваш код: {code}");  //from: Environment.GetEnvironmentVariable("SMTP_USER")

            await smtp.SendMailAsync(message);
            return true;*/

            /*try //Письма будут отправляться, если: Аккаунт Gmail разрешает доступ(проверьте настройки безопасности).
            {
               
            }
            catch
            {
                return false; // Ошибка отправки
            }*/

        }

        // 3. Проверка кода
        public async Task<bool> IsCodeValid(string userEmail, string userInputCode)
        {
            // 1. Пытаемся получить код из кэша по email пользователя 
            // 2. Если код найден И он совпадает с введённым → возвращаем true
            bool codeExists = await Task.Run(() => _cache.TryGetValue(userEmail, out string cachedCode) && cachedCode == userInputCode); // Ищет в кэше запись по ключу userEmail.

            if (codeExists == true)
            {
                return true;
            }
            else
            {
                return false;
            }
        }
    }
}

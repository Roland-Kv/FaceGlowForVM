using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;


// ты помогай мне становиться программистом, но не подсказывай всё мне, не делай за меня работу, если я что то не знаю, то тогда спрошу. А пока ты меня просто наводящими утверждениями как либо веди к написанию проекта понял?
// Вот смотри, мой код, на комменты не обращай внимания
namespace FaceApp2.services
{
    // JWT (JSON Web Token)— это структурированный токен с данными внутри, отличается от просто рандомной строки тем, что имеет строгий формат из 3 частей
    // Header.Payload.Signature, и он содержит данные внутри, а строка нет. И проверка валидности с jwt через подпись, и не надо токен в бд хранить, как если это
    // обычная строка. Т.е. сервер может проверять токен без запроса в БД (если используется подпись, а не хранимая в базе запись)
    // Использовать рандомные строки надо когда дноразовые токены(сброс пароля, подтверждение email), ну или когда сессии. Если вам нужно "просто какой-то токен"
    // (например, для API-ключа) — рандомной строки достаточно. Если нужна аутентификация с данными — JWT
    // Рандомная строка: Ключи Stripe(sk_test_51abc123...). Ссылка для сброса пароля(/reset-password? token = 3xampleR4nd0mStr1ng).

    public class GenerateJWTtokenService
    {
        private readonly IConfiguration _configuration;

        public GenerateJWTtokenService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string GenerateToken(string userId, string email, List<string> roles)  // Основной метод генерации токена
        {
            // 1. Создаем claims (утверждения) о пользователе
            // Claim (утверждение) — это пара "тип-значение", которая описывает какие-либо свойства пользователя (например, имя, email, роль и т. д.).
            // Можно сделать свой класс, но стандартный Claim дает Готовую интеграцию с ASP.NET Core.
            // Если твой API обменивается токенами с внешними системами (Google, Azure AD), они будут ожидать стандартные Claim
            // Совместим с протоколами аутентификации (OAuth 2.0, OpenID Connect), где данные передаются как claims.
            // это два основных протокола, которые используются для аутентификации и авторизации в современных веб-приложениях и API.
            // OAuth 2.0 — Протокол авторизации Основная задача: Дать приложению доступ к данным пользователя без передачи пароля. только авторизация (доступ к API).
            // OAuth 2.0 не стандартизирует формат данных о пользователе, поэтому Claims здесь могут быть в любом виде (обычно в JWT или ответе API).
            // OpenID Connect(OIDC) — Надстройка над OAuth 2.0 Основная задача: Добавить к OAuth 2.0 аутентификацию(подтверждение личности пользователя).
            // OpenID Connect(OIDC) = OAuth 2.0 + аутентификация(возвращает Claims).
            var claims = new List<Claim>  
            {
                new Claim(ClaimTypes.NameIdentifier, userId), // Уникальный ID пользователя
                new Claim(ClaimTypes.Email, email),           // Email
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()) // Уникальный ID токена
            };

            // Добавляем роли в claims // роили в листе а не в стринге, так как это поддерживает несколько ролей у одного пользователя(мб не только user) 
            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            // 2. Получаем секретный ключ из конфигурации, но он не зашифрован. он просто есть добавь шифрование
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:SecretKey"]));
            if(string.IsNullOrEmpty(_configuration["Jwt:SecretKey"]))
            {
                //_logger.LogWarning("JWT Secret Key is missing. Using default dev key.");
                //return GenerateDevToken(); // Например, токен с фиксированным ключом но только для дев
                // в проде должна быть ошибка в таком случае. А на деве пока достаточно логировать
                throw new InvalidOperationException("JWT Secret Key is not configured.");
            }
            
            // 3. Создаем учетные данные для подписи
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256Signature);
            // Подпись ≠ Шифрование: Алгоритм HmacSha256Signature создает подпись, но не шифрует данные токена (JWT остается читаемым)
            // Где ключ? Если SecretKey лежит в appsettings.json — убедись, что файл исключен из Git
            // Случайная строка длиной минимум 32 символа (для алгоритма HS256).

            // 4. Настраиваем параметры токена
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.Now.AddHours(1), // Срок действия - 1 час
                SigningCredentials = creds,
                Issuer = _configuration["Jwt:Issuer"],    // Уникальное имя твоего сервиса (обычно URL или название приложения). "FaceYogaAppBackend" или "https://your-app.com"
                Audience = _configuration["Jwt:Audience"] // Если фронтенд встроен в бэкенд (MVC/Razor Pages): "Audience": "localhost"=))
            };

            // 5. Генерируем токен
            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);

            // 6. Возвращаем токен в виде строки
            return tokenHandler.WriteToken(token);
        }

        //Microsoft.AspNetCore.Authentication.JwtBearer и System.IdentityModel.Tokens.Jwt. Первый пакет от второго зависит.
        //JwtBearer не сможет десериализовать и проверить JWT без собрата

        // Класс SymmetricSecurityKey является частью библиотеки Microsoft.IdentityModel Это класс, который представляет симметричный ключ безопасности, используемый для:
        // Подписи(signing) и проверки подписи(верификации) токенов(например, JWT). Шифрования и дешифрования данных.
        // Симметричный ключ - один и тот же ключ используется для создания подписи и шифрования, и для проверки и дешифрования (асимметричный - пара: приватный и публичный ключи).
        // Симметричный часто для монолита, а ассиметричный(два разных ключа для подписи и проверки)

        // Класс SigningCredentials в .NET (нейм спейс Microsoft.IdentityModel.Tokens) используется для создания подписанных учетных данных,
        // которые применяются при генерации и проверке токенов. Используется для подписи (например, SymmetricSecurityKey или RsaSecurityKey).

    }
}







// ты помогай мне становиться программистом, но не подсказывай всё мне, не делай за меня работу, если я что то не знаю, то тогда спрошу. А пока ты меня просто наводящими утверждениями как либо веди к написанию проекта понял?
//Вот смотри, мой код, на комменты не обращай внимания. этот метод возвращает токен. Но не совсем понимаю откуда этот сервис должен вызываться. У меня уже есть пару сервисов касательно аутентификации, но там проверяется при входе в аккаунт наличие в бд логина и пароля, и всё. А еще есть сервис по смене пароля, который ищет в бд указанный логин, и отправляет на эту почту код, и пользователь его вводит в форму, и если он совпал, пароль меняется на новоуказанный. Короче. Смена пароля это потом, пока надо поженить этот сервис генерации jwt, с сервисом аутентификации(то что выше сказал, где проверяется при входе в аккаунт наличие в бд логина и пароля) Давай подумаем как это сделать. И просто ответь, для сброса пароля и установки нового тоже jwt юзать? Ответь на всё достаточно кратко
// Храни ключ в Environment Variables или Secrets Manager (не в appsettings.json). appsettings.json — только для нечувствительных данных (например, Issuer, Audience). 
// Секретный ключ (SecretKey) — никогда в appsettings.json (даже если он закомментирован).
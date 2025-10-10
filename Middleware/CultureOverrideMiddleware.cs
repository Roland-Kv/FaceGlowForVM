using FaceApp2.Models;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Threading;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;
using FaceApp2.Sources; // если у тебя UserPreferences лежит тут

namespace FaceApp2.Middleware
{
    // использование кастомного Middleware, это по сути переподключение глобальной локализации. 
    // Кастомный middleware не записывает язык в куки, а временно переопределяет глобальную локализацию для текущего запроса
    public class CultureOverrideMiddleware
    {
        private readonly RequestDelegate _next;

        public CultureOverrideMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Применяем только к определённому пути
            if (context.Request.Path.Value?.Contains("Settings", StringComparison.OrdinalIgnoreCase) == true)
            {
                string json = null;

                // 1. Сначала проверяем QueryString
                if (context.Request.Query.ContainsKey("userPreferencesData"))
                {
                    json = context.Request.Query["userPreferencesData"].FirstOrDefault();
                }
                // 2. Если запрос POST и тело — форма, читаем Form
                else if (context.Request.HasFormContentType && context.Request.Form.ContainsKey("userPreferencesData"))
                {
                    json = context.Request.Form["userPreferencesData"].FirstOrDefault();
                }

                if (!string.IsNullOrWhiteSpace(json))
                {
                    try
                    {
                        var prefs = JsonConvert.DeserializeObject<UserPreferences>(json);
                        if (!string.IsNullOrEmpty(prefs?.Language))
                        {
                            var culture = new CultureInfo(prefs.Language);

                            CultureInfo.CurrentCulture = culture;
                            CultureInfo.CurrentUICulture = culture;
                            Thread.CurrentThread.CurrentCulture = culture;
                            Thread.CurrentThread.CurrentUICulture = culture;

                            context.Features.Set<IRequestCultureFeature>(
                                new RequestCultureFeature(new RequestCulture(culture), new CookieRequestCultureProvider())
                            );
                        }
                    }
                    catch
                    {
                        // Игнорируем, если JSON некорректный
                    }
                }
            }

            await _next(context);
        }
    }
}

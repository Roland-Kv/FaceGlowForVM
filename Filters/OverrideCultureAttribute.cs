using FaceApp2.Models;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc.Filters;
using Newtonsoft.Json;
using System.Globalization;

namespace FaceApp2.Filters
{
    // Вот полностью готовый фильтр OverrideCultureAttribute, который переопределяет культуру запроса до рендеринга View — чтобы Razor успел подхватить правильный язык:
    public class OverrideCultureAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            // Тут переменные data и json одновременно и создаются и в них присваивается значение. Синт сахар. В data приходит объект, и чекается на наличие ключа, а потом его в json, если это стринг.
            // TryGetValue проверяет наличие ключа в словаре, но не проверяет значение на null/пустоту, поэтому && !string.IsNullOrWhiteSpace(json)). А так яв-ся ли json строкой можно проверить через if.
            if (context.ActionArguments.TryGetValue("userPreferencesData", out object data) && data is string json && !string.IsNullOrWhiteSpace(json))
            {
                var userPrefs = Newtonsoft.Json.JsonConvert.DeserializeObject<UserPreferences>(json);

                // здесь мы устанавливаем культуру. Была БЫ нужна сессия, если бы каждый раз пришлось бы обращаться в БД за языком. 
                // Так как производительность иначе страдает. Но у нас язык передается в модели с пом json строки, поэтому сессию не надо. 
                if (!string.IsNullOrEmpty(userPrefs?.Language))
                {
                    // Полностью переопределяем культуру для этого запроса. Нам надо игнорировать куки и RequestLocalizationMiddleware для этого конкретного действия и использовать только язык из модели.

                    var culture = new CultureInfo(userPrefs.Language);
                    CultureInfo.CurrentCulture = culture;
                    CultureInfo.CurrentUICulture = culture;
                    Thread.CurrentThread.CurrentCulture = culture;
                    Thread.CurrentThread.CurrentUICulture = culture;

                    // эти строки устанавливают культуру только для текущего потока (Thread). Действует только на текущий HTTP-запрос. Не влияет на другие потоки или будущие запросы.
                    // Изменения теряются после завершения запроса в отличие от установки DefaultThreadCurrentCulture, которая сохраняется для всех будущих потоков.

                    context.HttpContext.Features.Set<IRequestCultureFeature>(
                        new RequestCultureFeature(new RequestCulture(culture), new CookieRequestCultureProvider())
                    );

                    Console.WriteLine("OverrideCultureAttribute executed!");
                    Console.WriteLine($"Culture set to: {userPrefs.Language}");
                }
            }
            

            base.OnActionExecuting(context);
        }
    } 
}


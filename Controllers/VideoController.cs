using CsvHelper;
using CsvHelper.Configuration;
using FaceApp2.Models;
using FaceApp2.services;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Memory; 
using Microsoft.VisualBasic;
using Newtonsoft.Json;
using Npgsql;
using OfficeOpenXml;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.Metrics;
using System.Formats.Asn1;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Threading.Tasks;
using static System.Net.WebRequestMethods;

//using System.IO.Pipes;        // ВСЕГДА ПОМНИ ЧТО ПРОГА МОЖЕТ ПРОСТО НЕ ИМЕТЬ ПРАВО НА ЧТЕНИЕ, ИЛИ ЗАПИСЬ. ТАК ЧТО ЭТУ ТЕМУ ПРОВЕРЯЙ.

namespace FaceApp2.Controllers
{
    //public string url11 = "https://drive.google.com/uc?export=download&id=1DG5ouA_bykuoCbTqOpRoBfYnurVFTj7x"; // мурад
    //public string url12 = "https://drive.google.com/uc?export=download&id=1GV4LLVHKcnbZ0ezdHB3dzKOfTAysoEHU"; // кама
    //public string url13 = "https://drive.google.com/file/d/1j1IoOkgWZJHXK01ScrJ22zMJKqZH6TcX/view?usp=drive_link"; // стетхым

    public class VideoController : Controller
    {
        private readonly AccountService _accountService;
        private readonly ILogger<VideoController> _logger;
        private readonly VideoService _videoService;

        public List<string> urls = new List<string>();
        public List<string> videoPaths = new List<string>();

        //Если приложение перезапускается(например, из-за изменения кода или перезагрузки сервера),
        //статическая переменная сбрасывается в исходное значение.Так как сбрасывается всё в оперативной памяти


        public string url = "https://drive.google.com/uc?export=download&id=1DG5ouA_bykuoCbTqOpRoBfYnurVFTj7x";
        public string url2 = "https://drive.google.com/uc?export=download&id=1GV4LLVHKcnbZ0ezdHB3dzKOfTAysoEHU";
        public string url3 = "https://drive.google.com/file/d/1j1IoOkgWZJHXK01ScrJ22zMJKqZH6TcX/view?usp=drive_link";

        public VideoController(ILogger<VideoController> logger, AccountService accountService, VideoService videoService)
        {
            this._logger = logger;
            this._accountService = accountService;
            this._videoService = videoService;

        }

        public async Task<IActionResult> DownloadVideo()  // ОСТАВИТЬ ТУТ
        {
            if (!Directory.Exists(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "MyVideos")))
            {
                Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "MyVideos"));
            }

            int counter = 0;
            int deleteEveryThing = 0;

            try
            {
                string videoDirectory = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "MyVideos");
                bool NotEmpty = Directory.EnumerateFiles(videoDirectory).Any(); // проверяем есть ли что в папке

                if(NotEmpty == false) // если в папке пусто, то скачиваем
                {
                    urls = _videoService.GetStringLink();

                    foreach (var thisurl in urls)
                    {
                        string filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "MyVideos", $"video{counter}.mp4"); //

                        using (var client = new HttpClient())  // а почему именно это? Почему не другой метод по скачиванию?
                        {
                            var stream = await client.GetStreamAsync(thisurl);

                            using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write))
                            {
                                await stream.CopyToAsync(fileStream);
                            }
                        }

                        counter++;
                    }
                }
                else if(deleteEveryThing == 5)   ///////////КККККККККККНОПКУ УДАЛЕНИЯ ИЗ ЭТОГО КОДА СДЕЛАЙ
                {

                    string[] files = Directory.GetFiles(videoDirectory); // Получаем все файлы в директории

                    foreach (var file in files) // Проходим по каждому файлу
                    {
                        if (System.IO.File.Exists(file)) // Проверяем, существует ли файл
                        {
                            System.IO.File.Delete(file); // Удаляем файл
                        }// используем System.IO.File.Delete, так как иначе взяв просто File.Delete, компилятор путает его 
                         // с методом ControllerBase.File и не работает. Поэтому надо полное имя класса System.IO.File.Delete
                    }

                    return Content("Все файлы удалены");
                }

                //ViewData["VideoPaths"] = videoPaths;
                //return  View("~/Views/Videos.cshtml"); // Перенаправляем на представление
                return View("~/Views/Exercises/MyIndex.cshtml"); // Перенаправляем на представление

            }
            catch (Exception ex)
            {
                return Content(ex.Message);
            }
        }

        //КНОПКИ НА ГЛАВНОЙ
        public async Task<IActionResult> OnVideos()          // ОСТАВИТЬ ТУТ
        {
            Console.WriteLine("Метод OnVideos вызван");
            _logger.LogInformation("Метод OnVideos вызван");

            int counter = 0;

            try
            {
                foreach (var thisurl in urls)
                {
                    // это для того чтобы при каждом обновлении страницы видео не кэшировалось браузером. 
                    // Когда у тебя в <video> или <source> стоит прямой URL на файл (например /MyVideos/video1.mp4), браузер скачивает этот файл и кэширует его для ускорения загрузок.
                    //Если файл на сервере меняется, но URL остаётся тот же, браузер может показать старую(кэшированную) версию. А когда есть id, браузер считает это новым URL и скачивает свежую версию.
                    var version = Guid.NewGuid(); // 👈 cache-busting. Долго я с этим мучался, но проблему решил. 
                    videoPaths.Add($"/MyVideos/video{counter}.mp4?v={version}");
                    counter++;
                }

                var clientIdClaim = User.FindFirst("ClientId");
                if (clientIdClaim == null || !Guid.TryParse(clientIdClaim.Value, out Guid clientId))
                {
                    Console.WriteLine("Id не найден или неверный. Метод LoginAsModerator");
                    _logger.LogInformation("Id не найден или неверный. Метод LoginAsModerator");
                    return RedirectToAction("Authentication", "Account");
                }

                // Так лучше или это антипатерн???
                //Client client = await _accountService.GetClientByIdAsync(clientId);
                UserPreferences userPreferences = await _accountService.GetUserPreferencesByClientIdAsync(clientId);
                //ContainerForModels container = await _accountService.GetContainerForModelsAsync(clientId);

                DaysViewModel daysViewModel = new DaysViewModel
                {
                    //ContainerForModels = container,
                    UserPreferences = userPreferences,
                    VideoPaths = videoPaths
                };

                //ViewData["VideoPaths"] = videoPaths;              // а почему мы видео передаем через ViewData, а не через модель?
                return View("~/Views/Exercises/Days.cshtml", daysViewModel);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка в методе OnVideos");
                _logger.LogError(ex, "Ошибка в методе OnVideos");
                return RedirectToAction("LogIn", "Account");
            }
        }


        //ASP.NET Core автоматически связывает данные из формы с моделью.Это называется модельным связыванием(Model Binding).
        // ASP.NET Core видит, что метод ProfileCreate принимает параметр типа Client, и автоматически создает объект Client,
        // заполняя его свойства (FirstName, LastName, Pasword, Age) значениями из формы.
        // Client client = new Client();



        // Это действие будет возвращать ЧАСТИЧНОЕ ПРЕДСТАВЛЕНИЕ для упражнений дня
        [HttpGet] // Важно: это GET-запрос, так как JS отправляет GET
        public IActionResult GetExercisesForDay(int dayId) //$"{videoIndex}_name"  ////////////////////ПОЧЕМУ ОН НЕ АСИНГ
        {
            Console.WriteLine("Метод GetExercisesForDay вызван");
            _logger.LogInformation("Метод GetExercisesForDay вызван");

            try
            {
                // 1. Получаем список упражнений для выбранного дня (пока что тестовые данные)
                var exercises = _videoService.ExercisesForDayServise(dayId);

                // 2. Создаем ViewModel, которую передадим в частичное представление
                var model = new ExerciseModelsSessionViewModel
                {
                    DayId = dayId,
                    Exercises = exercises
                };

                // 3. Важно: возвращаем PartialView!
                // Указываем имя вашего частичного представления: "_VideosExerciseSessionPartial"
                // Если _VideosExerciseSessionPartial.cshtml находится в Views/Shared/, то просто "_VideosExerciseSessionPartial"
                // Если оно находится в Views/Video/, то тоже "_VideosExerciseSessionPartial"
                //return PartialView("VideosExerciseSessionPartial", model);
                return PartialView("~/Views/Exercises/VideosExerciseSessionPartial.cshtml", model);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при получении упражнений для дня с Id {dayId}. Метод GetExercisesForDay");
                _logger.LogError(ex, $"Ошибка при получении упражнений для дня с Id {dayId}. Метод GetExercisesForDay");
                return RedirectToAction("LogIn", "Account");
            }
        }
    }

}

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
   
    public class VideoController : Controller
    {
        private readonly AccountService _accountService;
        private readonly ILogger<VideoController> _logger;
        private readonly VideoService _videoService;

        public List<string> urls = new List<string>();
        public List<string> videoPaths = new List<string>();

        //Если приложение перезапускается(например, из-за изменения кода или перезагрузки сервера),
        //статическая переменная сбрасывается в исходное значение.Так как сбрасывается всё в оперативной памяти

        //public string url = "https://drive.google.com/uc?export=download&id=1GV4LLVHKcnbZ0ezdHB3dzKOfTAysoEHU";
        //public string url2 = "https://drive.google.com/uc?export=download&id=15EMbHhn3F4xIu_1x2JwbAfTKEjTk7OfS";
        //public string url3 = "https://drive.google.com/uc?export=download&id=1DG5ouA_bykuoCbTqOpRoBfYnurVFTj7x";

        public VideoController(ILogger<VideoController> logger, AccountService accountService, VideoService videoService)
        {
            this._logger = logger;
            this._accountService = accountService;
            this._videoService = videoService;


            
            // urls.Add(url);
            // urls.Add(url2);
            // urls.Add(url3);
        }

        public async Task<IActionResult> DownloadVideo()  // ОСТАВИТЬ ТУТ
        {
            urls = await _videoService.GetVideos();

            if (!Directory.Exists(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "MyVideos")))
            {
                Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "MyVideos"));
            }

            int counter = 1;
            int deleteEveryThing = 4;

            try
            {
                string videoDirectory = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "MyVideos");
                bool NotEmpty = Directory.EnumerateFiles(videoDirectory).Any(); // проверяем есть ли что в папке

                if(NotEmpty == false) // если в папке пусто, то скачиваем
                {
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

                        //videoPaths.Add($"/MyVideos/video{counter}.mp4");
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
            int counter = 1;
            foreach (var thisurl in urls)
            {
                videoPaths.Add($"/MyVideos/video{counter}.mp4");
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
            //UserPreferences userPreferences = await _accountService.GetUserPreferencesByClientIdAsync(clientId); 
            ContainerForModels container = await _accountService.GetContainerForModelsAsync(clientId);

            DaysViewModel daysViewModel = new DaysViewModel
            {
                ContainerForModels = container,
                //UserPreferences = userPreferences,
                VideoPaths = videoPaths
            };

            //ViewData["VideoPaths"] = videoPaths;              // а почему мы видео передаем через ViewData, а не через модель?
            return View("~/Views/Exercises/Days.cshtml", daysViewModel);
        }


        //ASP.NET Core автоматически связывает данные из формы с моделью.Это называется модельным связыванием(Model Binding).
        // ASP.NET Core видит, что метод ProfileCreate принимает параметр типа Client, и автоматически создает объект Client,
        // заполняя его свойства (FirstName, LastName, Pasword, Age) значениями из формы.
        // Client client = new Client();

        // Пока что не внедряем сервисы, а создадим тестовые данные
        // В реальном приложении здесь будет IExerciseService, который получает данные из БД.
        private List<ExerciseModel> GetTestExercisesForDay(int dayId)   // он асинхронный должен быть? 
        {
            var exercises = new List<ExerciseModel>();
            if (dayId == 1)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 2)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 3)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 4)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 5)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 6)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 7)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 8)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 9)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 10)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 11)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 12)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 13)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 14)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 15)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 16)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 17)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 18)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 19)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 20)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 21)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 22)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 23)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 24)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 25)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 26)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 27)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 28)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 29)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            else if (dayId == 30)
            {
                exercises.Add(new ExerciseModel { Id = 1, Name = "Массаж лба (10 повторений)", Description = "Начните с легкого массажа лба круговыми движениями.", VideoURL = $"/MyVideos/video{1}.mp4", DurationSeconds = 30 });
                exercises.Add(new ExerciseModel { Id = 2, Name = "Оживляющий массаж лица (10 повторений)", Description = "Проработайте все зоны лица, уделяя внимание скулам.", VideoURL = $"/MyVideos/video{2}.mp4", DurationSeconds = 45 });
                exercises.Add(new ExerciseModel { Id = 3, Name = "Лифтинг подбородка и челюсти (10 повторений)", Description = "Движения снизу вверх по линии челюсти.", VideoURL = $"/MyVideos/video{3}.mp4", DurationSeconds = 60 });
            }
            return exercises;
        }

        // Это действие будет возвращать ЧАСТИЧНОЕ ПРЕДСТАВЛЕНИЕ для упражнений дня
        [HttpGet] // Важно: это GET-запрос, так как JS отправляет GET
        public IActionResult GetExercisesForDay(int dayId, string theme)
        {
            // 1. Получаем список упражнений для выбранного дня (пока что тестовые данные)
            var exercises = GetTestExercisesForDay(dayId);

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

    }


}

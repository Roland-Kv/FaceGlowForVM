using FaceApp2.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace FaceApp2.services
{
    public class DownLoadVideosFrom  // CЮДА ПЕРЕНЕСТИ ВСЮ ЛОГИКУ ПО СКАЧИВАНИЮ ВИДЕО, А В ВИДЕО КОНТРОЛЛЕРЕ ОСТАВИТЬ ТОЛЬКО ВЫЗОВ ЭТОГО СЕРВИСА И ДРУГУЮ ЛОГИКУ
    {
        public List<string> urls = new List<string>();
        public List<string> videoPaths = new List<string>();

        //Если приложение перезапускается(например, из-за изменения кода или перезагрузки сервера),
        //статическая переменная сбрасывается в исходное значение.Так как сбрасывается всё в оперативной памяти

        public string url = "https://drive.google.com/uc?export=download&id=1GV4LLVHKcnbZ0ezdHB3dzKOfTAysoEHU";
        public string url2 = "https://drive.google.com/uc?export=download&id=15EMbHhn3F4xIu_1x2JwbAfTKEjTk7OfS";
        public string url3 = "https://drive.google.com/uc?export=download&id=1DG5ouA_bykuoCbTqOpRoBfYnurVFTj7x";

        private readonly ILogger<DownLoadVideosFrom> _logger;
        public DownLoadVideosFrom(ILogger<DownLoadVideosFrom> logger)
        {
            _logger = logger;

            urls.Add(url);
            urls.Add(url2);
            urls.Add(url3);
        }

        public async Task<bool>DownloadVideo()  // ОСТАВИТЬ ТУТ
        {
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

                if (NotEmpty == false) // если в папке пусто, то скачиваем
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
                else if (deleteEveryThing == 5)   ///////////КККККККККККНОПКУ УДАЛЕНИЯ ИЗ ЭТОГО КОДА СДЕЛАЙ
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
                    return false;
                    //return Content("Все файлы удалены");
                }

                //ViewData["VideoPaths"] = videoPaths;
                //return  View("~/Views/Videos.cshtml"); // Перенаправляем на представление
                //return View("~/Views/Exercises/MyIndex.cshtml"); // Перенаправляем на представление
                return true; 
            }
            catch (Exception ex)
            {
                //return Content(ex.Message);
                Console.WriteLine(ex.StackTrace);
                return false;
            }
        }

    }
}

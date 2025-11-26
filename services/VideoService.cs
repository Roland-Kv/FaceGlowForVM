using FaceApp2.Models;
using Microsoft.Extensions.Options;
using Npgsql;
using System;

namespace FaceApp2.services
{
    public class VideoService
    {
        private readonly VideoLinksSettingServise _settings;
        private readonly ILogger<VideoService> _logger;

        public VideoService(IOptions<VideoLinksSettingServise> settings, ILogger<VideoService> logger)
        {
            _settings = settings.Value;
            _logger = logger;
        }

        /// <summary>
        /// Получить ссылку на видео по имени
        /// </summary>
        public async Task<string> GetUrlVideo(string name)
        {
            Console.WriteLine($"Метод GetUrlVideo вызван!");
            _logger.LogInformation($"Метод GetUrlVideo вызван!");

            try
            {
                if (_settings.Videos.TryGetValue(name, out string url))
                {
                    Console.WriteLine($"Видео найдено: {name} = {url} Метод GetUrlVideo");
                    _logger.LogInformation($"Видео найдено: {name} = {url} Метод GetUrlVideo");
                    return url;
                }
                Console.WriteLine($"Видео '{name}' не найдено. Метод GetUrlVideo");
                _logger.LogWarning($"Видео '{name}' не найдено. Метод GetUrlVideo");
                return null;

            }
            catch(Exception ex) 
            {
                _logger.LogError("Что то пошло не так. Метод GetUrlVideo", ex.ToString());
                Console.WriteLine("Что то пошло не так. Метод GetUrlVideo" + ex.ToString());
                return null;

            }
        }

        public async Task<List<string>> GetVideos()
        {
            Console.WriteLine($"Метод GetVideos вызван!");
            _logger.LogInformation($"Метод GetVideos вызван!");
            try
            {
                List<string> videoPaths = new List<string>();
                //videoPaths.Add(GetUrlVideo("link1").ToString());
                string a = await GetUrlVideo("link2");
                string b = await GetUrlVideo("link2");
                //string v = await GetUrlVideo("link2");

                videoPaths.Add(a);
                videoPaths.Add(b);
                //videoPaths.Add(v);

                return videoPaths;

            }
            catch (Exception ex)
            {
                _logger.LogError("Что то пошло не так", ex.ToString());
                Console.WriteLine("Что то пошло не так" + ex.ToString());
                return null;

            }
        }
    }
}

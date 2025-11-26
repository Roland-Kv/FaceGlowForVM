using FaceApp2.wwwroot;
using Microsoft.Extensions.Options;

namespace FaceApp2.services
{
    public class VideoLinksSettingServise
    {

        public Dictionary<string, string> Videos { get; set; } = new Dictionary<string, string>(); // потому, что много ссылок, а не одна как в MyDatabaseService
    }
}

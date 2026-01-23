using Microsoft.Extensions.Configuration;

namespace FrightVision
{
    public class AppSettings
    {
        protected IConfigurationRoot _root;

        public IConfigurationSection Config => _root.GetSection("Config");

        public IConfigurationSection Logging => _root.GetSection("Logging");

        public void Reload()
        {
            _root.Reload();
        }

        public AppSettings(string path = "appsettings.json")
        {
            _root = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile(path, optional: true, reloadOnChange: true)
                .Build();
        }
    }
}

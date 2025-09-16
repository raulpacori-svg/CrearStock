using Microsoft.Extensions.Configuration;
using System.IO;

namespace StockEcommerceCasi.Config
{
    public static class DatabaseConfig
    {
        private static IConfiguration _configuration;

        static DatabaseConfig()
        {
            _configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();
        }

        public static string ConnectionString => _configuration.GetConnectionString("DefaultConnection");
    }
}



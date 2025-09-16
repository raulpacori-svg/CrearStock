using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using StockEcommerceCasi.Services;
using StockEcommerceCasi.Config;
using System;
using System.IO;
using System.Threading.Tasks;

// Configuración
var configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .Build();

// Obtiene la cadena de conexión
string connectionString = configuration.GetConnectionString("DefaultConnection");

// Se abre la conexión dentro de un using (se cerrará al salir de este bloque)
using (var conn = new SqlConnection(connectionString))
{
    await conn.OpenAsync();

    var logger = new LoggerService(conn);
    var apiClient = new ApiClient(configuration);
    var updater = new StockUpdater(conn, logger, apiClient);

    try
    {
        Console.WriteLine("🔄 Iniciando actualización de stock...");
        await updater.ProcessStockUpdatesAsync();
        Console.WriteLine("✅ Proceso finalizado.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Error: {ex.Message}");
        if (ex.InnerException != null)
        {
            Console.WriteLine($"Detalles: {ex.InnerException.Message}");
        }
    }
    finally
    {
        // Espera 5 segundos antes de cerrar la consola
        Console.WriteLine("⏳ Cerrando en 5 segundos...");
        await Task.Delay(5000);
    }
    
    // Cierra la aplicación
    Environment.Exit(0);
}

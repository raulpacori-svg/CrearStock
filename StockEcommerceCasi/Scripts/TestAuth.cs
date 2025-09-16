using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace TestAuthScript
{
    class Program
{
    static async Task Main()
    {
        try
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            var baseUrl = configuration["ApiSettings:BaseUrl"];
            var authEndpoint = configuration["ApiSettings:AuthEndpoint"];
            var username = configuration["ApiSettings:Credentials:Username"];
            
            Console.WriteLine("🔐 Probando autenticación...");
            Console.WriteLine($"URL: {baseUrl}{authEndpoint}");
            Console.WriteLine($"Usuario: {username}");

            using var httpClient = new HttpClient { BaseAddress = new Uri(baseUrl) };
            httpClient.DefaultRequestHeaders.Accept.Clear();
            httpClient.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));

            var credentials = new
            {
                username,
                password = configuration["ApiSettings:Credentials:Password"]
            };

            var content = new StringContent(
                JsonSerializer.Serialize(credentials),
                Encoding.UTF8,
                "application/json");

            Console.WriteLine("\nEnviando solicitud de autenticación...");
            var response = await httpClient.PostAsync(authEndpoint, content);
            var responseContent = await response.Content.ReadAsStringAsync();

            Console.WriteLine("\nRespuesta:");
            Console.WriteLine($"Status: {response.StatusCode}");
            Console.WriteLine($"Contenido: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                using var doc = JsonDocument.Parse(responseContent);
                if (doc.RootElement.TryGetProperty("data", out var data) && 
                    data.TryGetProperty("access_token", out var token))
                {
                    Console.WriteLine("\n✅ Token obtenido exitosamente");
                    Console.WriteLine($"Token: {token}");
                    return;
                }
            }
            
            Console.WriteLine("\n❌ Error en la autenticación");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n❌ Error: {ex.Message}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"Detalles: {ex.InnerException.Message}");
            }
        }
        
        Console.WriteLine("\nPresione cualquier tecla para salir...");
        Console.ReadKey();
    }
}
}

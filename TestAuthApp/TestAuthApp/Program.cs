using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

Console.OutputEncoding = Encoding.UTF8;

var config = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .Build();

var baseUrl = config["ApiSettings:BaseUrl"];
var authEndpoint = config["ApiSettings:AuthEndpoint"];
var username = config["ApiSettings:Credentials:Username"];
var password = config["ApiSettings:Credentials:Password"];

Console.WriteLine("🔐 Probando autenticación...");
Console.WriteLine($"URL: {baseUrl}{authEndpoint}");
Console.WriteLine($"Usuario: {username}");

try
{
    using var httpClient = new HttpClient();
    httpClient.DefaultRequestHeaders.Accept.Clear();
    httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

    var credentials = new { username, password };
    var jsonContent = JsonSerializer.Serialize(credentials);
    var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

    var requestUrl = baseUrl.TrimEnd('/') + authEndpoint;
    Console.WriteLine($"\nEnviando solicitud a: {requestUrl}");
    Console.WriteLine($"Cuerpo: {jsonContent}");
    
    var response = await httpClient.PostAsync(requestUrl, content);
    var responseContent = await response.Content.ReadAsStringAsync();

    Console.WriteLine("\n✅ Respuesta recibida:");
    Console.WriteLine($"Status: {response.StatusCode} ({(int)response.StatusCode})");
    
    if (response.IsSuccessStatusCode)
    {
        try
        {
            using var doc = JsonDocument.Parse(responseContent);
            var formattedJson = JsonSerializer.Serialize(
                doc,
                new JsonSerializerOptions { WriteIndented = true });
            
            Console.WriteLine("\n📄 Contenido de la respuesta:");
            Console.WriteLine(formattedJson);

            if (doc.RootElement.TryGetProperty("data", out var data) && 
                data.TryGetProperty("access_token", out var token))
            {
                Console.WriteLine("\n✅ Token obtenido exitosamente!");
                Console.WriteLine($"🔑 Token: {token}");
            }
            else
            {
                Console.WriteLine("\n⚠️  No se pudo obtener el token de la respuesta");
            }
        }
        catch (JsonException)
        {
            Console.WriteLine("\n⚠️  La respuesta no es un JSON válido:");
            Console.WriteLine(responseContent);
        }
    }
    else
    {
        Console.WriteLine("\n❌ Error en la autenticación");
        Console.WriteLine($"Código de estado: {(int)response.StatusCode} ({response.StatusCode})");
        Console.WriteLine("\n📄 Contenido de la respuesta:");
        Console.WriteLine(responseContent);
    }
}
catch (Exception ex)
{
    Console.WriteLine($"\n❌ Error inesperado: {ex.Message}");
    if (ex.InnerException != null)
    {
        Console.WriteLine($"Detalles: {ex.InnerException.Message}");
    }
}

Console.WriteLine("\nPresione cualquier tecla para salir...");
Console.ReadKey();

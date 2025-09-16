using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

class Program
{
    static async Task Main(string[] args)
    {
        try
        {
            // Load configuration
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json")
                .Build();

            // Test parameters
            string productCode = "115387";
            string warehouseCode = "208";
            int quantity = 60;

            Console.WriteLine("🔍 Starting stock update test...");
            Console.WriteLine($"Product: {productCode}, Warehouse: {warehouseCode}, Quantity: {quantity}");
            
            using var httpClient = new HttpClient 
            { 
                BaseAddress = new Uri(config["ApiSettings:BaseUrl"]) 
            };
            
            // 1. Login to get token
            Console.WriteLine("\n🔑 Logging in...");
            var authEndpoint = config["ApiSettings:AuthEndpoint"];
            var baseUrl = config["ApiSettings:BaseUrl"].TrimEnd('/');
            var fullAuthUrl = $"{baseUrl}/{authEndpoint.TrimStart('/')}";
            Console.WriteLine($"🔗 Login URL: {fullAuthUrl}");
            
            var loginRequest = new HttpRequestMessage(HttpMethod.Post, fullAuthUrl)
            {
                Content = new StringContent(
                    JsonSerializer.Serialize(new 
                    { 
                        username = config["ApiSettings:Credentials:Username"],
                        password = config["ApiSettings:Credentials:Password"]
                    }), 
                    Encoding.UTF8, 
                    "application/json")
            };
            var loginResponse = await httpClient.SendAsync(loginRequest);
                
            loginResponse.EnsureSuccessStatusCode();
            var loginContent = await loginResponse.Content.ReadAsStringAsync();
            var token = JsonDocument.Parse(loginContent)
                .RootElement.GetProperty("data")
                .GetProperty("access_token")
                .GetString();
            
            Console.WriteLine("✅ Login successful");
            
            // 2. Test stock update
            var endpoint = $"product/{productCode}/stock/{warehouseCode}";
            var fullUrl = $"{config["ApiSettings:BaseUrl"].TrimEnd('/')}/{endpoint.TrimStart('/')}";
            var requestBody = JsonSerializer.Serialize(new { quantity });
            
            Console.WriteLine($"\n🔄 Testing stock update at: {fullUrl}");
            Console.WriteLine($"📦 Request body: {requestBody}");
            
            var request = new HttpRequestMessage(HttpMethod.Put, fullUrl)
            {
                Content = new StringContent(requestBody, System.Text.Encoding.UTF8, "application/json")
            };
            
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            
            var response = await httpClient.SendAsync(request);
            var responseContent = await response.Content.ReadAsStringAsync();
            
            Console.WriteLine($"\n📡 Response status: {(int)response.StatusCode} {response.StatusCode}");
            Console.WriteLine($"📦 Response body: {responseContent}");
            
            if (response.IsSuccessStatusCode)
            {
                var jsonResponse = JsonDocument.Parse(responseContent);
                if (jsonResponse.RootElement.TryGetProperty("success", out var success) && 
                    success.GetBoolean())
                {
                    Console.WriteLine("\n✅ Stock updated successfully!");
                    if (jsonResponse.RootElement.TryGetProperty("data", out var data))
                    {
                        Console.WriteLine($"📊 Available stock: {data.GetProperty("availableStock")}");
                    }
                }
                else
                {
                    Console.WriteLine("\n❌ Stock update failed");
                }
            }
            else
            {
                Console.WriteLine($"\n❌ Error: {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n❌ Error: {ex.Message}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
            }
            Console.WriteLine($"\nStack trace:\n{ex.StackTrace}");
        }
        
        Console.WriteLine("\nPress any key to exit...");
        Console.ReadKey();
    }
}

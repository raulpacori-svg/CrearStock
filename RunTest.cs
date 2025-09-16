using System;
using System.IO;
using System.Net.Http;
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
            var loginResponse = await httpClient.PostAsJsonAsync(
                config["ApiSettings:AuthEndpoint"],
                new 
                { 
                    username = config["ApiSettings:Credentials:Username"],
                    password = config["ApiSettings:Credentials:Password"]
                });
                
            loginResponse.EnsureSuccessStatusCode();
            var loginContent = await loginResponse.Content.ReadAsStringAsync();
            var token = JsonDocument.Parse(loginContent)
                .RootElement.GetProperty("data")
                .GetProperty("access_token")
                .GetString();
            
            Console.WriteLine("✅ Login successful");
            
            // 2. Test stock update
            var endpoint = $"/product/{productCode}/stock/{warehouseCode}";
            var requestBody = JsonSerializer.Serialize(new { quantity });
            
            Console.WriteLine($"\n🔄 Testing stock update at: {httpClient.BaseAddress}{endpoint}");
            Console.WriteLine($"📦 Request body: {requestBody}");
            
            var request = new HttpRequestMessage(HttpMethod.Put, endpoint)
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

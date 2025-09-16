using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

class Program
{
    static async Task Main()
    {
        try
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                .AddJsonFile("appsettings.json")
                .Build();

            var baseUrl = config["ApiSettings:BaseUrl"];
            var username = config["ApiSettings:Credentials:Username"];
            var password = config["ApiSettings:Credentials:Password"];

            using var httpClient = new HttpClient { BaseAddress = new Uri(baseUrl) };
            
            // 1. Login to get token
            Console.WriteLine("🔑 Logging in...");
            var loginResponse = await httpClient.PostAsJsonAsync("auth/sign-in", new { username, password });
            loginResponse.EnsureSuccessStatusCode();
            
            var loginContent = await loginResponse.Content.ReadAsStringAsync();
            var token = JsonDocument.Parse(loginContent)
                .RootElement.GetProperty("data")
                .GetProperty("access_token")
                .GetString();
            
            Console.WriteLine("✅ Login successful");
            
            // 2. Test stock update
            var productCode = "115387";
            var warehouseCode = "208";
            var quantity = 60;
            
            var endpoint = $"/product/{productCode}/stock/{warehouseCode}";
            var requestBody = JsonSerializer.Serialize(new { quantity });
            
            Console.WriteLine($"\n🔄 Testing stock update at: {baseUrl}{endpoint}");
            Console.WriteLine($"📦 Request body: {requestBody}");
            
            var request = new HttpRequestMessage(HttpMethod.Put, endpoint)
            {
                Content = new StringContent(requestBody, Encoding.UTF8, "application/json")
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
        }
        
        Console.WriteLine("\nPress any key to exit...");
        Console.ReadKey();
    }
}

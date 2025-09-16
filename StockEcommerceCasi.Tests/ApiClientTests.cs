using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace StockEcommerceCasi.Tests
{
    public class ApiClientTests
    {
        private readonly IConfiguration _configuration;
        
        public ApiClientTests()
        {
            _configuration = new ConfigurationBuilder()
                .AddJsonFile("appsettings.json", optional: false)
                .Build();
        }

        [Fact]
        public async Task StockEndpoint_ShouldBeCorrectlyFormatted()
        {
            // Arrange
            var productCode = "115387";
            var warehouseCode = "208";
            var expectedEndpoint = $"/product/{productCode}/stock/{warehouseCode}";
            
            // Act
            var actualEndpoint = string.Format(_configuration["ApiSettings:StockEndpoint"], productCode, warehouseCode);
            
            // Assert
            Assert.Equal(expectedEndpoint, actualEndpoint);
        }

        [Fact]
        public async Task GetStockAsync_ShouldReturnSuccess_WithValidParameters()
        {
            try
            {
                // Arrange
                var client = new HttpClient 
                { 
                    BaseAddress = new Uri(_configuration["ApiSettings:BaseUrl"]) 
                };
                
                var productCode = "115387";
                var warehouseCode = "208";
                var quantity = 60;
                
                // Get auth token first
                var authResponse = await client.PostAsJsonAsync(
                    _configuration["ApiSettings:AuthEndpoint"],
                    new 
                    { 
                        username = _configuration["ApiSettings:Credentials:Username"],
                        password = _configuration["ApiSettings:Credentials:Password"]
                    });
                
                authResponse.EnsureSuccessStatusCode();
                var authContent = await authResponse.Content.ReadAsStringAsync();
                var token = JsonDocument.Parse(authContent).RootElement
                    .GetProperty("data")
                    .GetProperty("access_token")
                    .GetString();
                
                client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                
                // Act - Test the endpoint directly
                var endpoint = string.Format(_configuration["ApiSettings:StockEndpoint"], productCode, warehouseCode);
                var request = new HttpRequestMessage(HttpMethod.Put, endpoint)
                {
                    Content = new StringContent(
                        JsonSerializer.Serialize(new { quantity }), 
                        System.Text.Encoding.UTF8, 
                        "application/json")
                };
                
                var response = await client.SendAsync(request);
                var responseContent = await response.Content.ReadAsStringAsync();
                
                // Assert
                Assert.True(response.IsSuccessStatusCode, $"Request failed with status {response.StatusCode}. Response: {responseContent}");
                
                // Parse the response to ensure it has the expected structure
                var jsonResponse = JsonDocument.Parse(responseContent);
                Assert.True(jsonResponse.RootElement.TryGetProperty("success", out var successProp), "Response is missing 'success' property");
                Assert.True(successProp.GetBoolean(), "API returned success=false");
                
                if (jsonResponse.RootElement.TryGetProperty("data", out var data))
                {
                    Assert.True(data.TryGetProperty("availableStock", out _), "Response data is missing 'availableStock'");
                }
            }
            catch (Exception ex)
            {
                // Log the full exception for debugging
                Console.WriteLine($"❌ Test failed: {ex}");
                throw;
            }
        }
    }
}

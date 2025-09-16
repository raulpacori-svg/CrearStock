using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace StockEcommerceCasi.Services
{
    public class ApiClient
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private string _accessToken;
        private DateTime _tokenExpiration;

        public ApiClient(IConfiguration configuration)
        {
            _configuration = configuration;
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(_configuration["ApiSettings:BaseUrl"])
            };
            _httpClient.DefaultRequestHeaders.Accept.Clear();
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }

        public async Task<string> UpdateStockAsync(string productCode, string warehouseCode, int quantity)
        {
            await EnsureValidTokenAsync();
            
            var endpoint = string.Format(_configuration["ApiSettings:StockEndpoint"], productCode, warehouseCode);
            var content = new StringContent(
                JsonSerializer.Serialize(new { quantity }), 
                Encoding.UTF8, 
                "application/json");
                
            var request = new HttpRequestMessage(HttpMethod.Put, endpoint)
            {
                Content = content
            };
            
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
            
            var response = await _httpClient.SendAsync(request);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException($"Error al actualizar el stock. Status code: {response.StatusCode}, Response: {errorContent}");
            }

            return await response.Content.ReadAsStringAsync();
        }

        public async Task<string> GetStockAsync(string productCode, string warehouseCode, int quantity = 0)
        {
            try
            {
                await EnsureValidTokenAsync();
                
                // Build the endpoint URL
                var baseUrl = _configuration["ApiSettings:BaseUrl"].TrimEnd('/');
                var endpoint = $"{baseUrl}/product/{productCode}/stock/{warehouseCode}";
                
                // Create the request
                using (var request = new HttpRequestMessage(HttpMethod.Put, endpoint))
                {
                    // Add the quantity to the request body
                    var requestBody = $"{{\"quantity\": {quantity}}}";
                    request.Content = new StringContent(requestBody, Encoding.UTF8, "application/json");
                    
                    // Add authorization header
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
                    
                    // Add other headers if needed
                    request.Headers.Accept.Clear();
                    request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                    
                    // Log the request
                    Console.WriteLine($"🔵 Sending PUT request to: {endpoint}");
                    Console.WriteLine($"🔵 Authorization: Bearer {_accessToken.Substring(0, 20)}...");
                    Console.WriteLine($"🔵 Request body: {requestBody}");
                    
                    // Send the request with a timeout
                    var response = await _httpClient.SendAsync(request);
                    var responseBody = await response.Content.ReadAsStringAsync();
                    
                    // Log the response
                    Console.WriteLine($"🟢 Response status: {(int)response.StatusCode} {response.StatusCode}");
                    Console.WriteLine($"🟢 Response body: {responseBody}");
                    
                    if (!response.IsSuccessStatusCode)
                    {
                        // Try to parse the error response for more details
                        try
                        {
                            var errorResponse = JsonSerializer.Deserialize<JsonElement>(responseBody);
                            if (errorResponse.TryGetProperty("message", out var message))
                            {
                                throw new HttpRequestException($"Error al actualizar el stock: {message.GetString()}");
                            }
                        }
                        catch (JsonException)
                        {
                            // If we can't parse the error response, use the raw response
                        }
                        
                        throw new HttpRequestException($"Error al actualizar el stock. Status: {response.StatusCode}");
                    }
                    
                    return responseBody;
                }
                
            }
            catch (Exception ex)
            {
                Console.WriteLine($"🔴 Error: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"🔴 Inner exception: {ex.InnerException.Message}");
                }
                throw; // Re-throw the exception to maintain the original behavior
            }
        }

        public string GetBaseUrl()
        {
            return _configuration["ApiSettings:BaseUrl"];
        }

        private async Task EnsureValidTokenAsync()
        {
            if (!string.IsNullOrEmpty(_accessToken) && DateTime.UtcNow < _tokenExpiration)
            {
                return;
            }

            await LoginAsync();
        }

        private async Task LoginAsync()
        {
            try
            {
                // Log the authentication attempt
                var baseUrl = _configuration["ApiSettings:BaseUrl"].TrimEnd('/');
                var authEndpoint = _configuration["ApiSettings:AuthEndpoint"].TrimStart('/');
                var authUrl = $"{baseUrl}/{authEndpoint}";
                
                Console.WriteLine("🔑 Intentando autenticación con la API...");
                Console.WriteLine($"URL: {authUrl}");
                
                var credentials = new
                {
                    username = _configuration["ApiSettings:Credentials:Username"],
                    password = _configuration["ApiSettings:Credentials:Password"]
                };

                var jsonContent = JsonSerializer.Serialize(credentials);
                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                Console.WriteLine("Enviando credenciales...");
                var response = await _httpClient.PostAsync(authUrl, content);
                var responseContent = await response.Content.ReadAsStringAsync();
                
                Console.WriteLine($"Código de estado: {response.StatusCode}");
                Console.WriteLine($"Respuesta: {responseContent}");
                
                if (!response.IsSuccessStatusCode)
                {
                    throw new UnauthorizedAccessException($"Error en la autenticación. Status: {response.StatusCode}, Response: {responseContent}");
                }

                using var doc = JsonDocument.Parse(responseContent);
                if (!doc.RootElement.TryGetProperty("data", out var data))
                {
                    throw new InvalidOperationException("La respuesta de la API no contiene el campo 'data'");
                }

                if (!data.TryGetProperty("access_token", out var tokenElement) || tokenElement.GetString() == null)
                {
                    throw new InvalidOperationException("No se pudo obtener el token de acceso de la respuesta");
                }

                _accessToken = tokenElement.GetString();
                var expirationDays = _configuration.GetSection("JwtSettings").GetValue<int>("TokenExpirationInDays");
                _tokenExpiration = DateTime.UtcNow.AddDays(expirationDays);
                
                // Set the default authorization header for all subsequent requests
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
                
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
                Console.WriteLine("✅ Autenticación exitosa");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error durante la autenticación: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Detalles: {ex.InnerException.Message}");
                }
                throw; // Re-lanzar la excepción para que sea manejada por el llamador
            }
        }
    }
}

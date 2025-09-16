using Microsoft.Data.SqlClient;
using StockEcommerceCasi.models;
using System;
using System.Data;
using System.Text;
using System.Text.Json;
using System.Text.Json;
using System.Threading.Tasks;

namespace StockEcommerceCasi.Services
{
    public class StockUpdater
    {
        private readonly SqlConnection _conn;
        private readonly LoggerService _logger;
        private readonly ControllerStockService _controllerStockService;
        private readonly ApiClient _apiClient;

        public StockUpdater(SqlConnection conn, LoggerService logger, ApiClient apiClient)
        {
            _conn = conn;
            _logger = logger;
            _controllerStockService = new ControllerStockService(conn);
            _apiClient = apiClient;
        }

        public async Task ProcessStockUpdatesAsync()
        {
            using var cmd = new SqlCommand("sp_GetPendingStockUpdates", _conn);
            cmd.CommandType = CommandType.StoredProcedure;
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                string coItem = reader["CO_ITEM"].ToString();
                string coAlma = reader["CO_ALMA"].ToString();
                string coUnid = reader["CO_UNID"].ToString();
                string coEmpr = reader["CO_EMPR"].ToString();

                int nuCorr = reader.GetInt32(reader.GetOrdinal("NU_CORR"));
                int quantity = Convert.ToInt32(reader["CA_ACTU"]);
                DateTime feUsuaModi = Convert.ToDateTime(reader["FE_USUA_MODI"]);

                string tipo = "ERROR";
                string actualizado = "NO";
                string responseText = string.Empty;

                try
                {
                    // Update stock using the API client
                    responseText = await _apiClient.GetStockAsync(nuCorr.ToString(), coAlma, quantity);
                    tipo = "INFO";
                    actualizado = "SI";
                }
                catch (Exception ex)
                {
                    responseText = ex.Message;
                    tipo = "ERROR";
                    actualizado = "NO";
                }

                // Guardar log
                var logDetails = new { 
                    coItem,
                    coAlma,
                    quantity,
                    nuCorr 
                };
                string logDetailsJson = JsonSerializer.Serialize(logDetails);

                var baseUrl = _apiClient.GetBaseUrl(); // Add this method to ApiClient if it doesn't exist
                await _logger.InsertLogAsync(
                    nombre: "ActualizarStock",
                    tipo: tipo,
                    detalleLog: logDetailsJson,
                    responseLog: responseText,
                    actualizarStock: "ActualizarStock",
                    actualizado: actualizado,
                    url: $"{baseUrl.TrimEnd('/')}/product/{nuCorr}/stock/{coAlma}",
                    coItem: coItem,
                    nuCorr: nuCorr
                );

                // Insertar en tabla de control
                await _controllerStockService.InsertControllerStockAsync(
                    coItem: coItem,
                    coAlma: coAlma,
                    coUnid: coUnid,
                    coEmpr: coEmpr,
                    nuCorr: nuCorr,
                    caActu: quantity,
                    feUsuaModi: feUsuaModi
                );

                Console.WriteLine($"✔️ Producto {nuCorr} - Alma {coAlma} - Tipo: {tipo}");
            }
        }
    }
}

using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StockEcommerceCasi.Services
{
    public class LoggerService
    {
        private readonly SqlConnection _conn;

        public LoggerService(SqlConnection conn)
        {
            _conn = conn;
        }

        public async Task InsertLogAsync(
            string nombre,
            string tipo,
            string detalleLog,
            string responseLog,
            string actualizarStock,
            string actualizado,
            string url,
            string coItem,
            int nuCorr)
        {
            using var cmd = new SqlCommand("sp_InsertVtexEcommerceRespons", _conn);
            cmd.CommandType = System.Data.CommandType.StoredProcedure;

            cmd.Parameters.AddWithValue("@Nombre", nombre);
            cmd.Parameters.AddWithValue("@Tipo", tipo);
            cmd.Parameters.AddWithValue("@DetalleLog", detalleLog ?? "");
            cmd.Parameters.AddWithValue("@ResponseLog", responseLog ?? "");
            cmd.Parameters.AddWithValue("@ActualizarStock", actualizarStock ?? "");
            cmd.Parameters.AddWithValue("@Actualizado", actualizado ?? "");
            cmd.Parameters.AddWithValue("@URL", url ?? "");
            cmd.Parameters.AddWithValue("@CO_ITEM", coItem ?? (object)System.DBNull.Value);
            cmd.Parameters.AddWithValue("@NU_CORR", nuCorr);

            await cmd.ExecuteNonQueryAsync();
        }
    }
}

using Microsoft.Data.SqlClient;
using System;
using System.Threading.Tasks;

namespace StockEcommerceCasi.Services
{
    public class ControllerStockService
    {
        private readonly SqlConnection _conn;

        public ControllerStockService(SqlConnection conn)
        {
            _conn = conn;
        }

        public async Task InsertControllerStockAsync(
            string coItem,
            string coAlma,
            string coUnid,
            string coEmpr,
            int nuCorr,
            decimal caActu,
            DateTime feUsuaModi)
        {
            using var cmd = new SqlCommand("sp_InsertControllerStockVtex", _conn);
            cmd.CommandType = System.Data.CommandType.StoredProcedure;

            cmd.Parameters.AddWithValue("@CO_ITEM", coItem ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@CO_ALMA", coAlma ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@CO_UNID", coUnid ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@CO_EMPR", coEmpr ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@NU_CORR", nuCorr);
            cmd.Parameters.AddWithValue("@CA_ACTU", caActu);
            cmd.Parameters.AddWithValue("@FE_USUA_MODI", feUsuaModi);

            await cmd.ExecuteNonQueryAsync();
        }
    }
}

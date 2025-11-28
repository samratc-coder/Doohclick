
using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;
using Newtonsoft.Json;
using DoohClick.Models;
using Serilog;

namespace DoohClick.Service
{
    public class CampaignService(IConfiguration configuration) : ICampaignService
    {
        public async Task<PopGetModel> GetCampaignIdsAsync(long tenantId, long offerId)
        {
            try
            {
                using var conn = new SqlConnection(configuration.GetConnectionString("Default"));
                var jsonParam = JsonConvert.SerializeObject(new
                {
                    TenantId = tenantId,
                    OfferId = offerId
                });
                var result = await conn.QueryFirstOrDefaultAsync<string>(
                        "SpGetCampaignIdsSel",
                        new { Json = jsonParam },
                        commandType: CommandType.StoredProcedure
                    );

                var data = JsonConvert.DeserializeObject<List<PopGetModel>>(result).FirstOrDefault();
                return data;
            }
            catch (Exception ex)
            {
                Log.Information(ex.Message, $"Failed to load the Campaign Ids:{offerId} at {DateTime.UtcNow}");
                throw;
            }

        }
    }
}

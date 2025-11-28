using DoohClick.Models;

namespace DoohClick.Service
{
    public interface ICampaignService
    {
        Task<PopGetModel> GetCampaignIdsAsync(long tenantId, long offerId);
    }
}

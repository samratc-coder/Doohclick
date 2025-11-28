namespace DoohClick.Models
{
    public class CampaignIdModel
    {
        public long Id { get; set; }
    }

    public class PopGetModel
    {
        public long TenantId { get; set; }
        public List<CampaignIdModel>? CampaignId { get; set; }
    }

}

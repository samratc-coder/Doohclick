using DoohClick.Models;
using DoohClick.Service;
using MongoDB.Bson;
using MongoDB.Driver;
using Serilog;

namespace DoohClick.Jobs
{
    public class PopSummaryJob
    {
        private readonly ICampaignService _campaignService;

        private readonly IMongoCollection<BsonDocument> _sourceCollection;
        private readonly IMongoCollection<BsonDocument> _destCollection;
        private readonly int _limit;


        public PopSummaryJob(IConfiguration configuration, ICampaignService campaignService)
        {
            _campaignService = campaignService;
            var mongoSettings = configuration.GetSection("MongoSettings")!;
            var sourceConnection = configuration.GetConnectionString("MongoSource")!;
            var destConnection = configuration.GetConnectionString("MongoDestination")!;

            var sourceClient = new MongoClient(sourceConnection);
            var destClient = new MongoClient(destConnection);

            var sourceDbName = new MongoUrl(sourceConnection).DatabaseName!;
            var destDbName = new MongoUrl(destConnection).DatabaseName!;

            var sourceDb = sourceClient.GetDatabase(sourceDbName);
            var destDb = destClient.GetDatabase(destDbName);


            var sourceCollectionName = mongoSettings["SourceCollection"]!;
            var destCollectionName = mongoSettings["DestCollection"]!;
            _limit = int.Parse(mongoSettings["DataFetchLimit"]!);


            _sourceCollection = sourceDb.GetCollection<BsonDocument>(sourceCollectionName);
            _destCollection = destDb.GetCollection<BsonDocument>(destCollectionName);

        }

        public async Task PopSummaryMigrationJob()
        {
            try
            {
                Log.Information($"Pop Summary Migration job started at {DateTime.UtcNow}");
                long lastTenantId = 0;
                long lastOfferId = 0;

                while (true)
                {
                    var model = await _campaignService.GetCampaignIdsAsync(lastTenantId, lastOfferId);

                    if (model == null)
                    {
                        Log.Information($"Pop Summary Migration job Ended at {DateTime.UtcNow}");
                        break;

                    }
                    else
                    {
                        if (model.CampaignId.Count() < 50)
                        {
                            lastTenantId = model.TenantId;
                            lastOfferId = 0;
                        }
                        else
                        {
                            lastOfferId = model.CampaignId.Min(c => c.Id);
                        }
                        await ExecutePopSummaryJob(model);
                    }

                }
            }
            catch (Exception ex)
            {
                Log.Information(ex.Message, $"Pop Summary Migration job failed at {DateTime.UtcNow}");
            }
        }


        public async Task ExecutePopSummaryJob(PopGetModel model)
        {
            try
            {
              
                if (model.CampaignId != null && model.CampaignId.Any())
                {
                    foreach (var campaign in model.CampaignId)
                    {
                        int totalMigrated = 0;

                        try
                        {
                            while (true)
                            {
                                var pipeline = new List<BsonDocument>
                                    {
                                        new BsonDocument("$match", new BsonDocument("campaignId", campaign.Id)),
                                        new BsonDocument("$limit", _limit)
                                    };

                                var popData = await (await _sourceCollection.AggregateAsync<BsonDocument>(pipeline)).ToListAsync();

                                if (!popData.Any())
                                {
                                    Log.Information($"Pop Summary Migration completed for TenantId: {model.TenantId}, CampaignId: {campaign.Id}. Total documents migrated: {totalMigrated}");
                                    break;
                                }

                                await _destCollection.InsertManyAsync(popData);
                                Log.Information($"Inserted {popData.Count} documents for TenantId: {model.TenantId}, CampaignId: {campaign.Id}");

                                var ids = popData.Select(d => d["_id"].AsObjectId).ToList();
                                var deleteFilter = Builders<BsonDocument>.Filter.In("_id", ids);
                                await _sourceCollection.DeleteManyAsync(deleteFilter);
                                Log.Information($"Deleted {ids.Count} documents from source for TenantId: {model.TenantId}, CampaignId: {campaign.Id}");

                                totalMigrated += popData.Count;
                            }
                        }
                        catch (Exception exCampaign)
                        {
                            Log.Error(exCampaign.Message, $"Error occurred for TenantId: {model.TenantId}, CampaignId: {campaign.Id} at {DateTime.UtcNow}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex.Message, $"Unexpected error occurred at {DateTime.UtcNow}");
            }

        }

    }
}


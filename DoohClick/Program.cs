using DoohClick.Jobs;
using DoohClick.Service;
using Hangfire;
using Hangfire.Mongo;
using Hangfire.Mongo.Migration.Strategies;
using Hangfire.Mongo.Migration.Strategies.Backup;
using MongoDB.Driver;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog();

var logDirectory = Path.Combine(Directory.GetParent(AppContext.BaseDirectory)!.FullName, "Logs");
Directory.CreateDirectory(logDirectory);
var logPath = Path.Combine(logDirectory, "migration-log.txt");

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("Hangfire", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("MongoDB.Driver", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Information()
    .WriteTo.File(logPath, rollingInterval: RollingInterval.Day)
    .CreateLogger();


var mongoSourceConnection = builder.Configuration.GetConnectionString("MongoSource")!;
var mongoClient = new MongoClient(mongoSourceConnection);

builder.Services.AddHangfire(configuration =>
{
    var mongoStorageOptions = new MongoStorageOptions
    {
        MigrationOptions = new MongoMigrationOptions
        {
            MigrationStrategy = new MigrateMongoMigrationStrategy(),
            BackupStrategy = new CollectionMongoBackupStrategy()
        },
        Prefix = "hangfire",
        CheckQueuedJobsStrategy = CheckQueuedJobsStrategy.TailNotificationsCollection
    };

    configuration.UseMongoStorage(mongoClient, "Hangfire", mongoStorageOptions);
});

builder.Services.AddHangfireServer();
builder.Services.AddScoped<PopSummaryJob>();
builder.Services.AddScoped<ICampaignService, CampaignService>();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SupportNonNullableReferenceTypes();
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

PopSummaryJobModule.ConfigureJobs();

//app.UseSwagger();
//app.UseSwaggerUI();
app.UseHangfireDashboard("/hangfire");
app.MapGet("/", () => "Hangfire with MongoDB Running... Visit /hangfire");

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();

using Hangfire;

namespace DoohClick.Jobs
{
    public static class PopSummaryJobModule
    {
        public static void ConfigureJobs()
        {
            BackgroundJob.Enqueue<PopSummaryJob>(job => job.PopSummaryMigrationJob());

            RecurringJob.AddOrUpdate<PopSummaryJob>(
                "pop-summary-data-migration",
                job => job.PopSummaryMigrationJob(),
                Cron.Yearly
            );

        }
    }
}







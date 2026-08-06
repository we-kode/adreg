using Quartz;
using Shared.Data;

namespace AdminApp.Jobs
{
    public class CleanupJob(AppDbContext db, ILogger<CleanupJob> logger) : IJob
    {
        public async Task Execute(IJobExecutionContext context)
        {
            logger.LogInformation("Bereinigung von ungültigen Links gestartet: {Time}", DateTimeOffset.Now);

            var removed = await CleanUpLinks();

            logger.LogInformation("Bereinigung von ungültigen Links erfolgreich beendet. {Count} Eintrag/Einträge entfernt.", removed);
        }

        private async Task<int> CleanUpLinks()
        {
            var now = DateTime.UtcNow;

            // Only invitations that were actually used are cleaned up: for a single-use
            // link being used already makes it unusable, a multi-use link becomes
            // unusable once it expires. An unused invitation is kept even after it
            // expired, so it can still be renewed from the invitation list.
            db.Links.RemoveRange(db.Links.Where(l =>
                l.IsUsed && (l.IsSingleUse || l.ValidUntil < now)));

            // Reset links have no renewal path, so used or expired ones can go.
            db.PasswordResetLinks.RemoveRange(db.PasswordResetLinks.Where(l =>
                l.IsUsed || l.ValidUntil < now));

            // Without this the removals stay on the change tracker and are never
            // written to the database.
            return await db.SaveChangesAsync();
        }
    }
}

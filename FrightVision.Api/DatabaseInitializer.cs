using FrightVision.Data;
using FrightVision.Data.Migrations;
using FrightVision.Data.Model;
using Microsoft.EntityFrameworkCore;

namespace FrightVision.Api.Services
{
    public interface IDatabaseInitializer
    {
        bool IsReady { get; }
        string? ErrorMessage { get; }
        Task InitializeAsync();
    }

    public class DatabaseInitializer : IDatabaseInitializer
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<DatabaseInitializer> _logger;

        public bool IsReady { get; private set; }
        public string? ErrorMessage { get; private set; }

        public DatabaseInitializer(IServiceProvider serviceProvider, ILogger<DatabaseInitializer> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        public async Task InitializeAsync()
        {
            _logger.LogInformation("Starting database initialization...");

            try
            {
                using var scope = _serviceProvider.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();

                if (!await db.Database.CanConnectAsync())
                {
                    ErrorMessage = "Cannot connect to database";
                    _logger.LogError(ErrorMessage);
                    return;
                }

                _logger.LogInformation("Database connection successful");

                if (!db.HasLatestMigration<improved_efmodel>())
                {
                    _logger.LogInformation("Applying database migrations...");
                    await db.Database.MigrateAsync();
                    _logger.LogInformation("Migrations applied successfully");
                }
                else
                {
                    _logger.LogInformation("Database is up to date");
                }

                var outlayExists = await db.Outlays.AnyAsync(o => o.Description == OutlayEntity.ProductionOutlayKey);
                if (!outlayExists)
                {
                    _logger.LogInformation("Seeding initial data...");
                    db.SeedData();
                    _logger.LogInformation("Seed data applied successfully");
                }

                IsReady = true;
                _logger.LogInformation("Database initialization completed successfully");
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Database initialization failed: {ex.Message}";
                _logger.LogError(ex, ErrorMessage);
            }
        }
    }
}

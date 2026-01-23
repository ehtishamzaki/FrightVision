using FrightVision.Data.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using System.Reflection;

namespace FrightVision.Data
{
    public class DatabaseContext : DbContext
    {
        string _catalog;

        public DatabaseContext(string? catalog = null)
        {
            _catalog =
#if DEBUG
            catalog ?? "FrightVision.Dev";
#else
            "FrightVision.Prod";
#endif
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlServer($"Initial Catalog={_catalog};Integrated Security=True;Connect Timeout=5;Encrypt=False;TrustServerCertificate=True");
        }

        public DbSet<ShiftEntity> Shifts { get; set; }

        public DbSet<EventEntity> Events { get; set; }

        public DbSet<TagEntity> Tags { get; set; }

        public DbSet<OutlayEntity> Outlays { get; set; }

        public DbSet<SceneEntity> Scenes { get; set; }

        public DbSet<RecordingEntity> Recordings { get; set; }

        public DbSet<GlobalConfigurationEntity> GlobalConfiguration { get; set; }

        public DbSet<CameraConfigurationEntity> CameraConfigurations { get; set; }

        public DbSet<ReaderConfigurationEntity> ReaderConfigurations { get; set; }

        public DbSet<SessionEntity> Sessions { get; set; }

        public bool HasLatestMigration<T>() where T : Migration
        {
            // get list of migrations
            var migrations = Database.GetAppliedMigrations();
            // check if exist
            if (!migrations.Any())
                return false;

            string latestMigrationFromContext = migrations.Last();
            MigrationAttribute? latestMigrationFromModel = typeof(T).GetCustomAttributes<MigrationAttribute>().FirstOrDefault();

            return latestMigrationFromModel is not null && latestMigrationFromModel.Id == latestMigrationFromContext;
        }

        public void SeedData()
        {
            // check if outlay already exist
            if (Outlays.Any())
                return;

            var globalConfig = GlobalConfiguration.Add(new GlobalConfigurationEntity());
            SaveChanges();
            var outlay = Outlays.Add(new OutlayEntity
            {
                Name = "Frightvision Production Outlay",
                Description = OutlayEntity.ProductionOutlayKey,
                Created = DateTime.Now,
                GlobalConfigurationId = globalConfig.Entity.Id
            });
            SaveChanges();

            using var transaction = Database.BeginTransaction();
            
            // add dummy cameras
            var df = Database.ExecuteSqlRaw("SET IDENTITY_INSERT CameraConfiguration ON");
            SaveChanges();
            CameraConfigurations.AddRange(
                new CameraConfigurationEntity()
                {
                    Id = 1,
                    Username = string.Empty,
                    Password = string.Empty,
                    IpAddress = string.Empty,
                    SerialNumber = string.Empty,
                    CameraType = IpCameraType.Unknown,
                    Channel = 1,
                    MonitoringPort = 0,
                    RstpPort = 554
                },
                new CameraConfigurationEntity()
                {
                    Id = 2,
                    Username = string.Empty,
                    Password = string.Empty,
                    IpAddress = string.Empty,
                    SerialNumber = string.Empty,
                    CameraType = IpCameraType.Unknown,
                    Channel = 2,
                    MonitoringPort = 0,
                    RstpPort = 554
                },
                new CameraConfigurationEntity()
                {
                    Id = 3,
                    Username = string.Empty,
                    Password = string.Empty,
                    IpAddress = string.Empty,
                    SerialNumber = string.Empty,
                    CameraType = IpCameraType.Unknown,
                    Channel = 3,
                    MonitoringPort = 0,
                    RstpPort = 554
                },
                new CameraConfigurationEntity()
                {
                    Id = 4,
                    Username = string.Empty,
                    Password = string.Empty,
                    IpAddress = string.Empty,
                    SerialNumber = string.Empty,
                    CameraType = IpCameraType.Unknown,
                    Channel = 4,
                    MonitoringPort = 0,
                    RstpPort = 554
                },
                new CameraConfigurationEntity()
                {
                    Id = 5,
                    Username = string.Empty,
                    Password = string.Empty,
                    IpAddress = string.Empty,
                    SerialNumber = string.Empty,
                    CameraType = IpCameraType.Unknown,
                    Channel = 5,
                    MonitoringPort = 0,
                    RstpPort = 554
                });
            SaveChanges();
            Database.ExecuteSqlRaw("SET IDENTITY_INSERT [dbo].[CameraConfiguration] OFF");

            // add dummy readers
            Database.ExecuteSqlRaw("SET IDENTITY_INSERT [dbo].[ReaderConfiguration] ON");
            ReaderConfigurations.AddRange(
                new ReaderConfigurationEntity()
                {
                    Id = 1,
                    QValue = 0,
                    EthPort = 0,
                    AntennaPower = 0,
                    DeviceAddress = 0,
                    BeepEnabled = false,
                    InventoryAlgorithm = 0,
                    IpAddress = string.Empty,
                    ReaderType = ReaderTypeEnum.Unknown,
                    CommsLinkType = ReaderConfigurationEntity.LinkType.Ethernet,
                },
                new ReaderConfigurationEntity()
                {
                    Id = 2,
                    QValue = 0,
                    EthPort = 0,
                    AntennaPower = 0,
                    DeviceAddress = 0,
                    BeepEnabled = false,
                    InventoryAlgorithm = 0,
                    IpAddress = string.Empty,
                    ReaderType = ReaderTypeEnum.Unknown,
                    CommsLinkType = ReaderConfigurationEntity.LinkType.Ethernet,
                },
                new ReaderConfigurationEntity()
                {
                    Id = 3,
                    QValue = 0,
                    EthPort = 0,
                    AntennaPower = 0,
                    DeviceAddress = 0,
                    BeepEnabled = false,
                    InventoryAlgorithm = 0,
                    IpAddress = string.Empty,
                    ReaderType = ReaderTypeEnum.Unknown,
                    CommsLinkType = ReaderConfigurationEntity.LinkType.Ethernet,
                },
                new ReaderConfigurationEntity()
                {
                    Id = 4,
                    QValue = 0,
                    EthPort = 0,
                    AntennaPower = 0,
                    DeviceAddress = 0,
                    BeepEnabled = false,
                    InventoryAlgorithm = 0,
                    IpAddress = string.Empty,
                    ReaderType = ReaderTypeEnum.Unknown,
                    CommsLinkType = ReaderConfigurationEntity.LinkType.Ethernet,
                },
                new ReaderConfigurationEntity()
                {
                    Id = 5,
                    QValue = 0,
                    EthPort = 0,
                    AntennaPower = 0,
                    DeviceAddress = 0,
                    BeepEnabled = false,
                    InventoryAlgorithm = 0,
                    IpAddress = string.Empty,
                    ReaderType = ReaderTypeEnum.Unknown,
                    CommsLinkType = ReaderConfigurationEntity.LinkType.Ethernet,
                });
            SaveChanges();
            Database.ExecuteSqlRaw("SET IDENTITY_INSERT [dbo].[ReaderConfiguration] OFF");

            // create scenes from added data
            Database.ExecuteSqlRaw("SET IDENTITY_INSERT [dbo].[Scene] ON");
            Scenes.AddRange(
                new SceneEntity()
                {
                    Id = 1,
                    ReaderConfigId = 1,
                    CameraConfigId = 1,
                    OutlayId = outlay.Entity.Id,
                    Name = "Default Scene 1",
                    Description = string.Empty,
                    LeadIn = 0,
                    LeadOut = 0,
                },
                new SceneEntity()
                {
                    Id = 2,
                    ReaderConfigId = 2,
                    CameraConfigId = 2,
                    OutlayId = outlay.Entity.Id,
                    Name = "Default Scene 2",
                    Description = string.Empty,
                    LeadIn = 0,
                    LeadOut = 0,
                },
                new SceneEntity()
                {
                    Id = 3,
                    ReaderConfigId = 3,
                    CameraConfigId = 3,
                    OutlayId = outlay.Entity.Id,
                    Name = "Default Scene 3",
                    Description = string.Empty,
                    LeadIn = 0,
                    LeadOut = 0,
                },
                new SceneEntity()
                {
                    Id = 4,
                    ReaderConfigId = 4,
                    CameraConfigId = 4,
                    OutlayId = outlay.Entity.Id,
                    Name = "Default Scene 4",
                    Description = string.Empty,
                    LeadIn = 0,
                    LeadOut = 0,
                },
                new SceneEntity()
                {
                    Id = 5,
                    ReaderConfigId = 5,
                    CameraConfigId = 5,
                    OutlayId = outlay.Entity.Id,
                    Name = "Default Scene 5",
                    Description = string.Empty,
                    LeadIn = 0,
                    LeadOut = 0,
                });
            SaveChanges();
            Database.ExecuteSqlRaw("SET IDENTITY_INSERT [dbo].[Scene] OFF");

            transaction.Commit();

        }
        
    }
}
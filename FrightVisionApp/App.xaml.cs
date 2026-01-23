using FrightVision;
using FrightVision.App.Windows;
using FrightVision.Data;
using FrightVision.Data.Migrations;
using FrightVision.Data.Model;
using FrightVision.Licensing;
using FrightVision.Licensing.DESKey;
using Grpc.Net.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Serilog;
using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace FrightVisionApp
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private ShiftEntity? _shift;

        private GlobalConfigurationEntity? _globalConfig;

        private WindowService? _windowService;

        private AppSettings _appSettings = new();

        private readonly Microsoft.Extensions.Logging.ILogger _logger;
        
        private const int SplashScreenMinimumDurationSeconds = 1;

        public App()
        {
            _logger = ConfigureLogger()
                .CreateLogger(string.Empty);
        }

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            using (new Splash())
            {
                var tasks = new Task[2]
                {
                    Task.Run(Initialise),
                    Task.Run(() => System.Threading.Thread.Sleep(TimeSpan.FromSeconds(SplashScreenMinimumDurationSeconds)))
                };

                await Task.WhenAll(tasks);
            }

            try
            {
                bool exit = _windowService!.Start();
            }
            catch (Exception ex)
            {
                if (ex.InnerException != null)
                {
                    ex = ex.InnerException;
                }

                DialogService.ShowDialog("FrightVision Capture encountered a Fatal Error and must close:\n\n" +
                                         $"{ex.Message}", DialogType.Error);

                _logger.LogCritical($"Fatal Error: {ex} - {ex.Message}");

                Shutdown(-1);
            }
        }

        /// <summary>
        /// Background work to perform while the Splash screen is open
        /// </summary>
        private void Initialise()
        {
            _logger.LogInformation($"FrightVision Capture v{Assembly.GetExecutingAssembly().GetName().Version} Started");
            _logger.LogInformation($"FrightVision.Lib v{Assembly.GetAssembly(typeof(AppSettings))!.GetName().Version}");

            GlobalConfigurationEntity configuration;

            using (DatabaseContext db = new())
            {
                // make sure the database is created
                // also check and migrate the database
                if (!db.HasLatestMigration<improved_efmodel>())
                    db.Database.Migrate();

                try
                {
                    // check if need to seed the data
                    db.SeedData();

                    // get the outlay
                    var outlay = db.Outlays
                        .Include(x => x.GlobalConfiguration)
                        .FirstOrDefault(o => o.Description == OutlayEntity.ProductionOutlayKey);
                    // check if outlay is null
                    if (outlay == default)
                        throw new NotSupportedException("Couldn't find production outlay record");

                    // check if global configuration is empty
                    if (outlay.GlobalConfiguration is null)
                    {
                        outlay.GlobalConfiguration = new GlobalConfigurationEntity();
                        db.SaveChanges();

                        _logger.LogInformation($"Created new Global Configuration '{outlay.GlobalConfiguration.Id}'");
                    }

                    configuration = outlay.GlobalConfiguration;

                    var now = DateTime.Now;
                    var newShiftName = $"{now:F}";

                    _shift = new ShiftEntity()
                    {
                        Name = newShiftName,
                        Created = now,
                        Outlay = outlay,
                    };

                    db.Add(_shift);
                    db.SaveChanges();
                }
                catch (Exception ex)
                {
                    Dispatcher.Invoke(() =>
                    {
                        DialogService.ShowDialog(
                            "The FrightVision Database has not been correctly installed, please contact Videobooth for Support",
                            DialogType.Error);
                    

                        _logger.LogError($"Failed to set up database objects: {ex} - {ex.Message}");

                        Shutdown(-1);
                    });

                    return;
                }
            }

            ILicensingProvider license =
#if DEBUG    
              new DummyLicensingProvider(expiryDate: DateTime.Now.AddDays(1));
#else
              new DeskeyLicensingProvider(new RegistryDongleConfigSource(registryKeyName: "FrightVision"));
#endif

            license.Activate();

            if (license.IsActive == false)
            {
                _logger.LogWarning($"LicenseProvider {license.GetType().Name} is not activated");
                _logger.LogDebug(license.Message);

                Dispatcher.Invoke(() =>
                {
                    var demoMode = DialogService.ShowPrompt(
                        $"There was a problem with the Product License:\r\n\r\n" +
                        $"{license.Message}\r\n\r\n" +
                        $"Would you like to Continue in Demo Mode?");

                    if (demoMode == false)
                    {
                        Shutdown(-1);

                        return;
                    }
                });   
            }

            _logger.LogInformation($"Opened shift: {_shift.Name}");

            Dispatcher.Invoke(() => _windowService = new WindowService(_shift, configuration, _logger, license));
        }

        private ILoggerFactory ConfigureLogger()
        {
            return LoggerFactory.Create(builder =>
            {
                var config = new LoggerConfiguration()
                .ReadFrom.Configuration(_appSettings.Logging);

                builder.AddSerilog(config.CreateLogger(), dispose: true);
            });
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (_shift != null)
            {
                using (var db = new FrightVision.Data.DatabaseContext())
                {
                    db.Attach(_shift);

                    _shift.Ended = DateTime.Now;

                    db.SaveChanges(true);
                }
            }

            foreach (var process in Process.GetProcessesByName("ffmpeg"))
            {
                process.Kill();
            }

            _logger.LogInformation("FrightVision exited with code " + e.ApplicationExitCode);

            base.OnExit(e);
        }

        private void Application_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
#if DEBUG
            MessageBox.Show(e.Exception.ToString());
#endif
            _logger.LogError(e.Exception, "FrightVision Capture Closed Unexpectedly");
        }
    }
}

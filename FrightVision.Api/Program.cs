using FrightVision;
using FrightVision.Api.Models;
using FrightVision.Api.Services;
using FrightVision.Licensing;
using FrightVision.Licensing.DESKey;
using Microsoft.OpenApi.Models;
using Serilog;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ApiConfig>(builder.Configuration.GetSection("Config"));

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(
        builder.Configuration,
        new Serilog.Settings.Configuration.ConfigurationReaderOptions() { SectionName = "Serilog" })
    .CreateLogger();

string apiVersionString = $"v{Assembly.GetExecutingAssembly().GetName().Version}";

Log.Information($"FrightVision API {apiVersionString}");
Log.Information($"FrightVision.Lib v{Assembly.GetAssembly(typeof(AppSettings))!.GetName().Version}");

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc(apiVersionString, new OpenApiInfo
    {
        Version = apiVersionString,
        Title = "FrightVision API",
        Description = "An API for converting and previewing video caputured in FrightVision",

        Contact = new OpenApiContact
        {
            Name = "Samuel McNamara",
            Email = "skjmcnamara@gmail.com",
            Url = new Uri("https://github.com/darabman"),
        },
    });
});

#if DEBUG
ILicensingProvider license = new DummyLicensingProvider(DateTime.Now.AddDays(1));
#else
ILicensingProvider license = new DeskeyLicensingProvider(new RegistryDongleConfigSource(nameof(FrightVision)));
#endif

try
{
    license.Activate();
}
catch (Exception ex)
{
    Log.Error(ex, "Error encountered while trying to activate the license. Aborting.");
    return;
}

string licenseMessage = license.IsActive
    ? $"License activated, ID '{license.DongleIdentifier}' Expiry Date {license.ExpiryDate:G}"
    : $"License is not activated: '{license.Message}'. Running in demo mode.";

Log.Information(licenseMessage);

builder.Services.AddDbContext<FrightVision.Data.DatabaseContext>(ServiceLifetime.Transient);
builder.Services.AddSingleton(license);
builder.Services.AddSingleton<IDatabaseInitializer, DatabaseInitializer>();

builder.Host.UseSerilog();

var app = builder.Build();

var config = app.Configuration.GetSection("Config").Get<ApiConfig>()
    ?? throw new InvalidCastException($"Could not map appSettings to {nameof(ApiConfig)}");

foreach (var key in config.GetType().GetProperties())
{
    string? val = key.GetValue(config) is ICollection<dynamic> list
        ? string.Join(", ", list)
        : key.GetValue(config)?.ToString();

    if (val is null)
    {
        continue;
    }

    Log.Debug($"{key.Name} : {val}");
}

var dbInitializer = app.Services.GetRequiredService<IDatabaseInitializer>();
await dbInitializer.InitializeAsync();

if (!dbInitializer.IsReady)
{
    Log.Warning("Database is not ready. API will return 503 for session endpoints until database is available.");
}

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint($"{apiVersionString}/swagger.json", "FrightVision API");
});

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

await app.RunAsync();

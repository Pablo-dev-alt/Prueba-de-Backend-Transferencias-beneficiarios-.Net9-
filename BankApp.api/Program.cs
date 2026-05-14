using Serilog;
using Serilog.Events;
using Dapper;

var builder = WebApplication.CreateBuilder(args);

DefaultTypeMap.MatchNamesWithUnderscores = true;

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File(Path.Combine(AppContext.BaseDirectory, "logs", "log-.txt"), rollingInterval: RollingInterval.Day)
    .CreateLogger();

// Ensure logs directory exists
try
{
    var logsDir = Path.Combine(AppContext.BaseDirectory, "logs");
    if (!Directory.Exists(logsDir)) Directory.CreateDirectory(logsDir);
    Log.Information("Logs directory ensured: {LogsDir}", logsDir);
}
catch (Exception ex)
{
    Console.WriteLine($"Failed to create logs directory: {ex.Message}");
}

builder.Host.UseSerilog();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<BankApp.api.Infrastructure.Persistence.DbConnectionFactory>();
builder.Services.AddScoped<BankApp.api.Infrastructure.Repositories.IBeneficiaryRepository, BankApp.api.Infrastructure.Repositories.BeneficiaryRepository>();
builder.Services.AddScoped<BankApp.api.Application.Services.BeneficiaryService>();
builder.Services.AddScoped<BankApp.api.Infrastructure.Repositories.IAccountRepository, BankApp.api.Infrastructure.Repositories.AccountRepository>();
builder.Services.AddScoped<BankApp.api.Infrastructure.Repositories.ITransferRepository, BankApp.api.Infrastructure.Repositories.TransferRepository>();
builder.Services.AddScoped<BankApp.api.Application.Services.TransferService>();

var app = builder.Build();

app.UseMiddleware<BankApp.api.Middlewares.ExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseSerilogRequestLogging();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }

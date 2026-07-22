using MedicineInventory.Application;
using MedicineInventory.Extensions;
using MedicineInventory.Infrastructure;
using Serilog;

const string ServiceName = "MedicineInventory.Api";
const string CorsPolicy = "Default";

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.AddSerilogLogging();

    builder.Services
        .AddApiServices()
        .AddCorsPolicy(CorsPolicy, builder.Configuration)
        .AddApiRateLimiting()
        .AddObservability(ServiceName)
        .AddApplication()
        .AddInfrastructure();

    var app = builder.Build();

    app.MapHealthChecks("/health");

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseSerilogRequestLogging();
    app.UseHttpsRedirection();
    app.UseSecurityHeaders();
    app.UseCors(CorsPolicy);
    app.UseRateLimiter();
    app.UseAuthorization();

    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "{Service} terminated unexpectedly", ServiceName);
}
finally
{
    Log.CloseAndFlush();
}

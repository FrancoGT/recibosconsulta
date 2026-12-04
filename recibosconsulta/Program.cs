using recibosconsulta.Data;
using recibosconsulta.Services;

namespace recibosconsulta;

public static class ServiceHost
{
    public static WebApplication CreateApp(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        // Consola funciona también en contenedores y cuentas sin permisos de Windows Event Log.
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole();
        if (builder.Environment.IsEnvironment("Local"))
            builder.Services.AddSingleton<IReciboRepository, LocalReciboRepository>();
        else
            builder.Services.AddSingleton<IReciboRepository, UnconfiguredReciboRepository>();
        builder.Services.AddScoped<ReciboService>();
        builder.Services.AddControllers().AddApplicationPart(typeof(ServiceHost).Assembly);
        builder.Services.AddOpenApi();
        var app = builder.Build();
        if (app.Environment.IsDevelopment()) app.MapOpenApi();
        if (!app.Environment.IsEnvironment("Local")) app.UseHttpsRedirection();
        app.UseAuthorization();
        app.MapControllers();
        return app;
    }

    public static void Main(string[] args) => CreateApp(args).Run();
}

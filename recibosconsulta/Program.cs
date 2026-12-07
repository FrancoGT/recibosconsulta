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
        // Datos estáticos en todos los entornos (Local, Render/Production, etc.).
        builder.Services.AddSingleton<IReciboRepository, LocalReciboRepository>();
        builder.Services.AddScoped<ReciboService>();
        builder.Services.AddControllers().AddApplicationPart(typeof(ServiceHost).Assembly);
        builder.Services.AddOpenApi();
        var app = builder.Build();
        if (app.Environment.IsDevelopment()) app.MapOpenApi();
        if (!app.Environment.IsEnvironment("Local")) app.UseHttpsRedirection();
        // Página HTML con el listado de recibos (diseño NiceAdmin) servida desde wwwroot.
        // Se resuelve desde el ensamblado para funcionar también cuando otro proyecto (pruebas) hospeda la app.
        var webRoot = Path.Combine(AppContext.BaseDirectory, "wwwroot");
        var files = Directory.Exists(webRoot)
            ? new Microsoft.Extensions.FileProviders.PhysicalFileProvider(webRoot)
            : app.Environment.WebRootFileProvider;
        app.UseStaticFiles(new StaticFileOptions { FileProvider = files });
        app.MapGet("/", () => Results.Redirect("/recibos"));
        app.MapGet("/recibos", () => files.GetFileInfo("recibos.html") is { Exists: true } f
            ? Results.Stream(f.CreateReadStream(), "text/html; charset=utf-8")
            : Results.NotFound());
        app.UseAuthorization();
        app.MapControllers();
        return app;
    }

    public static void Main(string[] args) => CreateApp(args).Run();
}

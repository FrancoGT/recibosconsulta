using System.Text.Json;

// Ejecutor de integración sin dependencias de terceros: prueba Kestrel por HTTP real.
var passed = 0;
try
{
    await RunSuite("Local");
    await RunSuite("Production");
    Console.WriteLine($"OK: {passed} pruebas de integración aprobadas.");
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex);
    Environment.ExitCode = 1;
}

async Task RunSuite(string environment)
{
    await using var app = recibosconsulta.ServiceHost.CreateApp(["--environment", environment, "--urls", "http://127.0.0.1:0", "--Logging:LogLevel:Default", "Warning"]);
    await app.StartAsync();
    var address = app.Urls.Single();
    try
    {
        using var client = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri(address), Timeout = TimeSpan.FromSeconds(5) };
        client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        if (environment == "Production")
        {
            var error = await Query("id_tupa=2372&numero_recibo=9000001", 500);
            Check(error.GetProperty("mensaje").GetString() == "Ocurrió un error al consultar los recibos", "Mensaje genérico 500");
            passed++;
            return;
        }
        var success = await Query("id_tupa=2372&numero_recibo=9000001", 200);
        Check(success.GetProperty("mensaje").GetString() == "Se procedio correctamente la consulta", "Mensaje exitoso");
        var item = success.GetProperty("dato")[0];
        var names = item.EnumerateObject().Select(p => p.Name).Order().ToArray();
        Check(names.SequenceEqual(new[] { "numero_recibo", "fecha_hora", "observaciones", "importe_total", "estado_iid", "estado", "nombre", "descripcion" }.Order()), "Nombres exactos");
        foreach (var name in new[] { "numero_recibo", "fecha_hora", "observaciones", "estado", "nombre", "descripcion" })
            Check(item.GetProperty(name).ValueKind == JsonValueKind.String, "Tipo texto: " + name);
        Check(item.GetProperty("fecha_hora").GetString() == "2026-11-17", "Fecha ISO");
        Check(item.GetProperty("importe_total").ValueKind == JsonValueKind.Number && item.GetProperty("importe_total").GetDecimal() == 38.4m, "Importe decimal");
        Check(item.GetProperty("estado_iid").ValueKind == JsonValueKind.Number && item.GetProperty("estado_iid").GetInt32() == 1, "estado_iid numérico");
        passed++;
        var zeros = await Query("id_tupa=2372&numero_recibo=0000123", 200);
        Check(zeros.GetProperty("dato")[0].GetProperty("numero_recibo").GetString() == "0000123", "Ceros iniciales"); passed++;
        foreach (var query in new[] { "id_tupa=3243&numero_recibo=9000001", "id_tupa=2372&numero_recibo=123", "id_tupa=2372&numero_recibo=9999999" })
        {
            var empty = await Query(query, 200);
            Check(empty.GetProperty("dato").GetArrayLength() == 0 && empty.GetProperty("mensaje").GetString() == "No se encontraron recibos", "Sin coincidencias"); passed++;
        }
        foreach (var (query, parameter) in new[] {
            ("numero_recibo=9000001", "id_tupa"), ("id_tupa=2372", "numero_recibo"),
            ("id_tupa=0&numero_recibo=9000001", "id_tupa"), ("id_tupa=abc&numero_recibo=9000001", "id_tupa"),
            ("id_tupa=2147483648&numero_recibo=1", "id_tupa"), ("id_tupa=2372&numero_recibo=12a", "numero_recibo"),
            ("id_tupa=2372&numero_recibo=", "numero_recibo"), ("id_tupa=2372&numero_recibo=1&numero_recibo=2", "numero_recibo") })
        {
            var bad = await Query(query, 400);
            Check(bad.GetProperty("mensaje").GetString()!.Contains(parameter), "Identifica parámetro"); passed++;
        }

        async Task<JsonElement> Query(string query, int expected)
        {
            // Sin Content: cuerpo vacío, parámetros exclusivamente en la URL.
            using var response = await client.PostAsync("/api_siat_prueba/ConsultasWeb/reciboXConcepto?" + query, null);
            Check((int)response.StatusCode == expected, "HTTP " + expected);
            Check(response.Content.Headers.ContentType?.MediaType == "application/json", "Content-Type");
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = json.RootElement.Clone();
            Check(root.EnumerateObject().Select(p => p.Name).Order().SequenceEqual(new[] { "status", "mensaje", "dato", "codigo" }.Order()), "Sobre JSON");
            Check(root.GetProperty("status").ValueKind == JsonValueKind.String && root.GetProperty("status").GetString() == (expected == 200 ? "true" : "false"), "status textual");
            Check(root.GetProperty("codigo").GetInt32() == (expected == 200 ? 1 : 0), "Código");
            Check(root.GetProperty("dato").ValueKind == JsonValueKind.Array, "dato arreglo");
            if (expected != 200) Check(root.GetProperty("dato").GetArrayLength() == 0, "Error sin datos");
            return root;
        }
    }
    finally
    {
        await app.StopAsync();
    }
}

static void Check(bool condition, string description)
{
    if (!condition) throw new Exception("Falló: " + description);
}


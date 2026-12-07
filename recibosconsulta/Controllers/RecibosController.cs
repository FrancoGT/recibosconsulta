using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using recibosconsulta.Models;
using recibosconsulta.Services;
namespace recibosconsulta.Controllers;

[ApiController]
[Route("api_siat_prueba/ConsultasWeb")]
public sealed class RecibosController(ReciboService service, ILogger<RecibosController> logger) : ControllerBase
{
    // Listado completo usado por la página /recibos.
    [HttpGet("recibos")]
    [Produces("application/json")]
    public async Task<ActionResult<IReadOnlyList<ReciboListado>>> Listar(CancellationToken cancellationToken) =>
        Ok(await service.ListarAsync(cancellationToken));

    [HttpPost("reciboXConcepto")]
    [Produces("application/json")]
    public async Task<ActionResult<ConsultaResponse>> Consultar(CancellationToken cancellationToken)
    {
        var tupa = Request.Query["id_tupa"];
        if (tupa.Count != 1 || !int.TryParse(tupa[0], NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0)
            return BadRequest(new ConsultaResponse("false", "El parámetro id_tupa es obligatorio y debe ser un entero positivo", [], 0));
        var numero = Request.Query["numero_recibo"];
        if (numero.Count != 1 || string.IsNullOrEmpty(numero[0]) || !numero[0]!.All(c => c is >= '0' and <= '9'))
            return BadRequest(new ConsultaResponse("false", "El parámetro numero_recibo es obligatorio y debe contener solo dígitos", [], 0));
        try
        {
            return Ok(await service.ConsultarAsync(id, numero[0]!, cancellationToken));
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // Evitar mensajes del proveedor que puedan incluir credenciales o datos personales.
            logger.LogError("Fallo al consultar recibos. Tipo: {ExceptionType}; TraceId: {TraceId}", ex.GetType().FullName, HttpContext.TraceIdentifier);
            return StatusCode(500, new ConsultaResponse("false", "Ocurrió un error al consultar los recibos", [], 0));
        }
    }
}

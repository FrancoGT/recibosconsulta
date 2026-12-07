using System.Text.Json.Serialization;
namespace recibosconsulta.Models;

public sealed record Recibo(
    [property: JsonPropertyName("numero_recibo")] string NumeroRecibo,
    [property: JsonPropertyName("fecha_hora")] DateOnly FechaHora,
    [property: JsonPropertyName("observaciones")] string Observaciones,
    [property: JsonPropertyName("importe_total")] decimal ImporteTotal,
    [property: JsonPropertyName("estado_iid")] int EstadoIid,
    [property: JsonPropertyName("estado")] string Estado,
    [property: JsonPropertyName("nombre")] string Nombre,
    [property: JsonPropertyName("descripcion")] string Descripcion);

// Fila del listado general: recibo + TUPA al que pertenece.
public sealed record ReciboListado(
    [property: JsonPropertyName("id_tupa")] int IdTupa,
    [property: JsonPropertyName("tramite")] string Tramite,
    [property: JsonPropertyName("recibo")] Recibo Recibo);

public sealed record ConsultaResponse(
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("mensaje")] string Mensaje,
    [property: JsonPropertyName("dato")] IReadOnlyList<Recibo> Dato,
    [property: JsonPropertyName("codigo")] int Codigo);

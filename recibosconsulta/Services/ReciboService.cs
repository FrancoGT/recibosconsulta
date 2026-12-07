using recibosconsulta.Data;
using recibosconsulta.Models;
namespace recibosconsulta.Services;

public sealed class ReciboService(IReciboRepository repository)
{
    public async Task<ConsultaResponse> ConsultarAsync(int idTupa, string numeroRecibo, CancellationToken cancellationToken)
    {
        var datos = await repository.FindAsync(idTupa, numeroRecibo, cancellationToken);
        return new("true", datos.Count == 0 ? "No se encontraron recibos" : "Se procedio correctamente la consulta", datos, 1);
    }

    public Task<IReadOnlyList<ReciboListado>> ListarAsync(CancellationToken cancellationToken) =>
        repository.ListAsync(cancellationToken);
}

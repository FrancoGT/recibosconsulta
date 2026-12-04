using recibosconsulta.Models;
namespace recibosconsulta.Data;

public interface IReciboRepository
{
    Task<IReadOnlyList<Recibo>> FindAsync(int idTupa, string numeroRecibo, CancellationToken cancellationToken);
}

using KbRestaurador.Dominio;
using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Curaduria;

/// <summary>Marca o desmarca un proceso como presente en el acervo, en una transacción (FR-022).</summary>
public sealed class MarcarAcervo
{
    private readonly BaseDeDatos _base;

    public MarcarAcervo(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    /// <returns>Éxito (también si ya estaba así), o Falla en español si el proceso no existe o no se pudo guardar.</returns>
    public Resultado Ejecutar(int idProceso, bool presente) => throw new NotImplementedException();
}

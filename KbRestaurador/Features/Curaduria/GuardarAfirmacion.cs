using KbRestaurador.Dominio;
using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Curaduria;

/// <summary>Clasifica un par proceso-valor con su fuente (FR-017, FR-018, FR-020).</summary>
public sealed class GuardarAfirmacion
{
    private readonly BaseDeDatos _base;

    public GuardarAfirmacion(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    public Resultado Ejecutar(int idProceso, int idValor, Clasificacion clasificacion, Fuente fuente) =>
        throw new NotImplementedException();
}

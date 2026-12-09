using KbRestaurador.Dominio;
using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Curaduria;

/// <summary>Pasa un par a sin datos: borra su afirmación (FR-018).</summary>
public sealed class RetirarAfirmacion
{
    private readonly BaseDeDatos _base;

    public RetirarAfirmacion(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    public Resultado Ejecutar(int idProceso, int idValor) => throw new NotImplementedException();
}

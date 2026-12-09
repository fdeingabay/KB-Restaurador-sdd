using KbRestaurador.Dominio;
using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Validacion;

/// <summary>Borra una obra y sus observaciones (FR-029).</summary>
public sealed class BorrarObra
{
    private readonly BaseDeDatos _base;

    public BorrarObra(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    public Resultado Ejecutar(int idObra) => throw new NotImplementedException();
}

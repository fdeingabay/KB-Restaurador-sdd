using KbRestaurador.Dominio;
using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Validacion;

/// <summary>Alta si Id es nulo, edición si no: obra y observaciones en una transacción (FR-027, FR-028).</summary>
public sealed class GuardarObra
{
    private readonly BaseDeDatos _base;

    public GuardarObra(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    public Resultado<int> Ejecutar(ObraEditada obra) => throw new NotImplementedException();
}

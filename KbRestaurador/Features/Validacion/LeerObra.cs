using KbRestaurador.Dominio;
using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Validacion;

/// <summary>Una obra guardada. Una obra inexistente es ArgumentException.</summary>
public sealed class LeerObra
{
    private readonly BaseDeDatos _base;

    public LeerObra(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    public ObraDeControl Ejecutar(int idObra) => throw new NotImplementedException();
}

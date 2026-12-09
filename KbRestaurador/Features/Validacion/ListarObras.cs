using KbRestaurador.Dominio;
using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Validacion;

/// <summary>Obras del conjunto ordenadas por identificador.</summary>
public sealed class ListarObras
{
    private readonly BaseDeDatos _base;

    public ListarObras(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    public IReadOnlyList<ObraResumida> Ejecutar() => throw new NotImplementedException();
}

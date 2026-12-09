using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Validacion;

/// <summary>Obras del conjunto ordenadas por identificador (comparación exacta), con su proceso dictaminado.</summary>
public sealed class ListarObras
{
    private readonly BaseDeDatos _base;

    public ListarObras(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    public IReadOnlyList<ObraResumida> Ejecutar() => _base.Leer(c => Lecturas.Filas(c, """
            SELECT o.id, o.identificador, p.nombre
            FROM obra o JOIN proceso p ON p.id = o.proceso_id
            ORDER BY o.identificador
            """, l => new ObraResumida(l.GetInt32(0), l.GetString(1), l.GetString(2))));
}

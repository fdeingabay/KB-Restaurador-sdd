using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Validacion;

/// <summary>Una obra guardada, para editarla; los valores en el orden de la ficha.</summary>
public sealed class LeerObra
{
    private readonly BaseDeDatos _base;

    public LeerObra(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    /// <exception cref="ArgumentException">La obra no existe.</exception>
    public ObraDeControl Ejecutar(int idObra) => _base.Leer(c =>
    {
        var obra = Lecturas.Filas(c, "SELECT identificador, proceso_id FROM obra WHERE id = $id",
                l => (Identificador: l.GetString(0), Proceso: l.GetInt32(1)), ("$id", idObra))
            .Cast<(string Identificador, int Proceso)?>()
            .SingleOrDefault()
            ?? throw new ArgumentException($"La obra {idObra} no existe.", nameof(idObra));

        var valores = Lecturas.Observaciones(c).GetValueOrDefault(idObra) ?? [];
        return new ObraDeControl(idObra, obra.Identificador, obra.Proceso, valores);
    });
}

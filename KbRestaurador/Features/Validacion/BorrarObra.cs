using KbRestaurador.Dominio;
using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Validacion;

/// <summary>Borra una obra y, en la misma transacción, sus observaciones (FR-029).</summary>
public sealed class BorrarObra
{
    private readonly BaseDeDatos _base;

    public BorrarObra(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    /// <summary>Si la obra ya no estaba, no hace nada.</summary>
    public Resultado Ejecutar(int idObra) => _base.Guardar((c, t) =>
    {
        using var comando = c.CreateCommand();
        comando.Transaction = t;
        comando.CommandText = "DELETE FROM obra WHERE id = $id";
        comando.Parameters.AddWithValue("$id", idObra);
        comando.ExecuteNonQuery();
    });
}

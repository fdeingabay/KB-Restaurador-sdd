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

    /// <summary>Si el par ya estaba sin datos, no hace nada.</summary>
    public Resultado Ejecutar(int idProceso, int idValor) =>
        _base.Guardar((c, t) =>
        {
            using var comando = c.CreateCommand();
            comando.Transaction = t;
            comando.CommandText = "DELETE FROM afirmacion WHERE proceso_id = $proceso AND valor_id = $valor";
            comando.Parameters.AddWithValue("$proceso", idProceso);
            comando.Parameters.AddWithValue("$valor", idValor);
            comando.ExecuteNonQuery();
        });
}

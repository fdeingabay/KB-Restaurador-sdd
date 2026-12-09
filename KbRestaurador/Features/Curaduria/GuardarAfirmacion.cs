using KbRestaurador.Dominio;
using KbRestaurador.Externos.Atlas;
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

    /// <remarks>
    /// Con fuente <see cref="Fuente.Atlas"/> remite a la instantánea y al recurso de búsqueda del valor.
    /// Una justificación vacía o solo con espacios se guarda nula. Reemplaza la afirmación vigente del par.
    /// </remarks>
    public Resultado Ejecutar(int idProceso, int idValor, Clasificacion clasificacion, Fuente fuente)
    {
        var (existeProceso, nombreValor, recursoDeBusqueda) = _base.Leer(c =>
        {
            using var comando = c.CreateCommand();
            comando.CommandText = """
                SELECT EXISTS (SELECT 1 FROM proceso WHERE id = $proceso),
                       (SELECT nombre FROM valor WHERE id = $valor),
                       (SELECT id FROM recurso WHERE url = $url)
                """;
            comando.Parameters.AddWithValue("$proceso", idProceso);
            comando.Parameters.AddWithValue("$valor", idValor);
            comando.Parameters.AddWithValue("$url", ClienteAtlas.UrlBusqueda(idValor));
            using var lector = comando.ExecuteReader();
            lector.Read();
            return (lector.GetBoolean(0),
                lector.IsDBNull(1) ? null : lector.GetString(1),
                lector.IsDBNull(2) ? (long?)null : lector.GetInt64(2));
        });

        if (!existeProceso)
            return Resultado.Falla("El proceso no está en los datos del Atlas.");
        var validacion = ValidacionAfirmacion.Validar(nombreValor, clasificacion, fuente);
        if (!validacion.EsExito)
            return validacion;
        if (fuente is Fuente.Atlas && recursoDeBusqueda is null)
            return Resultado.Falla("No se encontró la búsqueda de ese valor en la instantánea: no se puede citar el Atlas.");

        var justificacion = fuente is Fuente.Criterio { Justificacion: var texto } && !string.IsNullOrWhiteSpace(texto)
            ? texto
            : null;

        return _base.Guardar((c, t) =>
        {
            using var comando = c.CreateCommand();
            comando.Transaction = t;
            comando.CommandText = """
                INSERT INTO afirmacion (proceso_id, valor_id, clasificacion, fuente, justificacion, instantanea_id, recurso_id)
                VALUES ($proceso, $valor, $clasificacion, $fuente, $justificacion,
                        CASE WHEN $recurso IS NULL THEN NULL ELSE (SELECT instantanea_id FROM recurso WHERE id = $recurso) END,
                        $recurso)
                ON CONFLICT (proceso_id, valor_id) DO UPDATE SET
                    clasificacion = excluded.clasificacion,
                    fuente = excluded.fuente,
                    justificacion = excluded.justificacion,
                    instantanea_id = excluded.instantanea_id,
                    recurso_id = excluded.recurso_id
                """;
            comando.Parameters.AddWithValue("$proceso", idProceso);
            comando.Parameters.AddWithValue("$valor", idValor);
            comando.Parameters.AddWithValue("$clasificacion", CodigosAfirmacion.Codigo(clasificacion));
            comando.Parameters.AddWithValue("$fuente",
                fuente is Fuente.Atlas ? CodigosAfirmacion.FuenteAtlas : CodigosAfirmacion.FuenteCriterio);
            comando.Parameters.AddWithValue("$justificacion", (object?)justificacion ?? DBNull.Value);
            comando.Parameters.AddWithValue("$recurso", fuente is Fuente.Atlas ? recursoDeBusqueda! : DBNull.Value);
            comando.ExecuteNonQuery();
        });
    }
}

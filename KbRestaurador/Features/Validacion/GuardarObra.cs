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

    /// <returns>El id de la obra, o Falla con los errores de <see cref="ValidacionObra"/> sin tocar la base.</returns>
    public Resultado<int> Ejecutar(ObraEditada obra)
    {
        ArgumentNullException.ThrowIfNull(obra);

        var (obras, procesos, valores) = _base.Leer(c => (
            Lecturas.Filas(c, "SELECT identificador, id FROM obra", l => (l.GetString(0), l.GetInt32(1)))
                .ToDictionary(o => o.Item1, o => o.Item2, StringComparer.Ordinal),
            Lecturas.Filas(c, "SELECT id FROM proceso", l => l.GetInt32(0)).ToHashSet(),
            Lecturas.Valores(c).ToDictionary(v => v.Id, v => v.Nombre)));

        if (obra.Id is int existente && !obras.ContainsValue(existente))
            return Resultado<int>.Falla("La obra ya no está en el conjunto de control.");

        var validacion = ValidacionObra.Validar(obra, obras, procesos, valores);
        if (!validacion.EsExito)
            return Resultado<int>.Falla(validacion.Mensaje!);

        var id = obra.Id ?? 0;
        var guardado = _base.Guardar((c, t) =>
        {
            using (var comando = c.CreateCommand())
            {
                comando.Transaction = t;
                comando.Parameters.AddWithValue("$identificador", obra.Identificador);
                comando.Parameters.AddWithValue("$proceso", obra.IdProceso!.Value);
                if (obra.Id is null)
                {
                    comando.CommandText = "INSERT INTO obra (identificador, proceso_id) VALUES ($identificador, $proceso) RETURNING id";
                    id = Convert.ToInt32(comando.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
                }
                else
                {
                    comando.CommandText = "UPDATE obra SET identificador = $identificador, proceso_id = $proceso WHERE id = $id";
                    comando.Parameters.AddWithValue("$id", id);
                    comando.ExecuteNonQuery();
                }
            }

            using (var borrar = c.CreateCommand())
            {
                borrar.Transaction = t;
                borrar.CommandText = "DELETE FROM observacion WHERE obra_id = $id";
                borrar.Parameters.AddWithValue("$id", id);
                borrar.ExecuteNonQuery();
            }

            using var insertar = c.CreateCommand();
            insertar.Transaction = t;
            insertar.CommandText = "INSERT INTO observacion (obra_id, valor_id) VALUES ($obra, $valor)";
            var parametroValor = insertar.Parameters.Add("$valor", Microsoft.Data.Sqlite.SqliteType.Integer);
            insertar.Parameters.AddWithValue("$obra", id);
            foreach (var valor in obra.Valores.Distinct())
            {
                parametroValor.Value = valor;
                insertar.ExecuteNonQuery();
            }
        });

        return guardado.EsExito ? Resultado<int>.Exito(id) : Resultado<int>.Falla(guardado.Mensaje!);
    }
}

using KbRestaurador.Dominio;
using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Vocabulario;

/// <summary>Carga, cambia o quita el término en español de un valor del vocabulario (FR-012).</summary>
public sealed class GuardarTermino
{
    private readonly BaseDeDatos _base;

    public GuardarTermino(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    /// <summary>Vacío o solo espacios quita el término; si no, se guarda tal como se escribió.</summary>
    public Resultado Ejecutar(int idValor, string? termino)
    {
        var nombre = _base.Leer(c =>
        {
            using var comando = c.CreateCommand();
            comando.CommandText = "SELECT nombre FROM valor WHERE id = $valor";
            comando.Parameters.AddWithValue("$valor", idValor);
            return comando.ExecuteScalar() as string;
        });
        if (nombre is null)
            return Resultado.Falla("El valor no está en los datos del Atlas.");
        if (!ValidacionAfirmacion.EsVocabulario(nombre))
            return Resultado.Falla("«Unknown» no lleva término en español: no es parte del vocabulario.");

        var normalizado = TerminoEspanol.Normalizar(termino);
        return _base.Guardar((c, t) =>
        {
            using var comando = c.CreateCommand();
            comando.Transaction = t;
            comando.Parameters.AddWithValue("$valor", idValor);
            if (normalizado is null)
            {
                comando.CommandText = "DELETE FROM termino_espanol WHERE valor_id = $valor";
            }
            else
            {
                comando.CommandText = """
                    INSERT INTO termino_espanol (valor_id, termino) VALUES ($valor, $termino)
                    ON CONFLICT (valor_id) DO UPDATE SET termino = excluded.termino
                    """;
                comando.Parameters.AddWithValue("$termino", normalizado);
            }

            comando.ExecuteNonQuery();
        });
    }
}

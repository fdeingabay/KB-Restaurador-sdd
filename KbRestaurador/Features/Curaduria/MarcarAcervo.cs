using KbRestaurador.Dominio;
using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Curaduria;

/// <summary>Marca o desmarca un proceso como presente en el acervo, en una transacción (FR-022).</summary>
public sealed class MarcarAcervo
{
    private readonly BaseDeDatos _base;

    public MarcarAcervo(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    /// <returns>Éxito (también si ya estaba así), o Falla en español si el proceso no existe o no se pudo guardar.</returns>
    public Resultado Ejecutar(int idProceso, bool presente)
    {
        var existe = _base.Leer(c =>
        {
            using var comando = c.CreateCommand();
            comando.CommandText = "SELECT EXISTS (SELECT 1 FROM proceso WHERE id = $id)";
            comando.Parameters.AddWithValue("$id", idProceso);
            return Convert.ToInt64(comando.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture) == 1;
        });
        if (!existe)
            return Resultado.Falla("El proceso no está en los datos del Atlas.");

        return _base.Guardar((c, t) =>
        {
            using var comando = c.CreateCommand();
            comando.Transaction = t;
            comando.CommandText = presente
                ? "INSERT INTO marca_acervo (proceso_id) VALUES ($id) ON CONFLICT (proceso_id) DO NOTHING"
                : "DELETE FROM marca_acervo WHERE proceso_id = $id";
            comando.Parameters.AddWithValue("$id", idProceso);
            comando.ExecuteNonQuery();
        });
    }
}

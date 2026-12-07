using System.IO;
using KbRestaurador.Dominio;
using Microsoft.Data.Sqlite;

namespace KbRestaurador.Infrastructure;

/// <summary>
/// Base <c>kb.sqlite</c> en WAL con <c>synchronous=FULL</c> y claves foráneas; una transacción por
/// guardado (research R-07; FR-037, FR-038).
/// </summary>
/// <remarks>
/// Una sola conexión abierta durante toda la vida de la aplicación, sin pool: al cerrar se hace el
/// checkpoint y el archivo queda libre para copiar la carpeta. Los accesos se serializan con un
/// candado porque la ingesta corre fuera del hilo de la interfaz.
/// </remarks>
public sealed class BaseDeDatos : IDisposable
{
    private const string MensajeFallaGuardado =
        "No se pudo guardar el cambio; lo que ya estaba guardado se conserva. " +
        "Revisá que haya espacio libre en el disco y volvé a intentarlo.";

    private readonly Lock _candado = new();
    private SqliteConnection? _conexion;

    public BaseDeDatos(string rutaDatos)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rutaDatos);

        var cadena = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(rutaDatos, "kb.sqlite"),
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false,
        }.ToString();

        var conexion = new SqliteConnection(cadena);
        try
        {
            conexion.Open();
            Ejecutar(conexion, "PRAGMA journal_mode = WAL");
            Ejecutar(conexion, "PRAGMA synchronous = FULL");
            Ejecutar(conexion, "PRAGMA foreign_keys = ON");
            Migraciones.Aplicar(conexion);
        }
        catch
        {
            conexion.Dispose();
            throw;
        }

        _conexion = conexion;
    }

    public T Leer<T>(Func<SqliteConnection, T> consulta)
    {
        ArgumentNullException.ThrowIfNull(consulta);
        lock (_candado)
        {
            return consulta(Conexion);
        }
    }

    /// <summary>
    /// Ejecuta <paramref name="escritura"/> en una transacción. Si falla la base o el disco, revierte
    /// y devuelve una falla con mensaje para el restaurador; nada queda a medias.
    /// </summary>
    public Resultado Guardar(Action<SqliteConnection, SqliteTransaction> escritura)
    {
        ArgumentNullException.ThrowIfNull(escritura);
        lock (_candado)
        {
            var conexion = Conexion;
            using var transaccion = conexion.BeginTransaction();
            try
            {
                escritura(conexion, transaccion);
                transaccion.Commit();
                return Resultado.Exito();
            }
            catch (Exception ex) when (ex is SqliteException or IOException)
            {
                transaccion.Rollback();
                return Resultado.Falla($"{MensajeFallaGuardado} ({ex.Message})");
            }
        }
    }

    /// <summary>Hace el checkpoint del WAL y cierra: el <c>.sqlite</c> queda solo (research R-07).</summary>
    public void Dispose()
    {
        lock (_candado)
        {
            if (_conexion is null)
                return;

            try
            {
                Ejecutar(_conexion, "PRAGMA wal_checkpoint(TRUNCATE)");
            }
            finally
            {
                _conexion.Dispose();
                _conexion = null;
            }
        }
    }

    private SqliteConnection Conexion =>
        _conexion ?? throw new ObjectDisposedException(nameof(BaseDeDatos));

    private static void Ejecutar(SqliteConnection conexion, string sql)
    {
        using var comando = conexion.CreateCommand();
        comando.CommandText = sql;
        comando.ExecuteNonQuery();
    }
}

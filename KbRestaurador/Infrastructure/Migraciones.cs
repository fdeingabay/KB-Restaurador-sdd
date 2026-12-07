using Microsoft.Data.Sqlite;

namespace KbRestaurador.Infrastructure;

/// <summary>
/// Esquema de la base como SQL embebido, versionado con <c>PRAGMA user_version</c>
/// (data-model.md, research R-07). La migración N lleva la base de la versión N-1 a la N.
/// </summary>
public static class Migraciones
{
    private static readonly string[] Scripts =
    [
        // v1: esquema inicial (data-model.md).
        """
        CREATE TABLE instantanea (
            id            INTEGER PRIMARY KEY CHECK (id = 1),
            estado        TEXT    NOT NULL CHECK (estado IN ('en_curso', 'completa')),
            iniciada_en   TEXT    NOT NULL,
            completada_en TEXT    NULL,
            CHECK ((estado = 'completa') = (completada_en IS NOT NULL))
        );

        CREATE TABLE recurso (
            id             INTEGER PRIMARY KEY,
            instantanea_id INTEGER NOT NULL REFERENCES instantanea (id),
            url            TEXT    NOT NULL UNIQUE,
            sha256         TEXT    NOT NULL,
            tamano         INTEGER NOT NULL,
            descargado_en  TEXT    NOT NULL,
            orden          INTEGER NOT NULL
        );

        CREATE TABLE faceta (
            id             INTEGER PRIMARY KEY,
            instantanea_id INTEGER NOT NULL REFERENCES instantanea (id),
            recurso_id     INTEGER NOT NULL REFERENCES recurso (id),
            nombre         TEXT    NOT NULL,
            orden          INTEGER NOT NULL
        );

        CREATE TABLE valor (
            id             INTEGER PRIMARY KEY,
            faceta_id      INTEGER NOT NULL REFERENCES faceta (id),
            instantanea_id INTEGER NOT NULL REFERENCES instantanea (id),
            recurso_id     INTEGER NOT NULL REFERENCES recurso (id),
            nombre         TEXT    NOT NULL,
            orden          INTEGER NOT NULL
        );

        CREATE TABLE seccion (
            id             INTEGER PRIMARY KEY,
            instantanea_id INTEGER NOT NULL REFERENCES instantanea (id),
            recurso_id     INTEGER NOT NULL REFERENCES recurso (id),
            nombre         TEXT    NOT NULL,
            orden          INTEGER NOT NULL
        );

        CREATE TABLE tipo (
            id             INTEGER PRIMARY KEY,
            seccion_id     INTEGER NOT NULL REFERENCES seccion (id),
            instantanea_id INTEGER NOT NULL REFERENCES instantanea (id),
            recurso_id     INTEGER NOT NULL REFERENCES recurso (id),
            nombre         TEXT    NOT NULL,
            orden          INTEGER NOT NULL
        );

        CREATE TABLE proceso (
            id             INTEGER PRIMARY KEY,
            tipo_id        INTEGER NOT NULL REFERENCES tipo (id),
            instantanea_id INTEGER NOT NULL REFERENCES instantanea (id),
            recurso_id     INTEGER NOT NULL REFERENCES recurso (id),
            nombre         TEXT    NOT NULL,
            orden          INTEGER NOT NULL
        );

        CREATE TABLE especimen (
            id             INTEGER PRIMARY KEY,
            proceso_id     INTEGER NOT NULL REFERENCES proceso (id),
            instantanea_id INTEGER NOT NULL REFERENCES instantanea (id),
            recurso_id     INTEGER NOT NULL REFERENCES recurso (id),
            nombre         TEXT    NOT NULL,
            orden          INTEGER NOT NULL
        );

        CREATE TABLE matriz (
            valor_id       INTEGER NOT NULL REFERENCES valor (id),
            especimen_id   INTEGER NOT NULL REFERENCES especimen (id),
            instantanea_id INTEGER NOT NULL REFERENCES instantanea (id),
            recurso_id     INTEGER NOT NULL REFERENCES recurso (id),
            PRIMARY KEY (valor_id, especimen_id)
        );

        CREATE TABLE termino_espanol (
            valor_id INTEGER PRIMARY KEY REFERENCES valor (id),
            termino  TEXT    NOT NULL
        );

        CREATE TABLE afirmacion (
            proceso_id     INTEGER NOT NULL REFERENCES proceso (id),
            valor_id       INTEGER NOT NULL REFERENCES valor (id),
            clasificacion  TEXT    NOT NULL CHECK (clasificacion IN ('tipico', 'posible', 'excluyente')),
            fuente         TEXT    NOT NULL CHECK (fuente IN ('atlas', 'criterio')),
            justificacion  TEXT    NULL,
            instantanea_id INTEGER NULL REFERENCES instantanea (id),
            recurso_id     INTEGER NULL REFERENCES recurso (id),
            PRIMARY KEY (proceso_id, valor_id),
            CHECK ((fuente = 'atlas' AND recurso_id IS NOT NULL AND instantanea_id IS NOT NULL AND justificacion IS NULL)
                OR (fuente = 'criterio' AND recurso_id IS NULL AND instantanea_id IS NULL))
        );

        CREATE TABLE marca_acervo (
            proceso_id INTEGER PRIMARY KEY REFERENCES proceso (id)
        );

        CREATE TABLE obra (
            id            INTEGER PRIMARY KEY AUTOINCREMENT,
            identificador TEXT    NOT NULL UNIQUE,
            proceso_id    INTEGER NOT NULL REFERENCES proceso (id)
        );

        CREATE TABLE observacion (
            obra_id  INTEGER NOT NULL REFERENCES obra (id) ON DELETE CASCADE,
            valor_id INTEGER NOT NULL REFERENCES valor (id),
            PRIMARY KEY (obra_id, valor_id)
        );

        CREATE TABLE sesion (
            clave TEXT PRIMARY KEY,
            valor TEXT NOT NULL
        );
        """,
    ];

    public static int UltimaVersion => Scripts.Length;

    /// <summary>
    /// Aplica las migraciones pendientes, cada una en su transacción junto con su
    /// <c>user_version</c>: un corte a mitad no deja una versión a medias.
    /// </summary>
    public static void Aplicar(SqliteConnection conexion)
    {
        var actual = Convert.ToInt32(Escalar(conexion, null, "PRAGMA user_version"));
        if (actual > UltimaVersion)
            throw new InvalidOperationException(
                $"La base fue creada por una versión más nueva de la aplicación (esquema {actual}; esta conoce hasta {UltimaVersion}).");

        for (var version = actual + 1; version <= UltimaVersion; version++)
        {
            using var transaccion = conexion.BeginTransaction();
            Ejecutar(conexion, transaccion, Scripts[version - 1]);
            Ejecutar(conexion, transaccion, $"PRAGMA user_version = {version}");
            transaccion.Commit();
        }
    }

    private static void Ejecutar(SqliteConnection conexion, SqliteTransaction transaccion, string sql)
    {
        using var comando = conexion.CreateCommand();
        comando.Transaction = transaccion;
        comando.CommandText = sql;
        comando.ExecuteNonQuery();
    }

    private static object? Escalar(SqliteConnection conexion, SqliteTransaction? transaccion, string sql)
    {
        using var comando = conexion.CreateCommand();
        comando.Transaction = transaccion;
        comando.CommandText = sql;
        return comando.ExecuteScalar();
    }
}

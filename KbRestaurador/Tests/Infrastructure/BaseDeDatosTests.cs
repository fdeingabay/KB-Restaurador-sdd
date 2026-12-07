using System.IO;
using KbRestaurador.Dominio;
using KbRestaurador.Infrastructure;
using KbRestaurador.Tests.Soporte;
using Microsoft.Data.Sqlite;

namespace KbRestaurador.Tests.Infrastructure;

/// <summary>
/// Base SQLite: durabilidad, migraciones, esquema v1 de data-model.md y una transacción por
/// guardado (research R-07; FR-037, FR-038).
/// </summary>
public sealed class BaseDeDatosTests : IDisposable
{
    private readonly CarpetaTemporal _temporal = new();
    private BaseDeDatos _base;

    public BaseDeDatosTests()
    {
        try
        {
            _base = new BaseDeDatos(_temporal.Ruta);
        }
        catch
        {
            // Si el constructor falla, xUnit no llama a Dispose: la carpeta se libera acá.
            _temporal.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        _base.Dispose();
        _temporal.Dispose();
    }

    private static readonly string[] TablasDelModelo =
    [
        "afirmacion", "especimen", "faceta", "instantanea", "marca_acervo", "matriz", "obra",
        "observacion", "proceso", "recurso", "seccion", "sesion", "termino_espanol", "tipo", "valor",
    ];

    // ---- Apertura y durabilidad ----

    [Fact]
    public void Abre_kb_sqlite_en_la_carpeta_de_datos()
    {
        Assert.True(File.Exists(Path.Combine(_temporal.Ruta, "kb.sqlite")));
    }

    [Fact]
    public void Queda_en_modo_WAL_con_synchronous_FULL_y_claves_foraneas()
    {
        Assert.Equal("wal", _base.Leer(c => Escalar<string>(c, "PRAGMA journal_mode")));
        Assert.Equal(2L, _base.Leer(c => Escalar<long>(c, "PRAGMA synchronous")));
        Assert.Equal(1L, _base.Leer(c => Escalar<long>(c, "PRAGMA foreign_keys")));
    }

    // ---- Migraciones ----

    [Fact]
    public void Las_migraciones_dejan_user_version_en_la_ultima_version()
    {
        Assert.True(Migraciones.UltimaVersion >= 1);
        Assert.Equal((long)Migraciones.UltimaVersion, _base.Leer(c => Escalar<long>(c, "PRAGMA user_version")));
    }

    [Fact]
    public void Reabrir_no_reaplica_las_migraciones()
    {
        CargarDatosMinimos();

        Reabrir();

        Assert.Equal((long)Migraciones.UltimaVersion, _base.Leer(c => Escalar<long>(c, "PRAGMA user_version")));
        Assert.Equal(1L, _base.Leer(c => Escalar<long>(c, "SELECT COUNT(*) FROM proceso")));
    }

    [Fact]
    public void Existen_las_15_tablas_del_modelo()
    {
        var tablas = _base.Leer(c => Lista(c,
            "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name"));

        Assert.Equal(TablasDelModelo, tablas);
    }

    // ---- Restricciones del esquema ----

    [Fact]
    public void Rechaza_una_instantanea_con_id_distinto_de_1()
    {
        var resultado = _base.Guardar((c, t) => Ejecutar(c, t,
            "INSERT INTO instantanea (id, estado, iniciada_en) VALUES (2, 'en_curso', '2026-01-01T00:00:00Z')"));

        Assert.False(resultado.EsExito);
        Assert.Equal(0L, _base.Leer(c => Escalar<long>(c, "SELECT COUNT(*) FROM instantanea")));
    }

    [Theory]
    [InlineData("'atlas'", "NULL", "1", "1")]
    [InlineData("'criterio'", "NULL", "NULL", "NULL")]
    [InlineData("'criterio'", "'Se ve en lupa.'", "NULL", "NULL")]
    public void Acepta_afirmaciones_validas(string fuente, string justificacion, string instantanea, string recurso)
    {
        CargarDatosMinimos();

        var resultado = InsertarAfirmacion("'tipico'", fuente, justificacion, instantanea, recurso);

        Assert.True(resultado.EsExito, resultado.Mensaje);
        Assert.Equal(1L, _base.Leer(c => Escalar<long>(c, "SELECT COUNT(*) FROM afirmacion")));
    }

    [Theory]
    [InlineData("'otra'", "'criterio'", "NULL", "NULL", "NULL")]       // clasificación fuera de la lista
    [InlineData("'tipico'", "NULL", "NULL", "NULL", "NULL")]           // fuente nula
    [InlineData("'tipico'", "'otra'", "NULL", "NULL", "NULL")]         // fuente fuera de la lista
    [InlineData("'tipico'", "'atlas'", "NULL", "1", "NULL")]           // atlas sin recurso
    [InlineData("'tipico'", "'atlas'", "NULL", "NULL", "1")]           // atlas sin instantánea
    [InlineData("'tipico'", "'atlas'", "'Por criterio.'", "1", "1")]   // atlas con justificación
    [InlineData("'tipico'", "'criterio'", "NULL", "NULL", "1")]        // criterio con recurso
    public void Rechaza_afirmaciones_invalidas(
        string clasificacion, string fuente, string justificacion, string instantanea, string recurso)
    {
        CargarDatosMinimos();

        var resultado = InsertarAfirmacion(clasificacion, fuente, justificacion, instantanea, recurso);

        Assert.False(resultado.EsExito);
        Assert.Equal(0L, _base.Leer(c => Escalar<long>(c, "SELECT COUNT(*) FROM afirmacion")));
    }

    [Fact]
    public void Rechaza_una_obra_con_identificador_repetido()
    {
        CargarDatosMinimos();
        Assert.True(_base.Guardar((c, t) => Ejecutar(c, t,
            "INSERT INTO obra (identificador, proceso_id) VALUES ('Obra 1', 10)")).EsExito);

        var resultado = _base.Guardar((c, t) => Ejecutar(c, t,
            "INSERT INTO obra (identificador, proceso_id) VALUES ('Obra 1', 10)"));

        Assert.False(resultado.EsExito);
        Assert.Equal(1L, _base.Leer(c => Escalar<long>(c, "SELECT COUNT(*) FROM obra")));
    }

    [Fact]
    public void Borrar_una_obra_borra_sus_observaciones()
    {
        CargarDatosMinimos();
        Assert.True(_base.Guardar((c, t) => Ejecutar(c, t,
            "INSERT INTO obra (id, identificador, proceso_id) VALUES (1, 'Obra 1', 10);" +
            "INSERT INTO observacion (obra_id, valor_id) VALUES (1, 100)")).EsExito);

        var resultado = _base.Guardar((c, t) => Ejecutar(c, t, "DELETE FROM obra WHERE id = 1"));

        Assert.True(resultado.EsExito, resultado.Mensaje);
        Assert.Equal(0L, _base.Leer(c => Escalar<long>(c, "SELECT COUNT(*) FROM observacion")));
    }

    // ---- Una transacción por guardado ----

    [Fact]
    public void Una_transaccion_que_falla_a_mitad_no_deja_nada()
    {
        CargarDatosMinimos();

        var resultado = _base.Guardar((c, t) =>
        {
            Ejecutar(c, t, "INSERT INTO marca_acervo (proceso_id) VALUES (10)");
            Ejecutar(c, t, "INSERT INTO obra (identificador, proceso_id) VALUES ('Obra 1', 999)"); // FK inexistente
        });

        Assert.False(resultado.EsExito);
        Assert.False(string.IsNullOrWhiteSpace(resultado.Mensaje));
        Assert.Equal(0L, _base.Leer(c => Escalar<long>(c, "SELECT COUNT(*) FROM marca_acervo")));
        Assert.Equal(0L, _base.Leer(c => Escalar<long>(c, "SELECT COUNT(*) FROM obra")));
    }

    // ---- Ayudas ----

    private void Reabrir()
    {
        _base.Dispose();
        _base = new BaseDeDatos(_temporal.Ruta);
    }

    /// <summary>Instantánea, recurso, faceta 31 con el valor 100 y el proceso 10 (sección 1, tipo 1).</summary>
    private void CargarDatosMinimos()
    {
        var resultado = _base.Guardar((c, t) => Ejecutar(c, t, """
            INSERT INTO instantanea (id, estado, iniciada_en, completada_en)
                VALUES (1, 'completa', '2026-01-01T00:00:00Z', '2026-01-01T00:10:00Z');
            INSERT INTO recurso (id, instantanea_id, url, sha256, tamano, descargado_en, orden)
                VALUES (1, 1, 'https://www.rit.edu/ipi/graphicsatlas/api/images/filters',
                        '0000000000000000000000000000000000000000000000000000000000000000', 10,
                        '2026-01-01T00:00:01Z', 0);
            INSERT INTO faceta (id, instantanea_id, recurso_id, nombre, orden)
                VALUES (31, 1, 1, 'Primary Support', 0);
            INSERT INTO valor (id, faceta_id, instantanea_id, recurso_id, nombre, orden)
                VALUES (100, 31, 1, 1, 'Paper', 0);
            INSERT INTO seccion (id, instantanea_id, recurso_id, nombre, orden)
                VALUES (1, 1, 1, 'Sección', 0);
            INSERT INTO tipo (id, seccion_id, instantanea_id, recurso_id, nombre, orden)
                VALUES (1, 1, 1, 1, 'Tipo', 0);
            INSERT INTO proceso (id, tipo_id, instantanea_id, recurso_id, nombre, orden)
                VALUES (10, 1, 1, 1, 'Proceso', 0);
            """));

        Assert.True(resultado.EsExito, resultado.Mensaje);
    }

    private Resultado InsertarAfirmacion(
        string clasificacion, string fuente, string justificacion, string instantanea, string recurso) =>
        _base.Guardar((c, t) => Ejecutar(c, t, $"""
            INSERT INTO afirmacion
                (proceso_id, valor_id, clasificacion, fuente, justificacion, instantanea_id, recurso_id)
            VALUES (10, 100, {clasificacion}, {fuente}, {justificacion}, {instantanea}, {recurso})
            """));

    private static void Ejecutar(SqliteConnection conexion, SqliteTransaction transaccion, string sql)
    {
        using var comando = conexion.CreateCommand();
        comando.Transaction = transaccion;
        comando.CommandText = sql;
        comando.ExecuteNonQuery();
    }

    private static T Escalar<T>(SqliteConnection conexion, string sql)
    {
        using var comando = conexion.CreateCommand();
        comando.CommandText = sql;
        return (T)comando.ExecuteScalar()!;
    }

    private static string[] Lista(SqliteConnection conexion, string sql)
    {
        using var comando = conexion.CreateCommand();
        comando.CommandText = sql;
        using var lector = comando.ExecuteReader();
        var nombres = new List<string>();
        while (lector.Read())
            nombres.Add(lector.GetString(0));
        return [.. nombres];
    }
}

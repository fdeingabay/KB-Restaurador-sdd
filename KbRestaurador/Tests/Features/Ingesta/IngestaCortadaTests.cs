using System.IO;
using System.Net;
using KbRestaurador.Features.Ingesta;
using KbRestaurador.Tests.Soporte;
using static KbRestaurador.Tests.Soporte.EntornoIngesta;

namespace KbRestaurador.Tests.Features.Ingesta;

/// <summary>
/// Corte: la ingesta se detiene sin reintentar, avisa que se puede volver a iniciar y conserva lo
/// ya guardado (FR-007a, FR-037; research R-03). Volver a iniciarla termina en una instantánea fiel.
/// </summary>
public sealed class IngestaCortadaTests : IDisposable
{
    private readonly EntornoIngesta _entorno = new();

    public void Dispose() => _entorno.Dispose();

    /// <summary>Búsqueda que falla: el recurso 21, después de filters, el catálogo y 18 búsquedas guardadas.</summary>
    private const int ValorQueFalla = 75;

    private static readonly string UrlQueFalla = HandlerAtlasFalso.UrlBusqueda(ValorQueFalla);

    public enum Corte
    {
        Error500,
        Error429,
        Error403,
        Redireccion302,
        Red,
        TiempoAgotado,
    }

    [Theory]
    [InlineData(Corte.Error500)]
    [InlineData(Corte.Error429)]
    [InlineData(Corte.Error403)]
    [InlineData(Corte.Redireccion302)]
    [InlineData(Corte.Red)]
    [InlineData(Corte.TiempoAgotado)]
    public async Task Una_falla_del_pedido_corta_la_ingesta_y_conserva_lo_descargado(Corte corte)
    {
        _entorno.ServirReales();
        switch (corte)
        {
            case Corte.Error500: _entorno.Atlas.ResponderCodigo(UrlQueFalla, HttpStatusCode.InternalServerError); break;
            case Corte.Error429: _entorno.Atlas.ResponderCodigo(UrlQueFalla, HttpStatusCode.TooManyRequests); break;
            case Corte.Error403: _entorno.Atlas.ResponderCodigo(UrlQueFalla, HttpStatusCode.Forbidden); break;
            case Corte.Redireccion302: _entorno.Atlas.ResponderCodigo(UrlQueFalla, HttpStatusCode.Found, "https://otro.example/x"); break;
            case Corte.Red: _entorno.Atlas.FallarRed(UrlQueFalla); break;
            case Corte.TiempoAgotado: _entorno.Atlas.Demorar(UrlQueFalla, TimeSpan.FromSeconds(31)); break;
        }

        var fin = await _entorno.Ejecutar();

        VerificarCorte(fin, UrlQueFalla);
        _entorno.Atlas.QuitarFallas();
        await VerificarQueVolverAIniciarCompleta();
    }

    [Fact]
    public async Task Cancelar_corta_la_ingesta_y_conserva_lo_descargado()
    {
        _entorno.ServirReales().Atlas.Demorar(UrlQueFalla, TimeSpan.FromMinutes(10));
        using var cancelacion = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

        var tarea = _entorno.Ingerir.Ejecutar(null, cancelacion.Token);
        await _entorno.Reloj.AvanzarMientrasNo(() => _entorno.Atlas.Pedidos.Any(p => p.Url == UrlQueFalla));
        await cancelacion.CancelAsync();
        var fin = await _entorno.Reloj.AvanzarHasta(tarea);

        VerificarCorte(fin, UrlQueFalla);
        _entorno.Atlas.QuitarFallas();
        await VerificarQueVolverAIniciarCompleta();
    }

    [Fact]
    public async Task Una_falla_al_escribir_en_la_carpeta_de_datos_corta_la_ingesta_y_conserva_lo_guardado()
    {
        _entorno.ServirReales();
        // Simula un disco lleno al guardar el recurso 21 (la búsqueda del valor 75): falla su fila.
        Assert.True(_entorno.Base.Guardar((c, t) => Ejecutar(c, t, """
            CREATE TRIGGER disco_lleno BEFORE INSERT ON recurso
            WHEN (SELECT COUNT(*) FROM recurso) >= 20
            BEGIN SELECT RAISE(ABORT, 'falla simulada'); END
            """)).EsExito);

        var fin = await _entorno.Ejecutar();

        VerificarCorte(fin, UrlQueFalla);
        Assert.True(_entorno.Base.Guardar((c, t) => Ejecutar(c, t, "DROP TRIGGER disco_lleno")).EsExito);
        await VerificarQueVolverAIniciarCompleta();
    }

    // ---- Verificaciones comunes ----

    /// <summary>
    /// <c>Cortada</c> con aviso de que se puede volver a iniciar; el pedido que falló no se repitió;
    /// la instantánea sigue en curso con los 20 recursos anteriores, cada uno con su archivo.
    /// </summary>
    private void VerificarCorte(FinDeIngesta fin, string urlQueFallo)
    {
        var cortada = Assert.IsType<FinDeIngesta.Cortada>(fin);
        Assert.StartsWith("Se cortó la descarga", cortada.Mensaje);
        Assert.Contains("volver a iniciar", cortada.Mensaje);

        Assert.Single(_entorno.Atlas.Pedidos, p => p.Url == urlQueFallo);
        Assert.Equal(1L, _entorno.Contar("SELECT COUNT(*) FROM instantanea WHERE estado = 'en_curso' AND completada_en IS NULL"));
        Assert.Equal(20L, _entorno.Contar("SELECT COUNT(*) FROM recurso"));
        Assert.Equal(0L, _entorno.Contar($"SELECT COUNT(*) FROM recurso WHERE url = '{urlQueFallo}'"));
        foreach (var fila in _entorno.Filas("SELECT sha256 FROM recurso"))
            Assert.True(File.Exists(Path.Combine(_entorno.RutaRecursos, $"{fila[0]}.json")));
        Assert.IsType<EstadoDeIngesta.EnCurso>(_entorno.Estado.Leer());
    }

    /// <summary>
    /// Volver a llamar a <c>Ingerir</c> termina en una instantánea fiel (AC-03, AC-05) y una sola fila
    /// de <c>instantanea</c>. No se exige cuántos pedidos hace: en US5 reanuda en vez de empezar de cero.
    /// </summary>
    private async Task VerificarQueVolverAIniciarCompleta()
    {
        var fin = await _entorno.Ejecutar();

        Assert.IsType<FinDeIngesta.Completa>(fin);
        Assert.Equal(1L, _entorno.Contar("SELECT COUNT(*) FROM instantanea"));
        Assert.Equal(37L, _entorno.Contar("SELECT COUNT(*) FROM recurso"));
        Assert.Equal(35L, _entorno.Contar("SELECT COUNT(*) FROM valor"));
        Assert.Equal(232L, _entorno.Contar("SELECT COUNT(*) FROM especimen"));

        // AC-03: la matriz de cada valor es exactamente su búsqueda.
        foreach (var valor in FacetasDe(Path.Combine(Reales, "filters.json")).SelectMany(f => f.Valores))
        {
            var esperados = ArbolDe(Path.Combine(Reales, $"process-search-{valor.Id}.json")).Select(f => (long)f.Especimen!.Value).Order();
            var registrados = _entorno.Filas($"SELECT especimen_id FROM matriz WHERE valor_id = {valor.Id}").Select(r => (long)r[0]!).Order();
            Assert.Equal(esperados, registrados);
        }

        // AC-05: todo dato importado remite a la instantánea y a un recurso registrado.
        foreach (var tabla in new[] { "faceta", "valor", "seccion", "tipo", "proceso", "especimen", "matriz" })
            Assert.Equal(0L, _entorno.Contar($"""
                SELECT COUNT(*) FROM {tabla} d
                WHERE NOT EXISTS (SELECT 1 FROM instantanea i WHERE i.id = d.instantanea_id)
                   OR NOT EXISTS (SELECT 1 FROM recurso r WHERE r.id = d.recurso_id AND r.instantanea_id = d.instantanea_id)
                """));
        foreach (var fila in _entorno.Filas("SELECT sha256 FROM recurso"))
            Assert.True(File.Exists(Path.Combine(_entorno.RutaRecursos, $"{fila[0]}.json")));
    }

    private static void Ejecutar(Microsoft.Data.Sqlite.SqliteConnection c, Microsoft.Data.Sqlite.SqliteTransaction t, string sql)
    {
        using var comando = c.CreateCommand();
        comando.Transaction = t;
        comando.CommandText = sql;
        comando.ExecuteNonQuery();
    }
}

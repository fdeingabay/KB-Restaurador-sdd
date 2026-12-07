using System.IO;
using System.Net;
using KbRestaurador.Externos.Atlas;
using KbRestaurador.Tests.Soporte;
using Microsoft.Extensions.Time.Testing;

namespace KbRestaurador.Tests.Externos.Atlas;

/// <summary>
/// Cliente del Atlas: solo tres direcciones, bytes tal como llegan y clasificación de fallas
/// (research R-02, R-03, R-14).
/// </summary>
public sealed class ClienteAtlasTests : IDisposable
{
    private const int MiB = 1024 * 1024;

    private readonly FakeTimeProvider _reloj = new(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));
    private readonly HandlerAtlasFalso _atlas;
    private readonly ClienteAtlas _cliente;

    public ClienteAtlasTests()
    {
        _atlas = new HandlerAtlasFalso(_reloj).ServirCarpeta(Reales);
        _cliente = new ClienteAtlas(_atlas, _reloj);
    }

    public void Dispose() => _cliente.Dispose();

    private static string Reales => Path.Combine(AppContext.BaseDirectory, "Fixtures", "Atlas", "Reales");

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // ---- Direcciones ----

    [Fact]
    [Trait("AC", "AC-48")]
    public void Solo_conoce_las_tres_direcciones_del_Atlas()
    {
        Assert.Equal("https://www.rit.edu/ipi/graphicsatlas/api/images/filters", ClienteAtlas.UrlFilters);
        Assert.Equal("https://www.rit.edu/ipi/graphicsatlas/api/images/sections/with-relations", ClienteAtlas.UrlCatalogo);
        Assert.Equal("https://www.rit.edu/ipi/graphicsatlas/api/images/process-search?items=75", ClienteAtlas.UrlBusqueda(75));
    }

    [Fact]
    [Trait("AC", "AC-48")]
    public async Task Cada_metodo_pide_su_direccion_y_devuelve_los_bytes_tal_como_llegaron()
    {
        var filters = await _cliente.Filters(Ct);
        var catalogo = await _cliente.SectionsWithRelations(Ct);
        var busqueda = await _cliente.ProcessSearch(75, Ct);

        Assert.Equal(
            [ClienteAtlas.UrlFilters, ClienteAtlas.UrlCatalogo, ClienteAtlas.UrlBusqueda(75)],
            _atlas.Pedidos.Select(p => p.Url));
        Assert.Equal(File.ReadAllBytes(Path.Combine(Reales, "filters.json")), Assert.IsType<RespuestaAtlas.Bytes>(filters).Contenido);
        Assert.Equal(File.ReadAllBytes(Path.Combine(Reales, "sections-with-relations.json")), Assert.IsType<RespuestaAtlas.Bytes>(catalogo).Contenido);
        Assert.Equal(File.ReadAllBytes(Path.Combine(Reales, "process-search-75.json")), Assert.IsType<RespuestaAtlas.Bytes>(busqueda).Contenido);
    }

    // ---- Redirecciones ----

    [Theory]
    [InlineData(HttpStatusCode.MovedPermanently)]
    [InlineData(HttpStatusCode.Found)]
    [InlineData(HttpStatusCode.TemporaryRedirect)]
    [Trait("AC", "AC-48")]
    public async Task Una_redireccion_es_corte_sin_pedir_el_Location(HttpStatusCode codigo)
    {
        _atlas.ResponderCodigo(ClienteAtlas.UrlFilters, codigo, "https://otro.example/filters");

        var respuesta = await _cliente.Filters(Ct);

        var corte = Assert.IsType<RespuestaAtlas.Corte>(respuesta);
        Assert.Contains(((int)codigo).ToString(), corte.Motivo);
        Assert.Equal([ClienteAtlas.UrlFilters], _atlas.Pedidos.Select(p => p.Url));
    }

    // ---- Códigos de error ----

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Gone)]
    [Trait("AC", "AC-55")]
    public async Task Un_404_o_410_es_inexistente(HttpStatusCode codigo)
    {
        _atlas.ResponderCodigo(ClienteAtlas.UrlBusqueda(75), codigo);

        var respuesta = await _cliente.ProcessSearch(75, Ct);

        Assert.Equal(new RespuestaAtlas.Inexistente(ClienteAtlas.UrlBusqueda(75)), respuesta);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task Otros_4xx_y_los_5xx_son_corte_con_el_codigo(HttpStatusCode codigo)
    {
        _atlas.ResponderCodigo(ClienteAtlas.UrlCatalogo, codigo);

        var respuesta = await _cliente.SectionsWithRelations(Ct);

        var corte = Assert.IsType<RespuestaAtlas.Corte>(respuesta);
        Assert.Contains(((int)codigo).ToString(), corte.Motivo);
    }

    [Fact]
    public async Task Una_falla_de_red_es_corte()
    {
        _atlas.FallarRed(ClienteAtlas.UrlFilters);

        var respuesta = await _cliente.Filters(Ct);

        Assert.IsType<RespuestaAtlas.Corte>(respuesta);
    }

    // ---- Tiempo de espera y cancelación ----

    [Fact]
    public async Task Mas_de_30_segundos_es_corte()
    {
        _atlas.Demorar(ClienteAtlas.UrlFilters, TimeSpan.FromSeconds(31));

        var respuesta = await _reloj.AvanzarHasta(_cliente.Filters(Ct));

        Assert.IsType<RespuestaAtlas.Corte>(respuesta);
    }

    [Fact]
    public async Task Menos_de_30_segundos_no_es_corte()
    {
        _atlas.Demorar(ClienteAtlas.UrlFilters, TimeSpan.FromSeconds(29));

        var respuesta = await _reloj.AvanzarHasta(_cliente.Filters(Ct));

        Assert.IsType<RespuestaAtlas.Bytes>(respuesta);
    }

    [Fact]
    public async Task La_cancelacion_es_corte()
    {
        using var cancelacion = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        _atlas.Demorar(ClienteAtlas.UrlFilters, TimeSpan.FromSeconds(10));

        var tarea = _cliente.Filters(cancelacion.Token);
        await cancelacion.CancelAsync();
        var respuesta = await tarea;

        Assert.IsType<RespuestaAtlas.Corte>(respuesta);
    }

    // ---- Tamaño ----

    [Fact]
    [Trait("AC", "AC-55")]
    public async Task Mas_de_32_MiB_es_demasiado_grande_sin_leerlo_entero()
    {
        _atlas.ServirCuerpoGrande(ClienteAtlas.UrlCatalogo, 40L * MiB);

        var respuesta = await _cliente.SectionsWithRelations(Ct);

        Assert.Equal(new RespuestaAtlas.DemasiadoGrande(ClienteAtlas.UrlCatalogo), respuesta);
        Assert.True(_atlas.BytesLeidosDelCuerpoGrande < 33L * MiB, $"Leyó {_atlas.BytesLeidosDelCuerpoGrande} bytes.");
    }

    [Fact]
    public async Task Exactamente_32_MiB_se_acepta()
    {
        _atlas.ServirCuerpoGrande(ClienteAtlas.UrlCatalogo, 32L * MiB);

        var respuesta = await _cliente.SectionsWithRelations(Ct);

        Assert.Equal(32 * MiB, Assert.IsType<RespuestaAtlas.Bytes>(respuesta).Contenido.Length);
    }
}

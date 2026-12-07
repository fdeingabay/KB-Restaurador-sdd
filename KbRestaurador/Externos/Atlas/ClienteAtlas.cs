using System.IO;
using System.Net.Http;

namespace KbRestaurador.Externos.Atlas;

/// <summary>
/// Único cliente HTTP de la aplicación (research R-14): tres direcciones fijas del Atlas, sin seguir
/// redirecciones, 30 s de tiempo de espera y hasta 32 MiB por recurso (research R-02, R-03).
/// </summary>
public sealed class ClienteAtlas : IDisposable
{
    public const string UrlBase = "https://www.rit.edu/ipi/graphicsatlas/api/images/";

    /// <summary>Límite de tamaño por recurso (research R-02).</summary>
    public const int TamanoMaximo = 32 * 1024 * 1024;

    /// <summary>Tiempo de espera por pedido (research R-03).</summary>
    public static readonly TimeSpan TiempoDeEspera = TimeSpan.FromSeconds(30);

    private readonly HttpClient _http;
    private readonly TimeProvider _reloj;

    public ClienteAtlas(TimeProvider reloj)
        : this(new SocketsHttpHandler { AllowAutoRedirect = false }, reloj)
    {
    }

    /// <summary>Para tests: usa <paramref name="handler"/> en lugar de la red.</summary>
    public ClienteAtlas(HttpMessageHandler handler, TimeProvider reloj)
    {
        ArgumentNullException.ThrowIfNull(handler);
        ArgumentNullException.ThrowIfNull(reloj);
        // El tiempo de espera se mide con el reloj inyectado, no con HttpClient.Timeout.
        _http = new HttpClient(handler, disposeHandler: true) { Timeout = Timeout.InfiniteTimeSpan };
        _reloj = reloj;
    }

    public static string UrlFilters => UrlBase + "filters";

    public static string UrlCatalogo => UrlBase + "sections/with-relations";

    public static string UrlBusqueda(int idValor) => $"{UrlBase}process-search?items={idValor}";

    public Task<RespuestaAtlas> Filters(CancellationToken ct) => Pedir(UrlFilters, ct);

    public Task<RespuestaAtlas> SectionsWithRelations(CancellationToken ct) => Pedir(UrlCatalogo, ct);

    public Task<RespuestaAtlas> ProcessSearch(int idValor, CancellationToken ct) => Pedir(UrlBusqueda(idValor), ct);

    public void Dispose() => _http.Dispose();

    private async Task<RespuestaAtlas> Pedir(string url, CancellationToken ct)
    {
        using var espera = new CancellationTokenSource(TiempoDeEspera, _reloj);
        using var enlazado = CancellationTokenSource.CreateLinkedTokenSource(ct, espera.Token);
        try
        {
            using var respuesta = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, enlazado.Token);
            var codigo = (int)respuesta.StatusCode;

            if (codigo is 404 or 410)
                return new RespuestaAtlas.Inexistente(url);
            if (codigo is >= 300 and < 400)
                return new RespuestaAtlas.Corte($"el Atlas respondió de una forma inesperada (código {codigo})");
            if (codigo == 429)
                return new RespuestaAtlas.Corte($"el Atlas pidió esperar antes de seguir (código {codigo})");
            if (codigo >= 500)
                return new RespuestaAtlas.Corte($"el Atlas tuvo un problema y no respondió (código {codigo})");
            if (codigo is < 200 or >= 300)
                return new RespuestaAtlas.Corte($"el Atlas rechazó el pedido (código {codigo})");

            if (respuesta.Content.Headers.ContentLength > TamanoMaximo)
                return new RespuestaAtlas.DemasiadoGrande(url);

            await using var flujo = await respuesta.Content.ReadAsStreamAsync(enlazado.Token);
            var contenido = await LeerHastaElLimite(flujo, enlazado.Token);
            return contenido is null
                ? new RespuestaAtlas.DemasiadoGrande(url)
                : new RespuestaAtlas.Bytes(contenido);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return new RespuestaAtlas.Corte("se canceló la descarga");
        }
        catch (OperationCanceledException) when (espera.IsCancellationRequested)
        {
            return new RespuestaAtlas.Corte($"el Atlas no respondió en {TiempoDeEspera.TotalSeconds:0} segundos");
        }
        catch (HttpRequestException ex)
        {
            return new RespuestaAtlas.Corte($"no se pudo conectar con el Atlas ({ex.Message})");
        }
        catch (IOException ex)
        {
            return new RespuestaAtlas.Corte($"se perdió la conexión con el Atlas ({ex.Message})");
        }
    }

    /// <summary>Lee el flujo entero, o devuelve <c>null</c> apenas pasa de <see cref="TamanoMaximo"/>.</summary>
    private static async Task<byte[]?> LeerHastaElLimite(Stream flujo, CancellationToken ct)
    {
        using var destino = new MemoryStream();
        var bufer = new byte[81920];
        int leidos;
        while ((leidos = await flujo.ReadAsync(bufer, ct)) > 0)
        {
            if (destino.Length + leidos > TamanoMaximo)
                return null;
            destino.Write(bufer, 0, leidos);
        }

        return destino.ToArray();
    }
}

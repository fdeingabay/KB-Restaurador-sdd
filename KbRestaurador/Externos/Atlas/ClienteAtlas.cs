using System.Net.Http;

namespace KbRestaurador.Externos.Atlas;

/// <summary>
/// Único cliente HTTP de la aplicación (research R-14): tres direcciones fijas del Atlas, sin seguir
/// redirecciones, 30 s de tiempo de espera y hasta 32 MiB por recurso.
/// </summary>
public sealed class ClienteAtlas : IDisposable
{
    public ClienteAtlas(TimeProvider reloj)
    {
        _ = reloj;
    }

    /// <summary>Para tests: usa <paramref name="handler"/> en lugar de la red.</summary>
    public ClienteAtlas(HttpMessageHandler handler, TimeProvider reloj)
    {
        _ = (handler, reloj);
    }

    public static string UrlFilters => throw new NotImplementedException();

    public static string UrlCatalogo => throw new NotImplementedException();

    public static string UrlBusqueda(int idValor) => throw new NotImplementedException();

    public Task<RespuestaAtlas> Filters(CancellationToken ct) => throw new NotImplementedException();

    public Task<RespuestaAtlas> SectionsWithRelations(CancellationToken ct) => throw new NotImplementedException();

    public Task<RespuestaAtlas> ProcessSearch(int idValor, CancellationToken ct) => throw new NotImplementedException();

    public void Dispose()
    {
    }
}

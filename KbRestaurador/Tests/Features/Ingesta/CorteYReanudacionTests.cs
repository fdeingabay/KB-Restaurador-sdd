using System.Net;
using KbRestaurador.Features.Ingesta;
using KbRestaurador.Tests.Soporte;

namespace KbRestaurador.Tests.Features.Ingesta;

/// <summary>
/// Cada corte detiene la ingesta sin seguir redirecciones ni reintentar, avisa que se puede volver a
/// iniciar y, al reiniciar, reanuda como en AC-06 (AC-54, FR-007a).
/// </summary>
public sealed class CorteYReanudacionTests : IDisposable
{
    /// <summary>La búsqueda del valor 75 es el recurso 21: quedan 20 guardados.</summary>
    private static readonly string UrlQueFalla = HandlerAtlasFalso.UrlBusqueda(75);

    private const string Location = "https://otro.example/redireccion";

    private readonly EntornoIngesta _entorno = new();

    public void Dispose() => _entorno.Dispose();

    public enum Corte
    {
        Error500,
        Redireccion302,
        Error403,
        SinRespuesta,
        TiempoAgotado,
    }

    [Theory]
    [Trait("AC", "AC-54")]
    [InlineData(Corte.Error500)]
    [InlineData(Corte.Redireccion302)]
    [InlineData(Corte.Error403)]
    [InlineData(Corte.SinRespuesta)]
    [InlineData(Corte.TiempoAgotado)]
    public async Task El_corte_se_detiene_sin_seguir_ni_repetir_y_al_reiniciar_reanuda(Corte corte)
    {
        _entorno.ServirReales();
        switch (corte)
        {
            case Corte.Error500: _entorno.Atlas.ResponderCodigo(UrlQueFalla, HttpStatusCode.InternalServerError); break;
            case Corte.Redireccion302: _entorno.Atlas.ResponderCodigo(UrlQueFalla, HttpStatusCode.Found, Location); break;
            case Corte.Error403: _entorno.Atlas.ResponderCodigo(UrlQueFalla, HttpStatusCode.Forbidden); break;
            case Corte.SinRespuesta: _entorno.Atlas.FallarRed(UrlQueFalla); break;
            case Corte.TiempoAgotado: _entorno.Atlas.Demorar(UrlQueFalla, TimeSpan.FromSeconds(31)); break;
        }

        var cortada = Assert.IsType<FinDeIngesta.Cortada>(await _entorno.Ejecutar());

        Assert.Contains("volver a iniciar", cortada.Mensaje);
        Assert.Single(_entorno.Atlas.Pedidos, p => p.Url == UrlQueFalla);
        Assert.DoesNotContain(_entorno.Atlas.Pedidos, p => p.Url == Location);
        Assert.Equal(UrlQueFalla, _entorno.Atlas.Pedidos[^1].Url);
        Assert.Equal(new EstadoDeIngesta.EnCurso(20, 37), _entorno.Estado.Leer());

        _entorno.Atlas.QuitarFallas();
        var guardadas = _entorno.Filas("SELECT url FROM recurso").Select(f => (string)f[0]!).ToHashSet();
        var pedidosAntes = _entorno.Atlas.Pedidos.Count;
        var (fin, progresos) = await _entorno.EjecutarConProgreso();

        Assert.IsType<FinDeIngesta.Completa>(fin);
        Assert.Equal(new ProgresoIngesta(20, 37), progresos[0]);
        Assert.Equal(Enumerable.Range(20, 18), progresos.Select(p => p.Descargados));
        var nuevos = _entorno.Atlas.Pedidos.Skip(pedidosAntes).Select(p => p.Url).ToList();
        Assert.Equal(UrlQueFalla, nuevos[0]);
        Assert.Equal(17, nuevos.Count);
        Assert.DoesNotContain(nuevos, guardadas.Contains);
        Assert.Equal(37L, _entorno.Contar("SELECT COUNT(*) FROM recurso"));
    }
}

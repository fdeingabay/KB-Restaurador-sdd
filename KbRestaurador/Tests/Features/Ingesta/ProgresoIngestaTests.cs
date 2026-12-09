using System.IO;
using System.Net;
using KbRestaurador.Features.Ingesta;
using KbRestaurador.Tests.Soporte;
using static KbRestaurador.Tests.Soporte.EntornoIngesta;

namespace KbRestaurador.Tests.Features.Ingesta;

/// <summary>Progreso de la ingesta y estado en curso (FR-008, AC-07).</summary>
public sealed class ProgresoIngestaTests : IDisposable
{
    private readonly EntornoIngesta _entorno = new();

    public void Dispose() => _entorno.Dispose();

    [Fact]
    [Trait("AC", "AC-07")]
    public async Task Informa_el_inicio_sin_total_y_despues_de_cada_pedido_hasta_37_de_37()
    {
        _entorno.ServirReales();

        var (fin, progresos) = await _entorno.EjecutarConProgreso();

        Assert.IsType<FinDeIngesta.Completa>(fin);
        Assert.Equal(
            [new ProgresoIngesta(0, null), .. Enumerable.Range(1, 37).Select(n => new ProgresoIngesta(n, 37))],
            progresos);
        Assert.Equal(_entorno.Atlas.Pedidos.Count + 1, progresos.Count);
    }

    [Fact]
    [Trait("AC", "AC-07")]
    public async Task El_total_es_2_mas_los_valores_de_filters_incluidos_los_Unknown()
    {
        _entorno.ServirSintetico();
        var valores = FacetasDe(Path.Combine(Sintetico("Minimo"), "filters.json")).SelectMany(f => f.Valores).ToList();
        Assert.Contains(valores, v => v.Nombre == "Unknown");
        var total = 2 + valores.Count;

        var (fin, progresos) = await _entorno.EjecutarConProgreso();

        Assert.IsType<FinDeIngesta.Completa>(fin);
        Assert.Equal(new ProgresoIngesta(total, total), progresos[^1]);
        Assert.All(progresos.Skip(1), p => Assert.Equal(total, p.Total));
    }

    [Fact]
    public async Task Si_la_ingesta_se_interrumpe_el_progreso_llega_hasta_lo_ultimo_guardado()
    {
        _entorno.ServirReales().Atlas.ResponderCodigo(HandlerAtlasFalso.UrlCatalogo, HttpStatusCode.NotFound);

        var (fin, progresos) = await _entorno.EjecutarConProgreso();

        Assert.IsType<FinDeIngesta.Interrumpida>(fin);
        Assert.Equal([new ProgresoIngesta(0, null), new ProgresoIngesta(1, 37)], progresos);
    }

    [Fact]
    public async Task Sin_ingesta_el_estado_es_sin_instantanea_y_al_terminar_completa()
    {
        Assert.IsType<EstadoDeIngesta.SinInstantanea>(_entorno.Estado.Leer());

        Assert.IsType<FinDeIngesta.Completa>(await _entorno.ServirReales().Ejecutar());

        Assert.IsType<EstadoDeIngesta.Completa>(_entorno.Estado.Leer());
    }

    [Theory]
    [Trait("AC", "AC-07")]
    [InlineData(1, 0, null)]
    [InlineData(2, 1, 37)]
    [InlineData(21, 20, 37)]
    public async Task Tras_un_corte_el_estado_es_en_curso_con_lo_descargado_y_el_total(int recursoQueFalla, int descargados, int? total)
    {
        var url = recursoQueFalla switch
        {
            1 => HandlerAtlasFalso.UrlFilters,
            2 => HandlerAtlasFalso.UrlCatalogo,
            _ => HandlerAtlasFalso.UrlBusqueda(75),
        };
        _entorno.ServirReales().Atlas.ResponderCodigo(url, HttpStatusCode.ServiceUnavailable);

        Assert.IsType<FinDeIngesta.Cortada>(await _entorno.Ejecutar());

        Assert.Equal(new EstadoDeIngesta.EnCurso(descargados, total), _entorno.Estado.Leer());
        _entorno.Reabrir();
        Assert.Equal(new EstadoDeIngesta.EnCurso(descargados, total), _entorno.Estado.Leer());
    }
}

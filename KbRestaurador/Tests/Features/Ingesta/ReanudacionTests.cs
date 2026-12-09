using System.IO;
using System.Net;
using KbRestaurador.Features.Ingesta;
using KbRestaurador.Tests.Soporte;
using static KbRestaurador.Tests.Soporte.EntornoIngesta;

namespace KbRestaurador.Tests.Features.Ingesta;

/// <summary>
/// Reanudar una ingesta cortada (FR-006, AC-06, AC-50; research R-06): arranca en lo ya guardado,
/// no repide nada, limpia los restos y revalida desde disco lo guardado.
/// </summary>
public sealed class ReanudacionTests : IDisposable
{
    private const int Total = 37;

    private readonly EntornoIngesta _entorno = new();

    public void Dispose() => _entorno.Dispose();

    /// <summary>URL del recurso número <paramref name="numero"/> (desde 1) en el orden de la ingesta.</summary>
    private static string UrlDelRecurso(int numero) => numero switch
    {
        1 => HandlerAtlasFalso.UrlFilters,
        2 => HandlerAtlasFalso.UrlCatalogo,
        _ => HandlerAtlasFalso.UrlBusqueda(FacetasDe(Path.Combine(Reales, "filters.json")).SelectMany(f => f.Valores).ElementAt(numero - 3).Id),
    };

    /// <summary>Corta la ingesta con un 500 en el recurso N + 1: quedan N guardados.</summary>
    private async Task CortarTras(int guardados)
    {
        _entorno.ServirReales().Atlas.ResponderCodigo(UrlDelRecurso(guardados + 1), HttpStatusCode.InternalServerError);
        Assert.IsType<FinDeIngesta.Cortada>(await _entorno.Ejecutar());
        Assert.Equal(guardados, _entorno.Contar("SELECT COUNT(*) FROM recurso"));
        _entorno.Atlas.QuitarFallas();
    }

    private HashSet<string> UrlsGuardadas() =>
        _entorno.Filas("SELECT url FROM recurso").Select(f => (string)f[0]!).ToHashSet();

    [Theory]
    [Trait("AC", "AC-06")]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(20)]
    [InlineData(36)]
    public async Task Al_reanudar_arranca_en_N_no_repide_lo_guardado_sube_de_a_1_y_termina_en_37(int n)
    {
        await CortarTras(n);
        var guardadas = UrlsGuardadas();
        var pedidosAntes = _entorno.Atlas.Pedidos.Count;

        var (fin, progresos) = await _entorno.EjecutarConProgreso();

        Assert.IsType<FinDeIngesta.Completa>(fin);
        Assert.Equal(new ProgresoIngesta(n, n >= 1 ? Total : null), progresos[0]);
        Assert.Equal(Enumerable.Range(n, Total - n + 1), progresos.Select(p => p.Descargados));
        Assert.All(progresos.Skip(1), p => Assert.Equal(Total, p.Total));
        var nuevos = _entorno.Atlas.Pedidos.Skip(pedidosAntes).Select(p => p.Url).ToList();
        Assert.Equal(Total - n, nuevos.Count);
        Assert.Equal(UrlDelRecurso(n + 1), nuevos[0]);
        Assert.DoesNotContain(nuevos, guardadas.Contains);
        Assert.Equal(nuevos.Count, nuevos.Distinct().Count());
        Assert.Equal(Total, _entorno.Contar("SELECT COUNT(*) FROM recurso"));
    }

    [Fact]
    [Trait("AC", "AC-06")]
    public async Task Reanudar_conserva_las_filas_ya_guardadas_y_su_orden()
    {
        await CortarTras(20);
        var antes = _entorno.Filas("SELECT id, url, sha256, orden, descargado_en FROM recurso ORDER BY id").Select(f => string.Join("|", f)).ToList();

        Assert.IsType<FinDeIngesta.Completa>(await _entorno.Ejecutar());

        var despues = _entorno.Filas("SELECT id, url, sha256, orden, descargado_en FROM recurso ORDER BY id").Select(f => string.Join("|", f)).ToList();
        Assert.Equal(antes, despues.Take(20));
        Assert.Equal(Enumerable.Range(0, Total).Select(i => (long)i), _entorno.Filas("SELECT orden FROM recurso ORDER BY orden").Select(f => (long)f[0]!));
    }

    [Fact]
    public async Task Al_reanudar_borra_los_temporales_y_los_archivos_sin_fila()
    {
        await CortarTras(20);
        File.WriteAllText(Path.Combine(_entorno.RutaRecursos, "a-medio-escribir.json.tmp"), "{");
        File.WriteAllText(Path.Combine(_entorno.RutaRecursos, new string('0', 64) + ".json"), "{}");

        Assert.IsType<FinDeIngesta.Completa>(await _entorno.Ejecutar());

        var esperados = _entorno.Filas("SELECT DISTINCT sha256 FROM recurso").Select(f => $"{f[0]}.json").Order();
        Assert.Equal(esperados, _entorno.ArchivosEnRecursos());
    }

    public enum Dano
    {
        ContenidoCambiado,
        ArchivoBorrado,
    }

    [Theory]
    [InlineData(Dano.ContenidoCambiado, 1)]
    [InlineData(Dano.ContenidoCambiado, 2)]
    [InlineData(Dano.ContenidoCambiado, 15)]
    [InlineData(Dano.ArchivoBorrado, 2)]
    public async Task Un_recurso_guardado_que_no_cierra_al_revalidarlo_interrumpe_y_descarta_todo(Dano dano, int numero)
    {
        await CortarTras(20);
        var sha = (string)_entorno.Filas($"SELECT sha256 FROM recurso WHERE url = '{UrlDelRecurso(numero)}'").Single()[0]!;
        var archivo = Path.Combine(_entorno.RutaRecursos, $"{sha}.json");
        if (dano == Dano.ContenidoCambiado)
            File.WriteAllText(archivo, "[]");
        else
            File.Delete(archivo);
        var pedidosAntes = _entorno.Atlas.Pedidos.Count;

        var fin = await _entorno.Ejecutar();

        var interrumpida = Assert.IsType<FinDeIngesta.Interrumpida>(fin);
        Assert.StartsWith("La descarga se interrumpió", interrumpida.Mensaje);
        Assert.Equal(pedidosAntes, _entorno.Atlas.Pedidos.Count);
        Assert.Equal(0L, _entorno.Contar("SELECT COUNT(*) FROM recurso"));
        Assert.Equal(0L, _entorno.Contar("SELECT COUNT(*) FROM instantanea"));
        Assert.Empty(_entorno.ArchivosEnRecursos());

        // FR-007: el intento siguiente empieza de cero y termina completo.
        Assert.IsType<FinDeIngesta.Completa>(await _entorno.Ejecutar());
        Assert.Equal(Total, _entorno.Atlas.Pedidos.Count - pedidosAntes);
    }

    [Theory]
    [Trait("AC", "AC-50")]
    [InlineData(0)]
    [InlineData(20)]
    public async Task El_primer_pedido_del_nuevo_intento_espera_1_s_y_los_siguientes_tambien(int n)
    {
        await CortarTras(n);
        var inicio = _entorno.Reloj.GetUtcNow();
        var pedidosAntes = _entorno.Atlas.Pedidos.Count;

        Assert.IsType<FinDeIngesta.Completa>(await _entorno.Ejecutar());

        var horas = _entorno.Atlas.Pedidos.Skip(pedidosAntes).Select(p => p.Hora).ToArray();
        Assert.True(horas[0] - inicio >= TimeSpan.FromSeconds(1), "El primer pedido del nuevo intento no esperó 1 s.");
        for (var i = 1; i < horas.Length; i++)
            Assert.True(horas[i] - horas[i - 1] >= TimeSpan.FromSeconds(1), $"Pedidos {i - 1} y {i} a menos de 1 s.");
        Assert.False(_entorno.Atlas.HuboPedidosSimultaneos);
    }

    [Fact]
    [Trait("AC", "AC-06")]
    public async Task Reabrir_la_base_entre_intentos_da_el_mismo_resultado()
    {
        await CortarTras(20);
        var guardadas = UrlsGuardadas();
        var pedidosAntes = _entorno.Atlas.Pedidos.Count;

        _entorno.Reabrir();
        var (fin, progresos) = await _entorno.EjecutarConProgreso();

        Assert.IsType<FinDeIngesta.Completa>(fin);
        Assert.Equal(new ProgresoIngesta(20, Total), progresos[0]);
        Assert.Equal(new ProgresoIngesta(Total, Total), progresos[^1]);
        Assert.DoesNotContain(_entorno.Atlas.Pedidos.Skip(pedidosAntes), p => guardadas.Contains(p.Url));
        Assert.Equal(35L, _entorno.Contar("SELECT COUNT(*) FROM valor"));
        Assert.Equal(232L, _entorno.Contar("SELECT COUNT(*) FROM especimen"));
    }
}

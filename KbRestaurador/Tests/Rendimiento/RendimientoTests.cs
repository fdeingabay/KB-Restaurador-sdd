using System.Diagnostics;
using KbRestaurador.Dominio;
using KbRestaurador.Features.Curaduria;
using KbRestaurador.Features.Ingesta;
using KbRestaurador.Features.Validacion;
using KbRestaurador.Tests.Soporte;

namespace KbRestaurador.Tests.Rendimiento;

/// <summary>
/// Guarda automática de rendimiento del núcleo (research R-11, AC-49): sobre una base completa (los
/// 1260 pares de los fixtures reales clasificados y 20 obras), 100 repeticiones de buscar, abrir
/// ficha y guardar afirmación sobre procesos distintos; falla si el p95 de alguna llega a 500 ms.
/// No mide el dibujado: la medición de aceptación es manual (quickstart.md).
/// </summary>
public sealed class RendimientoTests : IDisposable
{
    private const int Repeticiones = 100;
    private static readonly TimeSpan Limite = TimeSpan.FromMilliseconds(500);

    private readonly EntornoIngesta _entorno = new();

    public void Dispose() => _entorno.Dispose();

    [Fact]
    [Trait("AC", "AC-49")]
    public async Task Buscar_abrir_ficha_y_guardar_afirmacion_responden_en_menos_de_500_ms_en_el_p95()
    {
        Assert.IsType<FinDeIngesta.Completa>(await _entorno.ServirReales().Ejecutar());
        var baseDeDatos = _entorno.Base;
        var procesos = _entorno.Filas("SELECT id, nombre FROM proceso ORDER BY id")
            .Select(f => (Id: Convert.ToInt32(f[0]), Nombre: (string)f[1]!)).ToList();
        var vocabulario = _entorno.Filas("SELECT id FROM valor WHERE nombre <> 'Unknown' ORDER BY id")
            .Select(f => Convert.ToInt32(f[0])).ToList();
        Assert.Equal(1260, procesos.Count * vocabulario.Count);

        Clasificacion[] clasificaciones = [Clasificacion.Tipico, Clasificacion.Posible, Clasificacion.Excluyente];
        var guardar = new GuardarAfirmacion(baseDeDatos);
        var par = 0;
        foreach (var proceso in procesos)
        foreach (var valor in vocabulario)
        {
            Fuente fuente = par % 2 == 0 ? new Fuente.Atlas() : new Fuente.Criterio($"Justificación {par}");
            Assert.True(guardar.Ejecutar(proceso.Id, valor, clasificaciones[par++ % 3], fuente).EsExito);
        }

        var guardarObra = new GuardarObra(baseDeDatos);
        for (var i = 0; i < 20; i++)
        {
            var obra = new ObraEditada(null, $"OBRA-{i:00}", procesos[i].Id, [vocabulario[i], vocabulario[(i + 7) % vocabulario.Count]]);
            Assert.True(guardarObra.Ejecutar(obra).EsExito);
        }

        var listar = new ListarProcesos(baseDeDatos);
        var abrir = new AbrirFicha(baseDeDatos);

        var buscar = Medir(i =>
        {
            var texto = procesos[i % procesos.Count].Nombre[..3];
            var encontrados = listar.Ejecutar(texto, soloAcervo: false).SelectMany(s => s.Procesos).ToList();
            Assert.NotEmpty(encontrados);
            Assert.All(encontrados, p => Assert.Contains(texto, p.Nombre, StringComparison.OrdinalIgnoreCase));
        });
        var abrirFicha = Medir(i =>
        {
            var ficha = abrir.Ejecutar(procesos[i % procesos.Count].Id);
            Assert.Equal((vocabulario.Count, 0), (ficha.Cobertura.Afirmaciones, ficha.Cobertura.FacetasSinDatos));
        });
        var guardarAfirmacion = Medir(i =>
            Assert.True(guardar.Ejecutar(
                procesos[i % procesos.Count].Id, vocabulario[i % vocabulario.Count], clasificaciones[(i + 1) % 3], new Fuente.Atlas()).EsExito));

        Assert.True(buscar < Limite, $"Buscar: p95 = {buscar.TotalMilliseconds:0.0} ms");
        Assert.True(abrirFicha < Limite, $"Abrir ficha: p95 = {abrirFicha.TotalMilliseconds:0.0} ms");
        Assert.True(guardarAfirmacion < Limite, $"Guardar afirmación: p95 = {guardarAfirmacion.TotalMilliseconds:0.0} ms");
        TestContext.Current.SendDiagnosticMessage(
            $"p95: buscar {buscar.TotalMilliseconds:0.0} ms, abrir ficha {abrirFicha.TotalMilliseconds:0.0} ms, " +
            $"guardar afirmación {guardarAfirmacion.TotalMilliseconds:0.0} ms");
    }

    /// <summary>Corre la operación <see cref="Repeticiones"/> veces y devuelve el percentil 95 (rango más cercano).</summary>
    private static TimeSpan Medir(Action<int> operacion)
    {
        var tiempos = new List<TimeSpan>(Repeticiones);
        for (var i = 0; i < Repeticiones; i++)
        {
            var inicio = Stopwatch.GetTimestamp();
            operacion(i);
            tiempos.Add(Stopwatch.GetElapsedTime(inicio));
        }

        tiempos.Sort();
        return tiempos[(int)Math.Ceiling(0.95 * Repeticiones) - 1];
    }
}

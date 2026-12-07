using System.Net;
using KbRestaurador.Features.Ingesta;
using KbRestaurador.Tests.Soporte;

namespace KbRestaurador.Tests.Features.Ingesta;

/// <summary>
/// Contenido que no cierra: la ingesta se interrumpe con un mensaje que nombra el dato y descarta
/// todo lo de ese intento (FR-007; research R-03).
/// </summary>
public sealed class IngestaInterrumpidaTests : IDisposable
{
    private readonly EntornoIngesta _entorno = new();

    public void Dispose() => _entorno.Dispose();

    private static readonly string UrlBusqueda201 = HandlerAtlasFalso.UrlBusqueda(201);

    // ---- Casos por fixture ----

    [Theory]
    [Trait("AC", "AC-52")]
    [InlineData("ac52-faceta-desconocida", "43", "Mount Type")]
    [InlineData("ac52-faceta-faltante", "27", "Layer Structure – Textured")]
    public Task Una_faceta_fuera_de_la_tabla_o_faltante_interrumpe(string variante, string id, string nombre) =>
        VerificarInterrupcionPorVariante(variante, id, nombre);

    [Fact]
    [Trait("AC", "AC-53")]
    public Task Un_especimen_desconocido_interrumpe() =>
        VerificarInterrupcionPorVariante("ac53-especimen-desconocido", "9999", "Espécimen fantasma");

    [Theory]
    [Trait("AC", "AC-55")]
    [InlineData("ac55-json-invalido", "sections/with-relations")]
    [InlineData("ac55-campo-faltante", "$[0].types[1].items[1].name")]
    [InlineData("ac55-tipo-incorrecto", "$[0].image_types[0].images[1].id")]
    [InlineData("ac55-id-valor-repetido", "401")]
    [InlineData("ac55-id-especimen-repetido", "1121")]
    [InlineData("ac55-especimen-en-dos-procesos", "1111")]
    [InlineData("ac55-especimen-bajo-otro-proceso", "1111")]
    public Task Una_estructura_no_reconocida_un_id_repetido_o_un_especimen_en_dos_procesos_interrumpe(string variante, string dato) =>
        VerificarInterrupcionPorVariante(variante, dato);

    // ---- Casos por respuesta del Atlas ----

    [Theory]
    [Trait("AC", "AC-55")]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Gone)]
    public async Task Un_recurso_inexistente_interrumpe(HttpStatusCode codigo)
    {
        _entorno.ServirSintetico().Atlas.ResponderCodigo(UrlBusqueda201, codigo);

        await VerificarInterrupcion("process-search?items=201");
    }

    [Fact]
    [Trait("AC", "AC-55")]
    public async Task Un_recurso_de_mas_de_32_MiB_interrumpe()
    {
        _entorno.ServirSintetico().Atlas.ServirCuerpoGrande(UrlBusqueda201, 33L * 1024 * 1024);

        await VerificarInterrupcion("process-search?items=201");
    }

    // ---- Verificación común ----

    private async Task VerificarInterrupcionPorVariante(string variante, params string[] datos)
    {
        _entorno.ServirSintetico(variante);

        await VerificarInterrupcion(datos);
    }

    /// <summary>
    /// Termina en <c>Interrumpida</c> con un mensaje que nombra el dato, sin instantánea ni recursos;
    /// el siguiente intento, con el Atlas ya corregido, empieza de cero y termina completo.
    /// </summary>
    private async Task VerificarInterrupcion(params string[] datos)
    {
        var fin = await _entorno.Ejecutar();

        var interrumpida = Assert.IsType<FinDeIngesta.Interrumpida>(fin);
        Assert.StartsWith("La descarga se interrumpió", interrumpida.Mensaje);
        Assert.Contains("Se descartó lo descargado", interrumpida.Mensaje);
        foreach (var dato in datos)
            Assert.Contains(dato, interrumpida.Mensaje);
        Assert.Equal(0L, _entorno.Contar("SELECT COUNT(*) FROM instantanea"));
        Assert.Equal(0L, _entorno.Contar("SELECT COUNT(*) FROM recurso"));
        Assert.Empty(_entorno.ArchivosEnRecursos());
        Assert.IsType<EstadoDeIngesta.SinInstantanea>(_entorno.Estado.Leer());

        // FR-007: el siguiente intento empieza de cero.
        var pedidosAntes = _entorno.Atlas.Pedidos.Count;
        _entorno.Atlas.QuitarFallas();
        _entorno.ServirSintetico();

        var segundo = await _entorno.Ejecutar();

        Assert.IsType<FinDeIngesta.Completa>(segundo);
        Assert.Equal(HandlerAtlasFalso.UrlFilters, _entorno.Atlas.Pedidos[pedidosAntes].Url);
        Assert.Equal(1L, _entorno.Contar("SELECT COUNT(*) FROM instantanea"));
        Assert.Equal(20L, _entorno.Contar("SELECT COUNT(*) FROM recurso"));
    }
}

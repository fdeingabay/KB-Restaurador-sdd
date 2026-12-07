using System.IO;
using System.Security.Cryptography;
using KbRestaurador.Features.Ingesta;
using KbRestaurador.Tests.Soporte;
using static KbRestaurador.Tests.Soporte.EntornoIngesta;

namespace KbRestaurador.Tests.Features.Ingesta;

/// <summary>
/// Ingesta completa: los fixtures reales con el Atlas falso dan una instantánea fiel a los recursos
/// (US1; FR-001 a FR-005, FR-009, FR-010).
/// </summary>
public sealed class IngerirTests : IDisposable
{
    private readonly EntornoIngesta _entorno = new();

    public void Dispose() => _entorno.Dispose();

    private static readonly int[] Unknown = [143, 167, 71, 103, 123];

    private static string UrlBusqueda(int idValor) => HandlerAtlasFalso.UrlBusqueda(idValor);

    /// <summary>URL → (archivo, sha256, tamaño) según <c>manifiesto.tsv</c>.</summary>
    private static Dictionary<string, (string Archivo, string Sha256, long Tamano)> Manifiesto() =>
        File.ReadLines(Path.Combine(Reales, "manifiesto.tsv")).Skip(1).Where(l => l.Length > 0)
            .Select(l => l.Split('\t'))
            .ToDictionary(c => c[0], c => (c[1], c[2], long.Parse(c[3])));

    private static int[] ValoresEnOrden(string carpeta) =>
        FacetasDe(Path.Combine(carpeta, "filters.json")).SelectMany(f => f.Valores).Select(v => v.Id).ToArray();

    // ---- AC-04: una sola acción, sin otra intervención ----

    [Fact]
    [Trait("AC", "AC-04")]
    public async Task Termina_completa_con_37_pedidos_y_37_recursos()
    {
        var fin = await _entorno.ServirReales().Ejecutar();

        Assert.IsType<FinDeIngesta.Completa>(fin);
        Assert.Equal(37, _entorno.Atlas.Pedidos.Count);
        Assert.Equal(37L, _entorno.Contar("SELECT COUNT(*) FROM recurso"));
        Assert.Equal(1L, _entorno.Contar("SELECT COUNT(*) FROM instantanea WHERE estado = 'completa' AND completada_en IS NOT NULL"));
    }

    [Fact]
    [Trait("AC", "AC-04")]
    public async Task Cada_recurso_registra_su_direccion_y_una_huella_que_coincide_con_su_archivo_y_el_manifiesto()
    {
        await _entorno.ServirReales().Ejecutar();

        var manifiesto = Manifiesto();
        var recursos = _entorno.Filas("SELECT url, sha256, tamano FROM recurso");
        Assert.Equal(manifiesto.Keys.Order(), recursos.Select(r => (string)r[0]!).Order());
        foreach (var r in recursos)
        {
            var (url, sha, tamano) = ((string)r[0]!, (string)r[1]!, (long)r[2]!);
            var archivo = Path.Combine(_entorno.RutaRecursos, $"{sha}.json");
            Assert.True(File.Exists(archivo), $"Falta el archivo de {url}.");
            Assert.Equal(sha, Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(archivo))));
            Assert.Equal(manifiesto[url].Sha256, sha);
            Assert.Equal(manifiesto[url].Tamano, tamano);
        }
    }

    [Fact]
    [Trait("AC", "AC-04")]
    public async Task Los_recursos_quedan_en_el_orden_de_la_ingesta()
    {
        await _entorno.ServirReales().Ejecutar();

        string[] esperadas = [HandlerAtlasFalso.UrlFilters, HandlerAtlasFalso.UrlCatalogo, .. ValoresEnOrden(Reales).Select(UrlBusqueda)];
        Assert.Equal(esperadas, _entorno.Filas("SELECT url FROM recurso ORDER BY orden").Select(r => (string)r[0]!));
        Assert.Equal(Enumerable.Range(0, 37).Select(i => (long)i), _entorno.Filas("SELECT orden FROM recurso ORDER BY orden").Select(r => (long)r[0]!));
    }

    [Fact]
    [Trait("AC", "AC-04")]
    public async Task La_instantanea_queda_con_su_fecha()
    {
        await _entorno.ServirReales().Ejecutar();

        var completa = Assert.IsType<EstadoDeIngesta.Completa>(_entorno.Estado.Leer());
        Assert.True(completa.Fecha >= _entorno.Atlas.Pedidos[^1].Hora);
    }

    // ---- Cifras de la instantánea real (research R-01) ----

    [Fact]
    public async Task Registra_todas_las_facetas_valores_secciones_tipos_procesos_y_especimenes()
    {
        await _entorno.ServirReales().Ejecutar();

        Assert.Equal(9L, _entorno.Contar("SELECT COUNT(*) FROM faceta"));
        Assert.Equal(35L, _entorno.Contar("SELECT COUNT(*) FROM valor"));
        Assert.Equal(4L, _entorno.Contar("SELECT COUNT(*) FROM seccion"));
        Assert.Equal(38L, _entorno.Contar("SELECT COUNT(*) FROM tipo"));
        Assert.Equal(42L, _entorno.Contar("SELECT COUNT(*) FROM proceso"));
        Assert.Equal(232L, _entorno.Contar("SELECT COUNT(*) FROM especimen"));
    }

    [Fact]
    [Trait("AC", "AC-51")]
    public async Task Registra_los_valores_Unknown_con_sus_especimenes()
    {
        await _entorno.ServirReales().Ejecutar();

        foreach (var id in Unknown)
            Assert.Equal("Unknown", (string)_entorno.Filas($"SELECT nombre FROM valor WHERE id = {id}").Single()[0]!);
        var conEspecimenes = Unknown.Where(id => _entorno.Contar($"SELECT COUNT(*) FROM matriz WHERE valor_id = {id}") > 0);
        Assert.NotEmpty(conEspecimenes);
    }

    [Fact]
    public async Task Los_valores_quedan_con_su_orden_dentro_de_la_faceta()
    {
        await _entorno.ServirReales().Ejecutar();

        foreach (var faceta in FacetasDe(Path.Combine(Reales, "filters.json")))
        {
            var enBase = _entorno.Filas($"SELECT id, nombre FROM valor WHERE faceta_id = {faceta.Id} ORDER BY orden")
                .Select(r => ((int)(long)r[0]!, (string)r[1]!));
            Assert.Equal(faceta.Valores, enBase);
        }
    }

    // ---- AC-03: la matriz es exactamente la de cada búsqueda ----

    [Fact]
    [Trait("AC", "AC-03")]
    [Trait("AC", "AC-51")]
    public async Task Para_cada_valor_los_especimenes_de_la_matriz_son_exactamente_los_de_su_busqueda()
    {
        await _entorno.ServirReales().Ejecutar();

        var manifiesto = Manifiesto();
        foreach (var idValor in ValoresEnOrden(Reales))
        {
            var archivo = Path.Combine(Reales, manifiesto[UrlBusqueda(idValor)].Archivo);
            var esperados = ArbolDe(archivo).Select(f => (long)f.Especimen!.Value).Order();
            var registrados = _entorno.Filas($"SELECT especimen_id FROM matriz WHERE valor_id = {idValor}")
                .Select(r => (long)r[0]!).Order();
            Assert.Equal(esperados, registrados);
        }
    }

    // ---- AC-05: todo dato importado remite a la instantánea ----

    [Theory]
    [Trait("AC", "AC-05")]
    [InlineData("faceta")]
    [InlineData("valor")]
    [InlineData("seccion")]
    [InlineData("tipo")]
    [InlineData("proceso")]
    [InlineData("especimen")]
    [InlineData("matriz")]
    public async Task Cada_dato_importado_remite_a_una_instantanea_y_un_recurso_registrados(string tabla)
    {
        await _entorno.ServirReales().Ejecutar();

        Assert.True(_entorno.Contar($"SELECT COUNT(*) FROM {tabla}") > 0);
        Assert.Equal(0L, _entorno.Contar($"""
            SELECT COUNT(*) FROM {tabla} d
            WHERE NOT EXISTS (SELECT 1 FROM instantanea i WHERE i.id = d.instantanea_id)
               OR NOT EXISTS (SELECT 1 FROM recurso r WHERE r.id = d.recurso_id AND r.instantanea_id = d.instantanea_id)
            """));
    }

    [Fact]
    [Trait("AC", "AC-05")]
    public async Task Cada_dato_remite_al_recurso_del_que_sale()
    {
        await _entorno.ServirReales().Ejecutar();

        string Url(string tabla) => $"(SELECT r.url FROM recurso r WHERE r.id = {tabla}.recurso_id)";
        Assert.Equal(0L, _entorno.Contar($"SELECT COUNT(*) FROM faceta WHERE {Url("faceta")} <> '{HandlerAtlasFalso.UrlFilters}'"));
        Assert.Equal(0L, _entorno.Contar($"SELECT COUNT(*) FROM valor WHERE {Url("valor")} <> '{HandlerAtlasFalso.UrlFilters}'"));
        foreach (var tabla in new[] { "seccion", "tipo", "proceso", "especimen" })
            Assert.Equal(0L, _entorno.Contar($"SELECT COUNT(*) FROM {tabla} WHERE {Url(tabla)} <> '{HandlerAtlasFalso.UrlCatalogo}'"));
        Assert.Equal(0L, _entorno.Contar(
            $"SELECT COUNT(*) FROM matriz WHERE {Url("matriz")} <> '{HandlerAtlasFalso.UrlBase}process-search?items=' || matriz.valor_id"));
    }

    // ---- AC-48 y AC-50: a dónde y a qué ritmo ----

    [Fact]
    [Trait("AC", "AC-48")]
    public async Task Todos_los_pedidos_van_a_los_tres_recursos_del_Atlas()
    {
        await _entorno.ServirReales().Ejecutar();

        var permitidas = new HashSet<string>([HandlerAtlasFalso.UrlFilters, HandlerAtlasFalso.UrlCatalogo, .. ValoresEnOrden(Reales).Select(UrlBusqueda)]);
        Assert.All(_entorno.Atlas.Pedidos, p => Assert.Contains(p.Url, permitidas));
        Assert.Equal(permitidas.Order(), _entorno.Atlas.Pedidos.Select(p => p.Url).Order());
    }

    [Fact]
    [Trait("AC", "AC-50")]
    public async Task Nunca_hay_dos_pedidos_simultaneos_ni_a_menos_de_1_segundo()
    {
        await _entorno.ServirReales().Ejecutar();

        var horas = _entorno.Atlas.Pedidos.Select(p => p.Hora).ToArray();
        Assert.False(_entorno.Atlas.HuboPedidosSimultaneos);
        Assert.True(horas[0] - Inicio >= TimeSpan.FromSeconds(1), "El primer pedido no esperó 1 s.");
        for (var i = 1; i < horas.Length; i++)
            Assert.True(horas[i] - horas[i - 1] >= TimeSpan.FromSeconds(1), $"Pedidos {i - 1} y {i} a menos de 1 s.");
    }

    // ---- SC-003: la ingesta no clasifica ----

    [Fact]
    public async Task La_ingesta_no_escribe_afirmaciones()
    {
        await _entorno.ServirReales().Ejecutar();

        Assert.Equal(0L, _entorno.Contar("SELECT COUNT(*) FROM afirmacion"));
    }

    // ---- Fixtures sintéticos ----

    [Fact]
    [Trait("AC", "AC-01")]
    public async Task Un_valor_nuevo_queda_en_su_faceta_y_cada_faceta_tiene_los_valores_del_recurso()
    {
        var fin = await _entorno.ServirSintetico("ac01-valor-nuevo").Ejecutar();

        Assert.IsType<FinDeIngesta.Completa>(fin);
        var fila = _entorno.Filas("SELECT faceta_id, nombre FROM valor WHERE id = 9001").Single();
        Assert.Equal((31L, "Valor nuevo de prueba"), ((long)fila[0]!, (string)fila[1]!));
        foreach (var faceta in FacetasDe(Path.Combine(Sintetico("ac01-valor-nuevo"), "filters.json")))
            Assert.Equal(faceta.Valores.Count, _entorno.Contar($"SELECT COUNT(*) FROM valor WHERE faceta_id = {faceta.Id}"));
    }

    [Fact]
    [Trait("AC", "AC-02")]
    public async Task Un_proceso_nuevo_queda_con_su_seccion_tipo_y_especimenes_sin_faltantes_ni_sobrantes()
    {
        var fin = await _entorno.ServirSintetico("ac02-proceso-nuevo").Ejecutar();

        Assert.IsType<FinDeIngesta.Completa>(fin);
        var esperado = ArbolDe(Path.Combine(Sintetico("ac02-proceso-nuevo"), "sections-with-relations.json"));
        Assert.Contains(esperado, f => f.Proceso == 113);

        var procesos = _entorno.Filas("""
            SELECT s.id, s.nombre, t.id, t.nombre, p.id, p.nombre
            FROM proceso p JOIN tipo t ON t.id = p.tipo_id JOIN seccion s ON s.id = t.seccion_id
            """).Select(r => ((long)r[0]!, (string)r[1]!, (long)r[2]!, (string)r[3]!, (long)r[4]!, (string)r[5]!));
        Assert.Equal(
            esperado.Select(f => ((long)f.Seccion, f.NombreSeccion, (long)f.Tipo, f.NombreTipo, (long)f.Proceso, f.NombreProceso)).Distinct().Order(),
            procesos.Order());

        var especimenes = _entorno.Filas("SELECT proceso_id, id, nombre FROM especimen")
            .Select(r => ((long)r[0]!, (long)r[1]!, (string)r[2]!));
        Assert.Equal(
            esperado.Where(f => f.Especimen is not null).Select(f => ((long)f.Proceso, (long)f.Especimen!.Value, f.NombreEspecimen!)).Order(),
            especimenes.Order());
    }

    [Fact]
    [Trait("AC", "AC-56")]
    public async Task Los_nombres_quedan_identicos_caracter_por_caracter_incluido_el_vacio()
    {
        var fin = await _entorno.ServirSintetico("ac56-nombres-irregulares").Ejecutar();

        Assert.IsType<FinDeIngesta.Completa>(fin);
        var carpeta = Sintetico("ac56-nombres-irregulares");
        var valores = FacetasDe(Path.Combine(carpeta, "filters.json")).SelectMany(f => f.Valores);
        Assert.Equal(valores.Order(), _entorno.Filas("SELECT id, nombre FROM valor").Select(r => ((int)(long)r[0]!, (string)r[1]!)).Order());

        var arbol = ArbolDe(Path.Combine(carpeta, "sections-with-relations.json"));
        Assert.Equal(
            arbol.Select(f => ((long)f.Seccion, f.NombreSeccion)).Distinct().Order(),
            _entorno.Filas("SELECT id, nombre FROM seccion").Select(r => ((long)r[0]!, (string)r[1]!)).Order());
        Assert.Equal(
            arbol.Select(f => ((long)f.Proceso, f.NombreProceso)).Distinct().Order(),
            _entorno.Filas("SELECT id, nombre FROM proceso").Select(r => ((long)r[0]!, (string)r[1]!)).Order());
        Assert.Equal(
            arbol.Where(f => f.Especimen is not null).Select(f => ((long)f.Especimen!.Value, f.NombreEspecimen!)).Order(),
            _entorno.Filas("SELECT id, nombre FROM especimen").Select(r => ((long)r[0]!, (string)r[1]!)).Order());
        Assert.Contains(("", 1121L), _entorno.Filas("SELECT nombre, id FROM especimen").Select(r => ((string)r[0]!, (long)r[1]!)));
    }

    [Fact]
    public async Task Un_proceso_sin_especimenes_queda_registrado_con_M_0()
    {
        var fin = await _entorno.ServirSintetico().Ejecutar();

        Assert.IsType<FinDeIngesta.Completa>(fin);
        Assert.Equal(1L, _entorno.Contar("SELECT COUNT(*) FROM proceso WHERE id = 211"));
        Assert.Equal(0L, _entorno.Contar("SELECT COUNT(*) FROM especimen WHERE proceso_id = 211"));
    }

    // ---- AC-57: con instantánea completa no hay ingesta ----

    [Fact]
    [Trait("AC", "AC-57")]
    public async Task Con_instantanea_completa_la_ingesta_no_esta_disponible_y_no_hace_pedidos()
    {
        await _entorno.ServirSintetico().Ejecutar();
        var pedidos = _entorno.Atlas.Pedidos.Count;

        Assert.IsType<EstadoDeIngesta.Completa>(_entorno.Estado.Leer());
        await Assert.ThrowsAsync<InvalidOperationException>(() => _entorno.Ejecutar());
        Assert.Equal(pedidos, _entorno.Atlas.Pedidos.Count);
    }
}

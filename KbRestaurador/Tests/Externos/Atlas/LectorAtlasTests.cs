using System.IO;
using System.Text;
using KbRestaurador.Externos.Atlas;

namespace KbRestaurador.Tests.Externos.Atlas;

/// <summary>
/// Lectura de los tres recursos del Atlas según contracts/atlas.md: estricta en lo que se usa,
/// indiferente al resto, en el orden del arreglo y con nombres idénticos (research R-01).
/// </summary>
public class LectorAtlasTests
{
    private const string Url = "https://www.rit.edu/ipi/graphicsatlas/api/images/filters";
    private const string UrlCatalogo = "https://www.rit.edu/ipi/graphicsatlas/api/images/sections/with-relations";

    private static string Fixtures(params string[] partes) =>
        Path.Combine([AppContext.BaseDirectory, "Fixtures", "Atlas", .. partes]);

    private static byte[] Real(string archivo) => File.ReadAllBytes(Fixtures("Reales", archivo));

    private static byte[] Sintetico(string variante, string archivo) =>
        File.ReadAllBytes(Fixtures("Sinteticos", variante, archivo));

    private static byte[] Json(string texto) => Encoding.UTF8.GetBytes(texto);

    private static int Especimenes(IReadOnlyList<SeccionAtlas> arbol) =>
        arbol.SelectMany(s => s.Tipos).SelectMany(t => t.Procesos).Sum(p => p.Especimenes.Count);

    // ---- Recursos reales ----

    [Fact]
    public void Lee_las_9_facetas_reales_con_sus_valores_en_orden()
    {
        var lectura = LectorAtlas.LeerFilters(Url, Real("filters.json"));

        Assert.True(lectura.EsValida, lectura.Falla?.ToString());
        var facetas = lectura.Valor!;
        Assert.Equal([31, 35, 39, 7, 11, 15, 19, 23, 27], facetas.Select(f => f.Id));
        Assert.Equal([6, 7, 4, 5, 3, 3, 2, 4, 1], facetas.Select(f => f.Valores.Count));
        Assert.Equal(new ValorAtlas(143, "Unknown"), facetas[0].Valores[0]);
        Assert.Equal("Layer Structure – Textured", facetas[8].Nombre);
    }

    [Fact]
    public void Lee_el_catalogo_real()
    {
        var lectura = LectorAtlas.LeerCatalogo(UrlCatalogo, Real("sections-with-relations.json"));

        Assert.True(lectura.EsValida, lectura.Falla?.ToString());
        var secciones = lectura.Valor!;
        Assert.Equal(4, secciones.Count);
        Assert.Equal(38, secciones.Sum(s => s.Tipos.Count));
        Assert.Equal(42, secciones.SelectMany(s => s.Tipos).Sum(t => t.Procesos.Count));
        Assert.Equal(232, Especimenes(secciones));
    }

    [Fact]
    public void Lee_todas_las_busquedas_reales()
    {
        var archivos = Directory.GetFiles(Fixtures("Reales"), "process-search-*.json");
        Assert.Equal(35, archivos.Length);

        foreach (var archivo in archivos)
        {
            var lectura = LectorAtlas.LeerBusqueda(archivo, File.ReadAllBytes(archivo));
            Assert.True(lectura.EsValida, $"{Path.GetFileName(archivo)}: {lectura.Falla}");
        }
    }

    [Fact]
    public void Una_busqueda_vacia_es_un_arbol_vacio()
    {
        var lectura = LectorAtlas.LeerBusqueda(Url, Real("process-search-143.json"));

        Assert.True(lectura.EsValida, lectura.Falla?.ToString());
        Assert.Empty(lectura.Valor!);
    }

    [Fact]
    public void Una_busqueda_real_trae_procesos_y_especimenes()
    {
        var lectura = LectorAtlas.LeerBusqueda(Url, Real("process-search-163.json"));

        Assert.True(lectura.EsValida, lectura.Falla?.ToString());
        var proceso = Assert.Single(lectura.Valor!.SelectMany(s => s.Tipos).SelectMany(t => t.Procesos));
        Assert.Equal(111, proceso.Id);
        Assert.Equal(new EspecimenAtlas(419, "Photograph on Silk"), Assert.Single(proceso.Especimenes));
    }

    // ---- Recursos sintéticos ----

    [Fact]
    public void Lee_el_Atlas_minimo_sintetico()
    {
        var filters = LectorAtlas.LeerFilters(Url, Sintetico("Minimo", "filters.json"));
        var catalogo = LectorAtlas.LeerCatalogo(UrlCatalogo, Sintetico("Minimo", "sections-with-relations.json"));

        Assert.True(filters.EsValida, filters.Falla?.ToString());
        Assert.True(catalogo.EsValida, catalogo.Falla?.ToString());
        Assert.Equal(
            [(101, "Paper"), (102, "Glass"), (199, "Unknown")],
            filters.Valor![0].Valores.Select(v => (v.Id, v.Nombre)));
        var procesos = catalogo.Valor!.SelectMany(s => s.Tipos).SelectMany(t => t.Procesos).ToArray();
        Assert.Equal([111, 112, 211], procesos.Select(p => p.Id));
        Assert.Empty(procesos[2].Especimenes);
    }

    // ---- Forma: lo que se exige y lo que se ignora ----

    [Fact]
    public void Conserva_el_orden_del_arreglo_y_no_usa_position()
    {
        var lectura = LectorAtlas.LeerFilters(Url, Json("""
            [{"types": [{"id": 31, "name": "Primary Support", "position": "9",
              "items": [{"id": 2, "name": "B", "position": "1"}, {"id": 1, "name": "A", "position": "0"}]}]}]
            """));

        Assert.True(lectura.EsValida, lectura.Falla?.ToString());
        Assert.Equal([2, 1], lectura.Valor![0].Valores.Select(v => v.Id));
    }

    [Fact]
    public void Ignora_los_campos_extra()
    {
        var lectura = LectorAtlas.LeerCatalogo(UrlCatalogo, Json("""
            [{"id": 1, "name": "S", "note": null, "extra": {"a": [1, 2]},
              "image_types": [{"id": 2, "name": "T", "created_at": null,
                "images": [{"id": 3, "name": "P", "image_url": null, "overviews": [{"x": "y"}],
                  "subtypes": [{"id": 4, "name": "E", "show_for_dp3": "1"}]}]}]}]
            """));

        Assert.True(lectura.EsValida, lectura.Falla?.ToString());
        Assert.Equal(new EspecimenAtlas(4, "E"), lectura.Valor![0].Tipos[0].Procesos[0].Especimenes[0]);
    }

    [Fact]
    public void Un_nombre_vacio_es_valido()
    {
        var lectura = LectorAtlas.LeerFilters(Url, Json("""[{"types": [{"id": 31, "name": "", "items": [{"id": 1, "name": ""}]}]}]"""));

        Assert.True(lectura.EsValida, lectura.Falla?.ToString());
        Assert.Equal("", lectura.Valor![0].Nombre);
        Assert.Equal("", lectura.Valor![0].Valores[0].Nombre);
    }

    [Theory]
    [Trait("AC", "AC-55")]
    [InlineData("""[{"types": [{"id": 31, "name": "F", "items": [{"id": 1, "name": null}]}]}]""", "$[0].types[0].items[0].name", "texto")]
    [InlineData("""[{"types": [{"id": 31, "name": "F", "items": [{"id": 1, "name": 5}]}]}]""", "$[0].types[0].items[0].name", "texto")]
    [InlineData("""[{"types": [{"id": "31", "name": "F", "items": []}]}]""", "$[0].types[0].id", "entero")]
    [InlineData("""[{"types": [{"id": 1.5, "name": "F", "items": []}]}]""", "$[0].types[0].id", "entero")]
    [InlineData("""[{"types": [{"id": 3000000000, "name": "F", "items": []}]}]""", "$[0].types[0].id", "entero")]
    [InlineData("""[{"types": [{"id": 31, "name": "F"}]}]""", "$[0].types[0].items", "arreglo")]
    [InlineData("""[{"types": [{"id": 31, "name": "F", "items": {}}]}]""", "$[0].types[0].items", "arreglo")]
    [InlineData("""[{"types": [{"id": 31, "name": "F", "items": [7]}]}]""", "$[0].types[0].items[0]", "objeto")]
    [InlineData("""[{"types": [{"name": "F", "items": []}]}]""", "$[0].types[0].id", "entero")]
    [InlineData("""{"types": []}""", "$", "arreglo")]
    [InlineData("""[{"tipos": []}]""", "$[0].types", "arreglo")]
    public void Una_forma_no_reconocida_nombra_la_ruta_y_lo_esperado(string json, string ruta, string esperado)
    {
        var lectura = LectorAtlas.LeerFilters(Url, Json(json));

        Assert.False(lectura.EsValida);
        Assert.Equal(new FormaNoReconocida(Url, ruta, esperado), lectura.Falla);
    }

    [Theory]
    [Trait("AC", "AC-55")]
    [InlineData("""[{"id": 1, "name": "S", "image_types": [{"id": 2, "name": "T", "images": [{"id": 3, "name": "P"}]}]}]""",
        "$[0].image_types[0].images[0].subtypes", "arreglo")]
    [InlineData("""[{"id": 1, "name": "S", "image_types": [{"id": 2, "name": "T", "images": [{"id": 3, "name": "P", "subtypes": [{"id": 4}]}]}]}]""",
        "$[0].image_types[0].images[0].subtypes[0].name", "texto")]
    public void Una_busqueda_con_forma_no_reconocida_nombra_la_ruta(string json, string ruta, string esperado)
    {
        var lectura = LectorAtlas.LeerBusqueda(Url, Json(json));

        Assert.False(lectura.EsValida);
        Assert.Equal(new FormaNoReconocida(Url, ruta, esperado), lectura.Falla);
    }

    [Fact]
    [Trait("AC", "AC-55")]
    public void Un_JSON_invalido_es_forma_no_reconocida()
    {
        var lectura = LectorAtlas.LeerCatalogo(UrlCatalogo, Sintetico("ac55-json-invalido", "sections-with-relations.json"));

        Assert.False(lectura.EsValida);
        Assert.Equal(new FormaNoReconocida(UrlCatalogo, "$", "JSON válido"), lectura.Falla);
    }

    [Fact]
    [Trait("AC", "AC-55")]
    public void Un_campo_faltante_en_el_fixture_es_forma_no_reconocida()
    {
        var lectura = LectorAtlas.LeerFilters(Url, Sintetico("ac55-campo-faltante", "filters.json"));

        Assert.Equal(new FormaNoReconocida(Url, "$[0].types[1].items[1].name", "texto"), lectura.Falla);
    }

    [Fact]
    [Trait("AC", "AC-55")]
    public void Un_tipo_incorrecto_en_el_fixture_es_forma_no_reconocida()
    {
        var lectura = LectorAtlas.LeerCatalogo(UrlCatalogo, Sintetico("ac55-tipo-incorrecto", "sections-with-relations.json"));

        Assert.Equal(new FormaNoReconocida(UrlCatalogo, "$[0].image_types[0].images[1].id", "entero"), lectura.Falla);
    }

    // ---- AC-56: nombres idénticos ----

    [Fact]
    [Trait("AC", "AC-56")]
    public void Los_nombres_quedan_identicos_caracter_por_caracter()
    {
        var filters = LectorAtlas.LeerFilters(Url, Sintetico("ac56-nombres-irregulares", "filters.json")).Valor!;
        var catalogo = LectorAtlas.LeerCatalogo(UrlCatalogo, Sintetico("ac56-nombres-irregulares", "sections-with-relations.json")).Valor!;

        Assert.Equal(["  pAPer ", "Glas", "Unknown"], filters[0].Valores.Select(v => v.Nombre));
        Assert.Equal("", filters[1].Valores[1].Nombre);
        Assert.Equal("photographic  ", catalogo[0].Nombre);
        var procesos = catalogo[0].Tipos[0].Procesos;
        Assert.Equal("Salted  Papr", procesos[1].Nombre);
        Assert.Equal(["albumen PRINT", "Albumen,  Toned"], procesos[0].Especimenes.Select(e => e.Nombre));
        Assert.Equal("", procesos[1].Especimenes[0].Nombre);
    }
}

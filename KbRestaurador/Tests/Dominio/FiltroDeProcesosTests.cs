using KbRestaurador.Dominio;

namespace KbRestaurador.Tests.Dominio;

/// <summary>Búsqueda por fragmento y filtro de acervo, combinados y conservando el orden (FR-023, FR-024).</summary>
public class FiltroDeProcesosTests
{
    private sealed record Proceso(string Seccion, string Nombre, bool EnAcervo);

    // En orden de catálogo: ni alfabético ni por sección agrupada alfabéticamente.
    private static readonly Proceso[] Catalogo =
    [
        new("Photographic", "Salted Paper", true),
        new("Photographic", "Albumen", false),
        new("Photographic", "Platinum", true),
        new("Photomechanical", "Collotype", false),
        new("Photomechanical", "Woodburytype", true),
        new("Pre-Photographic", "Drawing", false),
    ];

    private static string[] Filtrar(string? texto, bool soloAcervo) =>
        FiltroDeProcesos.Filtrar(Catalogo, p => p.Nombre, p => p.EnAcervo, texto, soloAcervo).Select(p => p.Nombre).ToArray();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Sin_texto_ni_filtro_devuelve_todos_en_el_mismo_orden(string? texto)
    {
        Assert.Equal(Catalogo, FiltroDeProcesos.Filtrar(Catalogo, p => p.Nombre, p => p.EnAcervo, texto, false));
    }

    [Theory]
    [Trait("AC", "AC-30")]
    [InlineData("type", new[] { "Collotype", "Woodburytype" })]
    [InlineData("TYPE", new[] { "Collotype", "Woodburytype" })]
    [InlineData("pLaT", new[] { "Platinum" })]
    [InlineData("a", new[] { "Salted Paper", "Albumen", "Platinum", "Drawing" })]
    [InlineData("d p", new[] { "Salted Paper" })]
    [InlineData("Albumen", new[] { "Albumen" })]
    public void Muestra_exactamente_los_que_contienen_el_fragmento_sin_distinguir_mayusculas(string texto, string[] esperados)
    {
        Assert.Equal(esperados, Filtrar(texto, false));
    }

    [Fact]
    [Trait("AC", "AC-30")]
    public void La_busqueda_no_ignora_acentos_ni_espacios()
    {
        // Contains con OrdinalIgnoreCase: "Álbumen" no coincide con "Albumen", y un espacio es un carácter más.
        Assert.Empty(Filtrar("Álbum", false));
        Assert.Equal(["Salted Paper"], Filtrar(" ", false));
    }

    [Fact]
    [Trait("AC", "AC-28")]
    public void Solo_acervo_muestra_exactamente_los_marcados_en_el_mismo_orden()
    {
        Assert.Equal(["Salted Paper", "Platinum", "Woodburytype"], Filtrar("", true));
    }

    [Fact]
    public void Busqueda_y_acervo_se_combinan()
    {
        Assert.Equal(["Woodburytype"], Filtrar("type", true));
        Assert.Equal(["Salted Paper", "Platinum"], Filtrar("a", true));
    }

    [Fact]
    public void Se_conserva_la_seccion_de_cada_proceso()
    {
        var filtrados = FiltroDeProcesos.Filtrar(Catalogo, p => p.Nombre, p => p.EnAcervo, "o", false);

        Assert.Equal(
            [("Photomechanical", "Collotype"), ("Photomechanical", "Woodburytype")],
            filtrados.Select(p => (p.Seccion, p.Nombre)));
    }

    [Theory]
    [InlineData("zzz", false)]
    [InlineData("Collotype", true)]
    public void Sin_coincidencias_la_lista_queda_vacia_sin_error(string texto, bool soloAcervo)
    {
        Assert.Empty(Filtrar(texto, soloAcervo));
    }

    [Fact]
    public void Con_el_filtro_de_acervo_y_ningun_marcado_la_lista_queda_vacia()
    {
        Proceso[] sinMarcas = [new("S", "Uno", false), new("S", "Dos", false)];

        Assert.Empty(FiltroDeProcesos.Filtrar(sinMarcas, p => p.Nombre, p => p.EnAcervo, "", true));
    }
}

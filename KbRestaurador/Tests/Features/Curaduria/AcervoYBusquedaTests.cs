using KbRestaurador.Features.Curaduria;
using KbRestaurador.Infrastructure;
using KbRestaurador.Tests.Soporte;

namespace KbRestaurador.Tests.Features.Curaduria;

/// <summary>Marca de acervo, filtro y búsqueda sobre la lista de procesos (FR-022 a FR-024, FR-037).</summary>
public sealed class AcervoYBusquedaTests : IDisposable
{
    private const int SaltedPaper = 20;
    private const int Albumen = 21;
    private const int Platinum = 22;
    private const int Collotype = 23;
    private const int Woodburytype = 24;
    private const int Daguerreotype = 25;

    private readonly ConstructorDeBase _constructor = new();

    public AcervoYBusquedaTests()
    {
        _constructor
            .ConProceso(SaltedPaper, "Salted Paper", "Photographic", "Prints")
            .ConProceso(Albumen, "Albumen", "Photographic", "Prints")
            .ConProceso(Collotype, "Collotype", "Photomechanical", "Prints")
            .ConProceso(Woodburytype, "Woodburytype", "Photomechanical", "Prints")
            .ConProceso(Platinum, "Platinum", "Photographic", "Prints")
            .ConProceso(Daguerreotype, "Daguerreotype", "Photographic", "Cased")
            .Construir();
    }

    public void Dispose() => _constructor.Dispose();

    private BaseDeDatos Base => _constructor.Base;

    private int[] Listar(string texto, bool soloAcervo, BaseDeDatos? baseDeDatos = null) =>
        new ListarProcesos(baseDeDatos ?? Base).Ejecutar(texto, soloAcervo).SelectMany(s => s.Procesos).Select(p => p.Id).ToArray();

    [Fact]
    [Trait("AC", "AC-28")]
    public void Con_el_filtro_de_acervo_la_lista_muestra_exactamente_los_N_marcados_en_orden_de_catalogo()
    {
        foreach (var id in new[] { Platinum, Woodburytype, SaltedPaper })
            Assert.True(new MarcarAcervo(Base).Ejecutar(id, presente: true).EsExito);

        Assert.Equal([SaltedPaper, Platinum, Woodburytype], Listar("", soloAcervo: true));
        Assert.Equal([SaltedPaper, Albumen, Platinum, Daguerreotype, Collotype, Woodburytype], Listar("", soloAcervo: false));
    }

    [Fact]
    [Trait("AC", "AC-28")]
    public void Cada_proceso_de_la_lista_trae_su_marca()
    {
        Assert.True(new MarcarAcervo(Base).Ejecutar(Albumen, presente: true).EsExito);

        var marcas = new ListarProcesos(Base).Ejecutar("", false).SelectMany(s => s.Procesos).ToDictionary(p => p.Id, p => p.EnAcervo);

        Assert.True(marcas[Albumen]);
        Assert.Equal(5, marcas.Values.Count(m => !m));
    }

    [Fact]
    [Trait("AC", "AC-29")]
    public void Al_desmarcar_uno_el_filtro_muestra_N_menos_1_sin_el()
    {
        var marcar = new MarcarAcervo(Base);
        foreach (var id in new[] { SaltedPaper, Platinum, Collotype })
            Assert.True(marcar.Ejecutar(id, presente: true).EsExito);

        Assert.True(marcar.Ejecutar(Platinum, presente: false).EsExito);

        Assert.Equal([SaltedPaper, Collotype], Listar("", soloAcervo: true));
    }

    [Fact]
    public void Marcar_dos_veces_o_desmarcar_uno_no_marcado_no_es_error()
    {
        var marcar = new MarcarAcervo(Base);

        Assert.True(marcar.Ejecutar(Albumen, presente: true).EsExito);
        Assert.True(marcar.Ejecutar(Albumen, presente: true).EsExito);
        Assert.True(marcar.Ejecutar(Collotype, presente: false).EsExito);

        Assert.Equal([Albumen], Listar("", soloAcervo: true));
    }

    [Fact]
    public void Marcar_un_proceso_que_no_existe_devuelve_Falla_en_espanol()
    {
        var resultado = new MarcarAcervo(Base).Ejecutar(999, presente: true);

        Assert.False(resultado.EsExito);
        Assert.False(string.IsNullOrWhiteSpace(resultado.Mensaje));
        Assert.Empty(Listar("", soloAcervo: true));
    }

    [Theory]
    [Trait("AC", "AC-30")]
    [InlineData("type", new[] { Daguerreotype, Collotype, Woodburytype })]
    [InlineData("TYPE", new[] { Daguerreotype, Collotype, Woodburytype })]
    [InlineData("al", new[] { SaltedPaper, Albumen })]
    [InlineData("er", new[] { SaltedPaper, Daguerreotype })]
    [InlineData("zzz", new int[0])]
    public void Buscar_un_fragmento_muestra_exactamente_los_que_lo_contienen_sin_distinguir_mayusculas(string texto, int[] esperados)
    {
        Assert.Equal(esperados, Listar(texto, soloAcervo: false));
    }

    [Fact]
    public void La_busqueda_deja_solo_las_secciones_con_algun_proceso()
    {
        var lista = new ListarProcesos(Base).Ejecutar("wood", false);

        Assert.Equal(["Photomechanical"], lista.Select(s => s.Nombre));
    }

    [Fact]
    public void Busqueda_y_acervo_se_combinan()
    {
        Assert.True(new MarcarAcervo(Base).Ejecutar(Woodburytype, presente: true).EsExito);
        Assert.True(new MarcarAcervo(Base).Ejecutar(Albumen, presente: true).EsExito);

        Assert.Equal([Woodburytype], Listar("type", soloAcervo: true));
        Assert.Empty(Listar("Platinum", soloAcervo: true));
    }

    [Fact]
    public void La_marca_sobrevive_a_reabrir_la_base()
    {
        Assert.True(new MarcarAcervo(Base).Ejecutar(Daguerreotype, presente: true).EsExito);

        Assert.Equal([Daguerreotype], Listar("", soloAcervo: true, _constructor.Reabrir()));
    }

    [Fact]
    public void Si_falla_el_guardado_marcar_y_desmarcar_devuelven_Falla_y_la_marca_queda_igual()
    {
        Assert.True(new MarcarAcervo(Base).Ejecutar(Albumen, presente: true).EsExito);
        _constructor.FallarGuardadosEn("marca_acervo");

        var marcar = new MarcarAcervo(Base).Ejecutar(Platinum, presente: true);
        var desmarcar = new MarcarAcervo(Base).Ejecutar(Albumen, presente: false);

        Assert.False(marcar.EsExito);
        Assert.False(desmarcar.EsExito);
        Assert.Contains("No se pudo guardar", marcar.Mensaje);
        Assert.Contains("No se pudo guardar", desmarcar.Mensaje);
        Assert.Equal([Albumen], Listar("", soloAcervo: true, _constructor.Reabrir()));
    }
}

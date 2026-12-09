using KbRestaurador.Dominio;

namespace KbRestaurador.Tests.Dominio;

/// <summary>Borrador del rango de un proceso: "N de M" por valor (FR-015, FR-016, AC-18).</summary>
public class BorradorTests
{
    // Soporte (31): Paper, Glass, Unknown. Brillo (7): Matte, Glossy.
    private const int Paper = 3101;
    private const int Glass = 3102;
    private const int UnknownSoporte = 3199;
    private const int Matte = 701;
    private const int Glossy = 702;

    private static readonly ValorImportado[] Valores =
    [
        new(Paper, 31, "Paper"),
        new(Glass, 31, "Glass"),
        new(UnknownSoporte, 31, "Unknown"),
        new(Matte, 7, "Matte"),
        new(Glossy, 7, "Glossy"),
    ];

    // Proceso con especímenes 1, 2 y 3; el 9 es de otro proceso.
    private static readonly int[] Especimenes = [1, 2, 3];

    private static readonly EntradaMatriz[] Matriz =
    [
        new(Paper, 1),
        new(Paper, 2),
        new(UnknownSoporte, 3),
        new(Matte, 1),
        new(Glass, 9),
        new(Glossy, 9),
    ];

    [Fact]
    [Trait("AC", "AC-18")]
    public void N_de_cada_valor_son_los_especimenes_del_proceso_que_lo_tienen()
    {
        var borrador = Borrador.Calcular(Especimenes, Valores, Matriz);

        Assert.Equal(3, borrador.M);
        Assert.Equal(2, borrador.NPorValor[Paper]);
        Assert.Equal(0, borrador.NPorValor[Glass]);
        Assert.Equal(1, borrador.NPorValor[Matte]);
        Assert.Equal(0, borrador.NPorValor[Glossy]);
        Assert.Equal("2 de 3", borrador.NDeM(Paper));
        Assert.Equal("0 de 3", borrador.NDeM(Glass));
    }

    [Fact]
    [Trait("AC", "AC-18")]
    public void Los_valores_con_datos_son_la_union_de_los_valores_de_sus_especimenes_sin_Unknown()
    {
        var borrador = Borrador.Calcular(Especimenes, Valores, Matriz);

        var union = Matriz
            .Where(e => Especimenes.Contains(e.IdEspecimen) && e.IdValor != UnknownSoporte)
            .Select(e => e.IdValor)
            .ToHashSet();
        Assert.Equal(union, borrador.ValoresConDatos.ToHashSet());
        Assert.Equal(new HashSet<int> { Paper, Matte }, borrador.ValoresConDatos.ToHashSet());
    }

    [Fact]
    [Trait("AC", "AC-18")]
    public void Trae_todos_los_valores_del_vocabulario_incluidos_los_de_N_cero()
    {
        var borrador = Borrador.Calcular(Especimenes, Valores, Matriz);

        Assert.Equal(new HashSet<int> { Paper, Glass, Matte, Glossy }, borrador.NPorValor.Keys.ToHashSet());
    }

    [Fact]
    [Trait("AC", "AC-51")]
    public void Unknown_no_aparece_aunque_un_especimen_lo_tenga()
    {
        var borrador = Borrador.Calcular(Especimenes, Valores, Matriz);

        Assert.DoesNotContain(UnknownSoporte, borrador.NPorValor.Keys);
        Assert.DoesNotContain(UnknownSoporte, borrador.ValoresConDatos);
    }

    [Fact]
    public void Un_valor_que_se_llama_unknown_en_minusculas_si_es_del_vocabulario()
    {
        var valores = new[] { new ValorImportado(3103, 31, "unknown") };

        var borrador = Borrador.Calcular([1], valores, [new EntradaMatriz(3103, 1)]);

        Assert.Equal(1, borrador.NPorValor[3103]);
    }

    [Fact]
    public void Un_especimen_con_solo_Unknown_o_sin_valor_en_una_faceta_cuenta_en_M_pero_en_ningun_N_de_ella()
    {
        var borrador = Borrador.Calcular(Especimenes, Valores, Matriz);

        // Soporte: el 3 solo tiene Unknown. Brillo: el 2 y el 3 no tienen valor.
        var soporte = borrador.NPorValor[Paper] + borrador.NPorValor[Glass];
        var brillo = borrador.NPorValor[Matte] + borrador.NPorValor[Glossy];
        Assert.Equal(3, borrador.M);
        Assert.Equal(2, soporte);
        Assert.Equal(1, brillo);
    }

    [Fact]
    public void Con_M_cero_da_cero_de_cero_sin_error()
    {
        var borrador = Borrador.Calcular([], Valores, Matriz);

        Assert.Equal(0, borrador.M);
        Assert.All(borrador.NPorValor.Values, n => Assert.Equal(0, n));
        Assert.Empty(borrador.ValoresConDatos);
        Assert.Equal("0 de 0", borrador.NDeM(Paper));
    }
}

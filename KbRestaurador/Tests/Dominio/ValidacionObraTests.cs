using KbRestaurador.Dominio;

namespace KbRestaurador.Tests.Dominio;

/// <summary>Reglas de una obra del conjunto de control (FR-027, FR-028, AC-34).</summary>
public class ValidacionObraTests
{
    private const int Paper = 3101;
    private const int Glass = 3102;
    private const int UnknownSoporte = 3199;
    private const int Matte = 701;
    private const int Albumen = 10;

    private static readonly Dictionary<string, int> Guardadas = new() { ["A1"] = 1, ["B 2"] = 2 };
    private static readonly HashSet<int> Procesos = [Albumen, 11];

    private static readonly Dictionary<int, string> Valores = new()
    {
        [Paper] = "Paper",
        [Glass] = "Glass",
        [UnknownSoporte] = "Unknown",
        [Matte] = "Matte",
    };

    private static Resultado Validar(ObraEditada obra) => ValidacionObra.Validar(obra, Guardadas, Procesos, Valores);

    [Fact]
    public void Acepta_una_obra_completa_con_varios_valores_en_una_faceta()
    {
        Assert.True(Validar(new ObraEditada(null, "C3", Albumen, [Paper, Glass, Matte])).EsExito);
    }

    [Theory]
    [Trait("AC", "AC-34")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void Rechaza_una_obra_sin_identificador(string? identificador)
    {
        var resultado = Validar(new ObraEditada(null, identificador, Albumen, [Paper]));

        Assert.False(resultado.EsExito);
        Assert.Contains("identificador", resultado.Mensaje);
    }

    [Fact]
    [Trait("AC", "AC-34")]
    public void Rechaza_un_identificador_que_ya_tiene_otra_obra()
    {
        var resultado = Validar(new ObraEditada(null, "A1", Albumen, [Paper]));

        Assert.False(resultado.EsExito);
        Assert.Contains("«A1»", resultado.Mensaje);
    }

    [Theory]
    [InlineData("a1")]
    [InlineData("A1 ")]
    [InlineData(" A1")]
    [InlineData("B2")]
    public void El_identificador_se_compara_en_forma_exacta(string identificador)
    {
        Assert.True(Validar(new ObraEditada(null, identificador, Albumen, [Paper])).EsExito);
    }

    [Fact]
    public void En_edicion_el_identificador_propio_no_cuenta_como_repetido()
    {
        Assert.True(Validar(new ObraEditada(1, "A1", Albumen, [Paper])).EsExito);
        Assert.False(Validar(new ObraEditada(2, "A1", Albumen, [Paper])).EsExito);
    }

    [Fact]
    [Trait("AC", "AC-34")]
    public void Rechaza_una_obra_sin_proceso()
    {
        var resultado = Validar(new ObraEditada(null, "C3", null, [Paper]));

        Assert.False(resultado.EsExito);
        Assert.Contains("proceso", resultado.Mensaje);
    }

    [Fact]
    public void Rechaza_un_proceso_que_no_esta_en_la_instantanea()
    {
        var resultado = Validar(new ObraEditada(null, "C3", 999, [Paper]));

        Assert.False(resultado.EsExito);
        Assert.Contains("proceso", resultado.Mensaje);
    }

    [Fact]
    [Trait("AC", "AC-34")]
    public void Rechaza_una_obra_sin_ningun_valor_observado()
    {
        var resultado = Validar(new ObraEditada(null, "C3", Albumen, []));

        Assert.False(resultado.EsExito);
        Assert.Contains("al menos un valor", resultado.Mensaje);
    }

    [Fact]
    [Trait("AC", "AC-34")]
    public void Rechaza_Unknown_como_valor_observado()
    {
        var resultado = Validar(new ObraEditada(null, "C3", Albumen, [Paper, UnknownSoporte]));

        Assert.False(resultado.EsExito);
        Assert.Contains("Unknown", resultado.Mensaje);
    }

    [Fact]
    [Trait("AC", "AC-34")]
    public void Rechaza_un_valor_que_no_esta_en_la_instantanea()
    {
        var resultado = Validar(new ObraEditada(null, "C3", Albumen, [Paper, 999_999]));

        Assert.False(resultado.EsExito);
        Assert.Contains("999999", resultado.Mensaje);
    }

    [Fact]
    public void Un_valor_llamado_unknown_en_minusculas_es_del_vocabulario()
    {
        var valores = new Dictionary<int, string>(Valores) { [3104] = "unknown" };

        Assert.True(ValidacionObra.Validar(new ObraEditada(null, "C3", Albumen, [3104]), Guardadas, Procesos, valores).EsExito);
    }

    [Fact]
    public void Junta_todos_los_errores_uno_por_linea()
    {
        var resultado = Validar(new ObraEditada(null, " ", null, []));

        Assert.False(resultado.EsExito);
        var lineas = resultado.Mensaje!.Split('\n');
        Assert.Equal(3, lineas.Length);
        Assert.Contains(lineas, l => l.Contains("identificador"));
        Assert.Contains(lineas, l => l.Contains("proceso"));
        Assert.Contains(lineas, l => l.Contains("al menos un valor"));
    }
}

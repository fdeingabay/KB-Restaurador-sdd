using KbRestaurador.Dominio;

namespace KbRestaurador.Tests.Dominio;

/// <summary>Resumen de una ejecución: cantidad y porcentaje por resultado (FR-032, AC-39).</summary>
public class ResumenTests
{
    private const TipoDeResultado Mismo = TipoDeResultado.MismoProceso;
    private const TipoDeResultado Candidatos = TipoDeResultado.CandidatosQueLoContienen;
    private const TipoDeResultado Incompatible = TipoDeResultado.Incompatible;

    [Fact]
    [Trait("AC", "AC-39")]
    public void Trae_una_cifra_por_resultado_en_orden_con_la_cantidad_de_obras()
    {
        var resumen = Resumen.Calcular([Incompatible, Mismo, Candidatos, Mismo, Mismo]);

        Assert.Equal([Mismo, Candidatos, Incompatible], resumen.Cifras.Select(c => c.Resultado));
        Assert.Equal([3, 1, 1], resumen.Cifras.Select(c => c.Cantidad));
        Assert.Equal(3, resumen.CifraDe(Mismo).Cantidad);
    }

    [Fact]
    [Trait("AC", "AC-39")]
    public void Un_resultado_sin_obras_figura_con_cero()
    {
        var resumen = Resumen.Calcular([Mismo, Mismo]);

        Assert.Equal(new CifraDeResultado(Candidatos, 0, 0m), resumen.CifraDe(Candidatos));
        Assert.Equal(new CifraDeResultado(Mismo, 2, 100m), resumen.CifraDe(Mismo));
    }

    [Theory]
    [Trait("AC", "AC-39")]
    [InlineData(2, 3, "66.7")]
    [InlineData(1, 8, "12.5")]
    [InlineData(1, 80, "1.3")]
    [InlineData(3, 80, "3.8")]
    [InlineData(1, 6, "16.7")]
    [InlineData(1, 7, "14.3")]
    public void El_porcentaje_va_con_un_decimal_y_las_mitades_hacia_arriba(int cantidad, int total, string esperado)
    {
        var resultados = Enumerable.Repeat(Mismo, cantidad).Concat(Enumerable.Repeat(Incompatible, total - cantidad)).ToList();

        var porcentaje = Resumen.Calcular(resultados).CifraDe(Mismo).Porcentaje;

        Assert.Equal(decimal.Parse(esperado, System.Globalization.CultureInfo.InvariantCulture), porcentaje);
    }

    [Fact]
    [Trait("AC", "AC-39")]
    public void Los_porcentajes_no_se_ajustan_para_sumar_cien()
    {
        var resumen = Resumen.Calcular([Mismo, Candidatos, Incompatible]);

        Assert.All(resumen.Cifras, c => Assert.Equal(33.3m, c.Porcentaje));
        Assert.Equal(99.9m, resumen.Cifras.Sum(c => c.Porcentaje));
    }
}

using KbRestaurador.Dominio;

namespace KbRestaurador.Tests.Dominio;

/// <summary>Cobertura de un proceso: E = M, A afirmaciones y 9 − F facetas sin datos (FR-021, AC-27).</summary>
public class CoberturaTests
{
    [Fact]
    [Trait("AC", "AC-27")]
    public void Sin_afirmaciones_las_9_facetas_estan_sin_datos()
    {
        Assert.Equal(new Cobertura(4, 0, 9), Cobertura.Calcular(4, []));
    }

    [Fact]
    [Trait("AC", "AC-27")]
    public void Cuenta_cada_afirmacion_y_cada_faceta_con_alguna_una_sola_vez()
    {
        // Cinco afirmaciones en tres facetas (Soporte ×3, Brillo, Estructura).
        Assert.Equal(new Cobertura(12, 5, 6), Cobertura.Calcular(12, [31, 31, 7, 31, 15]));
    }

    [Fact]
    [Trait("AC", "AC-27")]
    public void Con_afirmaciones_en_las_9_facetas_no_queda_ninguna_sin_datos()
    {
        var todas = TablaDeFacetas.Facetas.Select(f => f.IdFaceta).ToList();

        Assert.Equal(new Cobertura(3, 10, 0), Cobertura.Calcular(3, [.. todas, todas[0]]));
    }

    [Fact]
    [Trait("AC", "AC-27")]
    public void Un_proceso_sin_especimenes_puede_tener_afirmaciones()
    {
        // Las afirmaciones sobre "0 de M" son válidas (AC-22): cuentan igual.
        Assert.Equal(new Cobertura(0, 2, 8), Cobertura.Calcular(0, [35, 35]));
    }
}

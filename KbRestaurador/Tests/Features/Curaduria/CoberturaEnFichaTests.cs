using KbRestaurador.Dominio;
using KbRestaurador.Features.Curaduria;
using KbRestaurador.Infrastructure;
using KbRestaurador.Tests.Soporte;
using Ejemplo = KbRestaurador.Tests.Soporte.ConstructorDeBase.Ejemplo;

namespace KbRestaurador.Tests.Features.Curaduria;

/// <summary>Cobertura y marca de acervo en el encabezado de la ficha (FR-021, FR-022, AC-23, AC-27).</summary>
/// <remarks>Con <see cref="ConstructorDeBase.ConEjemplo"/>: Albumen tiene M = 2 y Collotype, M = 0.</remarks>
public sealed class CoberturaEnFichaTests : IDisposable
{
    private static readonly int SoporteA = Ejemplo.Valor(31, 1);
    private static readonly int SoporteB = Ejemplo.Valor(31, 2);
    private static readonly int BrilloA = Ejemplo.Valor(7, 1);
    private static readonly int EstructuraB = Ejemplo.Valor(15, 2);

    private readonly ConstructorDeBase _constructor = new();

    public CoberturaEnFichaTests()
    {
        _constructor.ConEjemplo(conUnknown: true).Construir();
    }

    public void Dispose() => _constructor.Dispose();

    private BaseDeDatos Base => _constructor.Base;

    private Cobertura CoberturaDe(int idProceso) => new AbrirFicha(Base).Ejecutar(idProceso).Cobertura;

    private void Afirmar(int idProceso, int idValor, Clasificacion clasificacion, Fuente fuente) =>
        Assert.True(new GuardarAfirmacion(Base).Ejecutar(idProceso, idValor, clasificacion, fuente).EsExito);

    [Fact]
    [Trait("AC", "AC-27")]
    public void Sin_afirmaciones_la_ficha_muestra_M_especimenes_0_afirmaciones_y_9_facetas_sin_datos()
    {
        Assert.Equal(new Cobertura(2, 0, 9), CoberturaDe(Ejemplo.Albumina));
        Assert.Equal(new Cobertura(0, 0, 9), CoberturaDe(Ejemplo.ProcesoSinEspecimenes));
    }

    [Fact]
    [Trait("AC", "AC-27")]
    public void La_cobertura_coincide_con_los_conteos_hechos_a_mano()
    {
        // Albumen: 4 afirmaciones en Soporte (2), Brillo y Estructura → 3 facetas con datos, 6 sin.
        Afirmar(Ejemplo.Albumina, SoporteA, Clasificacion.Tipico, new Fuente.Atlas());
        Afirmar(Ejemplo.Albumina, SoporteB, Clasificacion.Excluyente, new Fuente.Criterio("Nunca"));
        Afirmar(Ejemplo.Albumina, BrilloA, Clasificacion.Posible, new Fuente.Atlas());
        Afirmar(Ejemplo.Albumina, EstructuraB, Clasificacion.Excluyente, new Fuente.Criterio(null));
        // De otro proceso: no cuenta para Albumen.
        Afirmar(Ejemplo.Platino, SoporteA, Clasificacion.Tipico, new Fuente.Atlas());

        Assert.Equal(new Cobertura(2, 4, 6), CoberturaDe(Ejemplo.Albumina));
        Assert.Equal(new Cobertura(2, 1, 8), CoberturaDe(Ejemplo.Platino));
    }

    [Fact]
    [Trait("AC", "AC-23")]
    [Trait("AC", "AC-27")]
    public void Al_pasar_un_par_de_tipico_a_posible_y_a_sin_datos_la_cobertura_refleja_cada_estado()
    {
        Afirmar(Ejemplo.Albumina, SoporteA, Clasificacion.Tipico, new Fuente.Atlas());
        Afirmar(Ejemplo.Albumina, BrilloA, Clasificacion.Tipico, new Fuente.Atlas());
        Assert.Equal(new Cobertura(2, 2, 7), CoberturaDe(Ejemplo.Albumina));

        Afirmar(Ejemplo.Albumina, SoporteA, Clasificacion.Posible, new Fuente.Atlas());
        Assert.Equal(new Cobertura(2, 2, 7), CoberturaDe(Ejemplo.Albumina));

        Assert.True(new RetirarAfirmacion(Base).Ejecutar(Ejemplo.Albumina, SoporteA).EsExito);
        Assert.Equal(new Cobertura(2, 1, 8), CoberturaDe(Ejemplo.Albumina));
    }

    [Fact]
    [Trait("AC", "AC-27")]
    public void Un_proceso_sin_especimenes_cuenta_sus_afirmaciones()
    {
        Afirmar(Ejemplo.ProcesoSinEspecimenes, SoporteA, Clasificacion.Excluyente, new Fuente.Criterio(null));

        Assert.Equal(new Cobertura(0, 1, 8), CoberturaDe(Ejemplo.ProcesoSinEspecimenes));
    }

    [Fact]
    public void La_ficha_trae_la_marca_de_acervo()
    {
        Assert.False(new AbrirFicha(Base).Ejecutar(Ejemplo.Albumina).EnAcervo);

        Assert.True(new MarcarAcervo(Base).Ejecutar(Ejemplo.Albumina, presente: true).EsExito);

        Assert.True(new AbrirFicha(Base).Ejecutar(Ejemplo.Albumina).EnAcervo);
        Assert.False(new AbrirFicha(Base).Ejecutar(Ejemplo.Platino).EnAcervo);
        Assert.True(new AbrirFicha(_constructor.Reabrir()).Ejecutar(Ejemplo.Albumina).EnAcervo);
    }
}

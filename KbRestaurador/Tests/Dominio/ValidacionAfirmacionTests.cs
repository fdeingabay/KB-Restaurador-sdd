using KbRestaurador.Dominio;

namespace KbRestaurador.Tests.Dominio;

/// <summary>Reglas de una afirmación: valor del vocabulario, clasificación y fuente (FR-011, FR-017, FR-020).</summary>
public class ValidacionAfirmacionTests
{
    public static TheoryData<Clasificacion> Clasificaciones => [Clasificacion.Tipico, Clasificacion.Posible, Clasificacion.Excluyente];

    [Theory]
    [InlineData("Unknown", false)]
    [InlineData("unknown", true)]
    [InlineData("UNKNOWN", true)]
    [InlineData(" Unknown", true)]
    [InlineData("Unknown ", true)]
    [InlineData("Paper", true)]
    [InlineData("", true)]
    public void Solo_Unknown_exacto_queda_fuera_del_vocabulario(string nombre, bool esVocabulario)
    {
        Assert.Equal(esVocabulario, ValidacionAfirmacion.EsVocabulario(nombre));
    }

    [Theory]
    [MemberData(nameof(Clasificaciones))]
    public void Acepta_cada_clasificacion_con_fuente_Atlas_o_criterio(Clasificacion clasificacion)
    {
        Assert.True(ValidacionAfirmacion.Validar("Paper", clasificacion, new Fuente.Atlas()).EsExito);
        Assert.True(ValidacionAfirmacion.Validar("Paper", clasificacion, new Fuente.Criterio(null)).EsExito);
        Assert.True(ValidacionAfirmacion.Validar("Paper", clasificacion, new Fuente.Criterio("Visto en 3 obras")).EsExito);
    }

    [Fact]
    public void Un_valor_llamado_unknown_en_minusculas_se_puede_clasificar()
    {
        Assert.True(ValidacionAfirmacion.Validar("unknown", Clasificacion.Posible, new Fuente.Atlas()).EsExito);
    }

    [Fact]
    public void Unknown_no_se_clasifica()
    {
        var resultado = ValidacionAfirmacion.Validar("Unknown", Clasificacion.Tipico, new Fuente.Atlas());

        Assert.False(resultado.EsExito);
        Assert.Contains("Unknown", resultado.Mensaje);
    }

    [Fact]
    public void Un_valor_inexistente_no_se_clasifica()
    {
        var resultado = ValidacionAfirmacion.Validar(null, Clasificacion.Tipico, new Fuente.Atlas());

        Assert.False(resultado.EsExito);
        Assert.False(string.IsNullOrWhiteSpace(resultado.Mensaje));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    [InlineData(99)]
    public void Una_clasificacion_fuera_de_tipico_posible_y_excluyente_no_se_acepta(int clasificacion)
    {
        var resultado = ValidacionAfirmacion.Validar("Paper", (Clasificacion)clasificacion, new Fuente.Atlas());

        Assert.False(resultado.EsExito);
        Assert.False(string.IsNullOrWhiteSpace(resultado.Mensaje));
    }

    [Fact]
    [Trait("AC", "AC-25")]
    public void Sin_fuente_no_se_acepta()
    {
        var resultado = ValidacionAfirmacion.Validar("Paper", Clasificacion.Tipico, null);

        Assert.False(resultado.EsExito);
        Assert.Contains("fuente", resultado.Mensaje);
    }

    [Fact]
    public void La_fuente_es_Atlas_sin_justificacion_o_criterio_con_justificacion_opcional()
    {
        // Atlas no tiene dónde llevar justificación; Criterio la lleva o no.
        Assert.DoesNotContain(typeof(Fuente.Atlas).GetProperties(), p => p.DeclaringType == typeof(Fuente.Atlas));
        Assert.Null(new Fuente.Criterio(null).Justificacion);
        Assert.Equal("Visto en 3 obras", new Fuente.Criterio("Visto en 3 obras").Justificacion);
        Assert.Equal(new Fuente.Atlas(), new Fuente.Atlas());
    }

    [Fact]
    public void No_hay_otras_fuentes_que_Atlas_y_criterio()
    {
        var derivadas = typeof(Fuente).Assembly.GetTypes()
            .Where(t => t != typeof(Fuente) && typeof(Fuente).IsAssignableFrom(t))
            .ToHashSet();

        Assert.Equal(new HashSet<Type> { typeof(Fuente.Atlas), typeof(Fuente.Criterio) }, derivadas);
        Assert.All(typeof(Fuente).GetConstructors(), c => Assert.False(c.IsPublic || c.IsFamily));
    }
}

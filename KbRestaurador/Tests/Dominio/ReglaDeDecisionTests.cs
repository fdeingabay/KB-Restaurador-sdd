using KbRestaurador.Dominio;
using KbRestaurador.Tests.Fixtures.Validacion;

namespace KbRestaurador.Tests.Dominio;

/// <summary>Regla de decisión y explicación (FR-030, FR-031, AC-37, AC-38).</summary>
public class ReglaDeDecisionTests
{
    private const Clasificacion T = Clasificacion.Tipico;
    private const Clasificacion P = Clasificacion.Posible;
    private const Clasificacion X = Clasificacion.Excluyente;

    public static TheoryData<string> ObrasAc37 => [.. ConjuntoAc37.Obras.Select(o => o.Identificador)];

    [Theory]
    [Trait("AC", "AC-37")]
    [MemberData(nameof(ObrasAc37))]
    public void Cada_obra_de_AC_37_obtiene_el_resultado_y_el_orden_calculados_a_mano(string identificador)
    {
        var esperado = ConjuntoAc37.Esperados.Single(e => e.Identificador == identificador);

        var resultado = Evaluar(identificador);

        Assert.Equal(identificador, resultado.Identificador);
        Assert.Equal(esperado.ProcesoDictaminado, resultado.ProcesoDictaminado.Id);
        Assert.Equal(esperado.Resultado, resultado.Resultado);
        Assert.Equal(esperado.Candidatos, ConjuntoAc37.DescribirCandidatos(resultado));
    }

    [Theory]
    [Trait("AC", "AC-38")]
    [MemberData(nameof(ObrasAc37))]
    public void Cada_obra_de_AC_37_explica_cada_descarte_con_su_afirmacion_y_su_fuente(string identificador)
    {
        var esperado = ConjuntoAc37.Esperados.Single(e => e.Identificador == identificador);

        var resultado = Evaluar(identificador);

        Assert.Equal(esperado.Descartados, ConjuntoAc37.DescribirDescartados(resultado));
        Assert.All(resultado.Descartados, d => Assert.NotEmpty(d.Motivos));
        Assert.All(resultado.Descartados.SelectMany(d => d.Motivos), m => Assert.Equal(Clasificacion.Excluyente, m.Clasificacion));
    }

    [Theory]
    [Trait("AC", "AC-37")]
    [MemberData(nameof(ObrasAc37))]
    public void Cada_proceso_es_candidato_o_descartado_una_sola_vez(string identificador)
    {
        var resultado = Evaluar(identificador);

        var ids = resultado.Candidatos.Select(c => c.Proceso.Id).Concat(resultado.Descartados.Select(d => d.Proceso.Id)).ToList();
        Assert.Equal(ConjuntoAc37.Procesos.Select(p => p.Id).Order(), ids.Order());
    }

    [Fact]
    [Trait("AC", "AC-38")]
    public void La_explicacion_lleva_la_fuente_y_la_justificacion_de_la_afirmacion_que_descarta()
    {
        var resultado = Evaluar("C-002");

        var salted = resultado.Descartados.Single(d => d.Proceso.Id == ConjuntoAc37.SaltedPaper);
        Assert.Equal(
        [
            new MotivoDeDescarte(new ValorObservado(ConjuntoAc37.Glass, "Glass"), X, new Fuente.Atlas()),
            new MotivoDeDescarte(new ValorObservado(ConjuntoAc37.Glossy, "Glossy"), X, new Fuente.Criterio("Sin brillo")),
        ], salted.Motivos);
    }

    [Theory]
    [InlineData(31)]
    [InlineData(7)]
    [InlineData(15)]
    public void Un_excluyente_descarta_en_cualquier_vista(int idFaceta)
    {
        var valor = idFaceta * 100 + 1;
        var resultado = Evaluar(
            [Proceso(1, "Uno"), Proceso(2, "Dos")],
            [new(1, valor, X, new Fuente.Atlas()), new(2, valor, T, new Fuente.Atlas())],
            Obra(2, valor));

        Assert.Equal([1], resultado.Descartados.Select(d => d.Proceso.Id));
        Assert.Equal([2], resultado.Candidatos.Select(c => c.Proceso.Id));
    }

    [Fact]
    public void Una_faceta_no_observada_no_interviene()
    {
        // Uno tiene un excluyente y Dos un típico en Brillo (701), que la obra no observa.
        var resultado = Evaluar(
            [Proceso(1, "Uno"), Proceso(2, "Dos")],
            [new(1, 701, X, new Fuente.Atlas()), new(2, 701, T, new Fuente.Atlas()), new(1, 3101, T, new Fuente.Atlas())],
            Obra(1, 3101));

        Assert.Empty(resultado.Descartados);
        Assert.Equal(["1 Uno T[V3101] P[]", "2 Dos T[] P[]"], ConjuntoAc37.DescribirCandidatos(resultado));
        Assert.Equal(TipoDeResultado.MismoProceso, resultado.Resultado);
    }

    [Fact]
    public void Cada_valor_observado_suma_por_separado_y_no_hay_pesos_por_faceta_ni_por_vista()
    {
        // Dos típicos en una faceta de Magnificación valen lo mismo que uno en Objeto y otro en
        // Superficie, y más que uno solo en Objeto.
        var resultado = Evaluar(
            [Proceso(1, "Magnificación"), Proceso(2, "Objeto y superficie"), Proceso(3, "Solo objeto")],
            [
                new(1, 1501, T, new Fuente.Atlas()), new(1, 1502, T, new Fuente.Atlas()),
                new(2, 3101, T, new Fuente.Atlas()), new(2, 701, T, new Fuente.Atlas()),
                new(3, 3101, T, new Fuente.Atlas()),
            ],
            Obra(3, 3101, 701, 1501, 1502));

        Assert.Equal(
            ["1 Magnificación T[V1501, V1502] P[]", "1 Objeto y superficie T[V3101, V701] P[]", "3 Solo objeto T[V3101] P[]"],
            ConjuntoAc37.DescribirCandidatos(resultado));
    }

    [Fact]
    public void Ordena_por_tipicos_y_a_igualdad_por_posibles()
    {
        var resultado = Evaluar(
            [Proceso(1, "A"), Proceso(2, "B"), Proceso(3, "C")],
            [
                new(1, 3101, P, new Fuente.Atlas()), new(1, 701, P, new Fuente.Atlas()), new(1, 1501, P, new Fuente.Atlas()),
                new(2, 3101, T, new Fuente.Atlas()),
                new(3, 3101, T, new Fuente.Atlas()), new(3, 701, P, new Fuente.Atlas()),
            ],
            Obra(1, 3101, 701, 1501));

        Assert.Equal(["1 C T[V3101] P[V701]", "2 B T[V3101] P[]", "3 A T[] P[V3101, V701, V1501]"],
            ConjuntoAc37.DescribirCandidatos(resultado));
        Assert.Equal(TipoDeResultado.CandidatosQueLoContienen, resultado.Resultado);
    }

    [Fact]
    public void Los_empates_comparten_puesto_el_siguiente_salta_y_dentro_van_por_nombre()
    {
        // InvariantCulture sin distinguir mayúsculas y, a igualdad, ordinal: Ábaco, Alfa, alfa, beta.
        var resultado = Evaluar(
            [Proceso(1, "beta"), Proceso(2, "alfa"), Proceso(3, "Alfa"), Proceso(4, "Ábaco"), Proceso(5, "Zeta")],
            [new(5, 3101, T, new Fuente.Atlas())],
            Obra(2, 3101));

        Assert.Equal(
            ["1 Zeta T[V3101] P[]", "2 Ábaco T[] P[]", "2 Alfa T[] P[]", "2 alfa T[] P[]", "2 beta T[] P[]"],
            ConjuntoAc37.DescribirCandidatos(resultado));
    }

    [Fact]
    public void Un_proceso_sin_ninguna_afirmacion_es_candidato_con_cero_y_cero()
    {
        var resultado = Evaluar(
            [Proceso(1, "Con afirmaciones"), Proceso(2, "Sin afirmaciones")],
            [new(1, 3101, T, new Fuente.Atlas())],
            Obra(1, 3101));

        Assert.Equal(["1 Con afirmaciones T[V3101] P[]", "2 Sin afirmaciones T[] P[]"], ConjuntoAc37.DescribirCandidatos(resultado));
    }

    [Fact]
    public void Es_mismo_proceso_solo_si_el_dictaminado_queda_primero_sin_empate()
    {
        Afirmacion[] afirmaciones = [new(1, 3101, T, new Fuente.Atlas()), new(2, 3101, T, new Fuente.Atlas())];
        ProcesoDeRegla[] procesos = [Proceso(1, "Uno"), Proceso(2, "Dos"), Proceso(3, "Tres")];

        Assert.Equal(TipoDeResultado.CandidatosQueLoContienen, Evaluar(procesos, afirmaciones, Obra(1, 3101)).Resultado);
        Assert.Equal(TipoDeResultado.CandidatosQueLoContienen, Evaluar(procesos, afirmaciones, Obra(3, 3101)).Resultado);
        Assert.Equal(TipoDeResultado.MismoProceso,
            Evaluar(procesos, [.. afirmaciones, new(1, 701, P, new Fuente.Atlas())], Obra(1, 3101, 701)).Resultado);
    }

    [Fact]
    public void Es_incompatible_si_el_dictaminado_fue_descartado_aunque_haya_candidatos()
    {
        var resultado = Evaluar(
            [Proceso(1, "Uno"), Proceso(2, "Dos")],
            [new(1, 3101, X, new Fuente.Criterio(null)), new(1, 701, T, new Fuente.Atlas())],
            Obra(1, 3101, 701));

        Assert.Equal(TipoDeResultado.Incompatible, resultado.Resultado);
        Assert.Equal(["2 Dos T[] P[]"], ConjuntoAc37.DescribirCandidatos(resultado));
        Assert.Equal(["Uno: V3101 excluyente (criterio)"], ConjuntoAc37.DescribirDescartados(resultado));
    }

    [Fact]
    public void Sin_ningun_candidato_es_incompatible()
    {
        var resultado = Evaluar(
            [Proceso(1, "Uno")],
            [new(1, 3101, X, new Fuente.Atlas())],
            Obra(1, 3101));

        Assert.Equal(TipoDeResultado.Incompatible, resultado.Resultado);
        Assert.Empty(resultado.Candidatos);
    }

    [Fact]
    public void Un_dictaminado_que_no_esta_entre_los_procesos_es_un_error_de_uso()
    {
        Assert.Throws<ArgumentException>(() => Evaluar([Proceso(1, "Uno")], [], Obra(9, 3101)));
    }

    private static ResultadoObra Evaluar(string identificador) =>
        ReglaDeDecision.Evaluar(
            ConjuntoAc37.Procesos, ConjuntoAc37.Afirmaciones, ConjuntoAc37.Obras.Single(o => o.Identificador == identificador));

    private static ResultadoObra Evaluar(ProcesoDeRegla[] procesos, Afirmacion[] afirmaciones, ObraAEvaluar obra) =>
        ReglaDeDecision.Evaluar(procesos, afirmaciones.Select(a => a.ParaRegla()).ToList(), obra);

    private static ProcesoDeRegla Proceso(int id, string nombre) => new(id, nombre);

    private static ObraAEvaluar Obra(int dictaminado, params int[] valores) =>
        new("O-1", dictaminado, valores.Select(v => new ValorObservado(v, $"V{v}")).ToList());

    private sealed record Afirmacion(int Proceso, int Valor, Clasificacion Clasificacion, Fuente Fuente)
    {
        public AfirmacionDeRegla ParaRegla() => new(Proceso, Valor, Clasificacion, Fuente);
    }
}

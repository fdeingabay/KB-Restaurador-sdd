using KbRestaurador.Dominio;
using KbRestaurador.Features.Validacion;
using KbRestaurador.Infrastructure;
using KbRestaurador.Tests.Fixtures.Validacion;
using KbRestaurador.Tests.Soporte;

namespace KbRestaurador.Tests.Features.Validacion;

/// <summary>Ejecución del conjunto de control contra la base, sin escribir nada (FR-030 a FR-033).</summary>
public sealed class EjecutarConjuntoTests : IDisposable
{
    private readonly ConstructorDeBase _constructor = new();

    public void Dispose() => _constructor.Dispose();

    private BaseDeDatos Base => _constructor.Base;

    public static TheoryData<string> ObrasAc37 => [.. ConjuntoAc37.Obras.Select(o => o.Identificador)];

    [Theory]
    [Trait("AC", "AC-37")]
    [Trait("AC", "AC-38")]
    [MemberData(nameof(ObrasAc37))]
    public void Cada_obra_cargada_en_la_base_obtiene_el_resultado_el_orden_y_la_explicacion_esperados(string identificador)
    {
        ConjuntoAc37.Cargar(_constructor);
        var esperado = ConjuntoAc37.Esperados.Single(e => e.Identificador == identificador);

        var ejecucion = Ejecutar();

        var resultado = ejecucion.Obras.Single(o => o.Identificador == identificador);
        Assert.Equal(esperado.ProcesoDictaminado, resultado.ProcesoDictaminado.Id);
        Assert.Equal(esperado.Resultado, resultado.Resultado);
        Assert.Equal(esperado.Candidatos, ConjuntoAc37.DescribirCandidatos(resultado));
        Assert.Equal(esperado.Descartados, ConjuntoAc37.DescribirDescartados(resultado));
    }

    [Fact]
    [Trait("AC", "AC-37")]
    public void Las_obras_van_en_el_orden_del_conjunto()
    {
        ConjuntoAc37.Cargar(_constructor);

        Assert.Equal(ConjuntoAc37.Obras.Select(o => o.Identificador), Ejecutar().Obras.Select(o => o.Identificador));
    }

    [Fact]
    [Trait("AC", "AC-39")]
    public void El_resumen_coincide_con_el_reporte_obra_por_obra()
    {
        ConjuntoAc37.Cargar(_constructor);

        var ejecucion = Ejecutar();

        Assert.Equal(ConjuntoAc37.ResumenEsperado, ejecucion.Resumen.Cifras);
        Assert.All(ejecucion.Resumen.Cifras, c =>
            Assert.Equal(ejecucion.Obras.Count(o => o.Resultado == c.Resultado), c.Cantidad));
    }

    [Fact]
    public void Intervienen_todos_los_procesos_marcados_o_no_en_el_acervo()
    {
        ConjuntoAc37.Cargar(_constructor);
        Assert.DoesNotContain(ConjuntoAc37.Cyanotype, ConjuntoAc37.EnAcervo);

        var b010 = Ejecutar().Obras.Single(o => o.Identificador == "B-010");

        Assert.Equal(ConjuntoAc37.Cyanotype, b010.Candidatos[0].Proceso.Id);
        Assert.Equal(ConjuntoAc37.Procesos.Count, b010.Candidatos.Count + b010.Descartados.Count);
    }

    [Fact]
    [Trait("AC", "AC-36")]
    public void Una_obra_borrada_no_aparece_en_la_ejecucion()
    {
        ConjuntoAc37.Cargar(_constructor);
        var d001 = new ListarObras(Base).Ejecutar().Single(o => o.Identificador == "D-001").Id;
        Assert.True(new BorrarObra(Base).Ejecutar(d001).EsExito);

        var ejecucion = Ejecutar();

        Assert.Equal(["A-001", "A-002", "B-010", "B-011", "C-001", "C-002"], ejecucion.Obras.Select(o => o.Identificador));
        Assert.Equal(2, ejecucion.Resumen.CifraDe(TipoDeResultado.MismoProceso).Cantidad);
    }

    [Fact]
    public void Con_el_conjunto_vacio_avisa_que_hace_falta_al_menos_una_obra()
    {
        _constructor.ConEjemplo().Construir();

        var resultado = new EjecutarConjunto(Base).Ejecutar();

        Assert.False(resultado.EsExito);
        Assert.Equal("Hace falta al menos una obra", resultado.Mensaje);
    }

    [Fact]
    [Trait("AC", "AC-21")]
    [Trait("AC", "AC-58")]
    public void Ejecutar_no_cambia_nada_de_la_base_y_al_reabrir_no_queda_ningun_resultado()
    {
        ConjuntoAc37.Cargar(_constructor);
        Assert.True(Base.Guardar((c, t) =>
        {
            using var comando = c.CreateCommand();
            comando.Transaction = t;
            comando.CommandText = $"""
                INSERT INTO termino_espanol (valor_id, termino) VALUES ({ConjuntoAc37.Paper}, 'Papel');
                INSERT INTO sesion (clave, valor) VALUES ('ultimo_proceso', '{ConjuntoAc37.Albumen}');
                """;
            comando.ExecuteNonQuery();
        }).EsExito);
        var excluyentes = Escalar(Base, "SELECT COUNT(*) FROM afirmacion WHERE clasificacion = 'excluyente'");
        var antes = Contenido(Base);
        Assert.Contains("termino_espanol|", antes);
        Assert.Contains("marca_acervo|", antes);
        Assert.Contains("sesion|", antes);

        Ejecutar();
        Ejecutar();

        Assert.Equal(antes, Contenido(Base));
        Assert.Equal(antes, Contenido(_constructor.Reabrir()));
        Assert.Equal(excluyentes, Escalar(Base, "SELECT COUNT(*) FROM afirmacion WHERE clasificacion = 'excluyente'"));
        Assert.Equal(11L, excluyentes);
    }

    private Ejecucion Ejecutar()
    {
        var resultado = new EjecutarConjunto(Base).Ejecutar();
        Assert.True(resultado.EsExito, resultado.Mensaje);
        return resultado.Valor!;
    }

    private static object? Escalar(BaseDeDatos baseDeDatos, string sql) => baseDeDatos.Leer(c =>
    {
        using var comando = c.CreateCommand();
        comando.CommandText = sql;
        return comando.ExecuteScalar();
    });

    /// <summary>Esquema y contenido de todas las tablas, ordenados, para comparar antes y después.</summary>
    private static string Contenido(BaseDeDatos baseDeDatos) => baseDeDatos.Leer(c =>
    {
        var lineas = new List<string>();
        var tablas = new List<string>();
        using (var esquema = c.CreateCommand())
        {
            esquema.CommandText = "SELECT type, name, sql FROM sqlite_master ORDER BY type, name";
            using var lector = esquema.ExecuteReader();
            while (lector.Read())
            {
                lineas.Add($"esquema|{lector.GetString(0)}|{lector.GetString(1)}|{(lector.IsDBNull(2) ? "" : lector.GetString(2))}");
                if (lector.GetString(0) == "table" && !lector.GetString(1).StartsWith("sqlite_", StringComparison.Ordinal))
                    tablas.Add(lector.GetString(1));
            }
        }

        foreach (var tabla in tablas)
        {
            using var comando = c.CreateCommand();
            comando.CommandText = $"SELECT * FROM {tabla}";
            using var lector = comando.ExecuteReader();
            var filas = new List<string>();
            while (lector.Read())
                filas.Add($"{tabla}|" + string.Join("|", Enumerable.Range(0, lector.FieldCount).Select(i => lector.GetValue(i))));
            filas.Sort(StringComparer.Ordinal);
            lineas.AddRange(filas);
        }

        return string.Join("\n", lineas);
    });
}

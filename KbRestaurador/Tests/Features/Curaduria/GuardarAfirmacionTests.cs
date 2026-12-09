using KbRestaurador.Dominio;
using KbRestaurador.Features.Curaduria;
using KbRestaurador.Infrastructure;
using KbRestaurador.Tests.Soporte;
using Ejemplo = KbRestaurador.Tests.Soporte.ConstructorDeBase.Ejemplo;

namespace KbRestaurador.Tests.Features.Curaduria;

/// <summary>Clasificar y retirar afirmaciones (FR-017 a FR-020, FR-037, FR-038).</summary>
/// <remarks>Albumen (M = 2) tiene Soporte A en sus dos especímenes y ninguno con Soporte B.</remarks>
public sealed class GuardarAfirmacionTests : IDisposable
{
    private static readonly int SoporteA = Ejemplo.Valor(31, 1);
    private static readonly int SoporteB = Ejemplo.Valor(31, 2);
    private static readonly int BrilloA = Ejemplo.Valor(7, 1);
    private static readonly int ColorA = Ejemplo.Valor(35, 1);

    private readonly ConstructorDeBase _constructor = new();

    public GuardarAfirmacionTests()
    {
        _constructor.ConEjemplo(conUnknown: true).Construir();
    }

    public void Dispose() => _constructor.Dispose();

    private BaseDeDatos Base => _constructor.Base;

    [Fact]
    [Trait("AC", "AC-22")]
    public void Un_valor_con_cero_de_M_se_clasifica_excluyente_con_fuente_y_se_conserva_al_reabrir()
    {
        var antes = Fila(new AbrirFicha(Base).Ejecutar(Ejemplo.Albumina), SoporteB);
        Assert.Equal("0 de 2", antes.Especimenes);
        Assert.Null(antes.Afirmacion);

        var resultado = new GuardarAfirmacion(Base)
            .Ejecutar(Ejemplo.Albumina, SoporteB, Clasificacion.Excluyente, new Fuente.Criterio("Nunca sobre vidrio"));

        Assert.True(resultado.EsExito);
        var despues = Fila(new AbrirFicha(_constructor.Reabrir()).Ejecutar(Ejemplo.Albumina), SoporteB);
        Assert.Equal(new AfirmacionVigente(Clasificacion.Excluyente, new Fuente.Criterio("Nunca sobre vidrio")), despues.Afirmacion);
    }

    [Fact]
    [Trait("AC", "AC-23")]
    public void Tipico_pasa_a_posible_conservando_la_fuente_y_despues_a_sin_datos()
    {
        var fuente = new Fuente.Criterio("Visto en la colección");
        Assert.True(new GuardarAfirmacion(Base).Ejecutar(Ejemplo.Albumina, SoporteA, Clasificacion.Tipico, fuente).EsExito);
        var tipico = Fila(new AbrirFicha(Base).Ejecutar(Ejemplo.Albumina), SoporteA).Afirmacion;
        Assert.Equal(new AfirmacionVigente(Clasificacion.Tipico, fuente), tipico);

        // La ficha precarga la fuente vigente; si no se cambia, se guarda la misma.
        Assert.True(new GuardarAfirmacion(Base).Ejecutar(Ejemplo.Albumina, SoporteA, Clasificacion.Posible, tipico!.Fuente).EsExito);
        Assert.Equal(new AfirmacionVigente(Clasificacion.Posible, fuente),
            Fila(new AbrirFicha(Base).Ejecutar(Ejemplo.Albumina), SoporteA).Afirmacion);

        Assert.True(new RetirarAfirmacion(Base).Ejecutar(Ejemplo.Albumina, SoporteA).EsExito);
        Assert.Null(Fila(new AbrirFicha(Base).Ejecutar(Ejemplo.Albumina), SoporteA).Afirmacion);
        Assert.Equal(0L, Escalar(Base, "SELECT COUNT(*) FROM afirmacion"));
    }

    [Fact]
    [Trait("AC", "AC-24")]
    public void Clasificar_parte_de_los_pares_y_reabrir_conserva_esos_y_el_resto_es_sin_datos()
    {
        var guardar = new GuardarAfirmacion(Base);
        Assert.True(guardar.Ejecutar(Ejemplo.Albumina, SoporteA, Clasificacion.Tipico, new Fuente.Atlas()).EsExito);
        Assert.True(guardar.Ejecutar(Ejemplo.Albumina, BrilloA, Clasificacion.Posible, new Fuente.Criterio(null)).EsExito);
        Assert.True(guardar.Ejecutar(Ejemplo.Albumina, ColorA, Clasificacion.Excluyente, new Fuente.Criterio("Nunca coloreada")).EsExito);

        var baseReabierta = _constructor.Reabrir();
        var albumina = Filas(new AbrirFicha(baseReabierta).Ejecutar(Ejemplo.Albumina)).ToList();
        var clasificados = albumina.Where(f => f.Afirmacion is not null)
            .ToDictionary(f => f.IdValor, f => f.Afirmacion!.Clasificacion);
        Assert.Equal(new Dictionary<int, Clasificacion>
        {
            [SoporteA] = Clasificacion.Tipico,
            [BrilloA] = Clasificacion.Posible,
            [ColorA] = Clasificacion.Excluyente,
        }, clasificados);
        Assert.Equal(albumina.Count - 3, albumina.Count(f => f.Afirmacion is null));
        Assert.All(Filas(new AbrirFicha(baseReabierta).Ejecutar(Ejemplo.Platino)), f => Assert.Null(f.Afirmacion));
        Assert.Equal(1L, Escalar(baseReabierta, "SELECT COUNT(*) FROM afirmacion WHERE clasificacion = 'excluyente'"));
    }

    [Theory]
    [Trait("AC", "AC-25")]
    [InlineData("NULL, NULL, NULL")]
    [InlineData("NULL, 1, 3")]
    [InlineData("'otra', NULL, NULL")]
    public void La_base_rechaza_una_afirmacion_sin_fuente(string fuenteInstantaneaYRecurso)
    {
        var resultado = Base.Guardar((c, t) =>
        {
            using var comando = c.CreateCommand();
            comando.Transaction = t;
            comando.CommandText =
                "INSERT INTO afirmacion (proceso_id, valor_id, clasificacion, fuente, instantanea_id, recurso_id) " +
                $"VALUES ({Ejemplo.Albumina}, {SoporteA}, 'tipico', {fuenteInstantaneaYRecurso})";
            comando.ExecuteNonQuery();
        });

        Assert.False(resultado.EsExito);
        Assert.Equal(0L, Escalar(Base, "SELECT COUNT(*) FROM afirmacion"));
    }

    [Fact]
    [Trait("AC", "AC-25")]
    public void Sin_fuente_no_se_guarda()
    {
        var resultado = new GuardarAfirmacion(Base).Ejecutar(Ejemplo.Albumina, SoporteA, Clasificacion.Tipico, null!);

        Assert.False(resultado.EsExito);
        Assert.Contains("fuente", resultado.Mensaje);
        Assert.Equal(0L, Escalar(Base, "SELECT COUNT(*) FROM afirmacion"));
        Assert.Equal(0L, Escalar(Base, "SELECT COUNT(*) FROM afirmacion WHERE fuente IS NULL"));
    }

    [Fact]
    [Trait("AC", "AC-26")]
    public void Con_fuente_Atlas_remite_a_la_instantanea_y_a_la_busqueda_del_valor_y_criterio_sin_justificacion_queda_nula()
    {
        var guardar = new GuardarAfirmacion(Base);
        Assert.True(guardar.Ejecutar(Ejemplo.Albumina, SoporteA, Clasificacion.Tipico, new Fuente.Atlas()).EsExito);
        Assert.True(guardar.Ejecutar(Ejemplo.Albumina, BrilloA, Clasificacion.Posible, new Fuente.Criterio(null)).EsExito);

        var filas = Filas(_constructor.Reabrir(),
            "SELECT valor_id, fuente, justificacion, instantanea_id, recurso_id FROM afirmacion ORDER BY valor_id");

        Assert.Equal(
        [
            [(long)BrilloA, "criterio", null, null, null],
            [(long)SoporteA, "atlas", null, (long)ConstructorDeBase.IdInstantanea, (long)_constructor.RecursoDeBusqueda(SoporteA)],
        ], filas);
        Assert.Equal($"https://www.rit.edu/ipi/graphicsatlas/api/images/process-search?items={SoporteA}",
            Escalar(Base, $"SELECT url FROM recurso WHERE id = {_constructor.RecursoDeBusqueda(SoporteA)}"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Una_justificacion_vacia_o_solo_espacios_queda_nula(string justificacion)
    {
        Assert.True(new GuardarAfirmacion(Base)
            .Ejecutar(Ejemplo.Albumina, SoporteA, Clasificacion.Tipico, new Fuente.Criterio(justificacion)).EsExito);

        Assert.Equal(DBNull.Value, Escalar(Base, "SELECT justificacion FROM afirmacion") ?? DBNull.Value);
        Assert.Equal(new Fuente.Criterio(null), Fila(new AbrirFicha(Base).Ejecutar(Ejemplo.Albumina), SoporteA).Afirmacion!.Fuente);
    }

    [Fact]
    public void Cambiar_de_Atlas_a_criterio_reemplaza_la_fila_sin_dejar_la_referencia_al_recurso()
    {
        var guardar = new GuardarAfirmacion(Base);
        Assert.True(guardar.Ejecutar(Ejemplo.Albumina, SoporteA, Clasificacion.Tipico, new Fuente.Atlas()).EsExito);
        Assert.True(guardar.Ejecutar(Ejemplo.Albumina, SoporteA, Clasificacion.Tipico, new Fuente.Criterio("Mejor así")).EsExito);

        Assert.Equal(
            [[(long)SoporteA, "criterio", "Mejor así", null, null]],
            Filas(Base, "SELECT valor_id, fuente, justificacion, instantanea_id, recurso_id FROM afirmacion"));
    }

    [Fact]
    public void Unknown_no_se_clasifica_y_no_toca_la_base()
    {
        var resultado = new GuardarAfirmacion(Base)
            .Ejecutar(Ejemplo.Platino, Ejemplo.UnknownSoporte, Clasificacion.Tipico, new Fuente.Atlas());

        Assert.False(resultado.EsExito);
        Assert.Contains("Unknown", resultado.Mensaje);
        Assert.Equal(0L, Escalar(_constructor.Reabrir(), "SELECT COUNT(*) FROM afirmacion"));
    }

    [Theory]
    [InlineData(999_999, 3101)]
    [InlineData(10, 999_999)]
    public void Un_valor_o_un_proceso_inexistente_no_se_clasifica(int idProceso, int idValor)
    {
        var resultado = new GuardarAfirmacion(Base).Ejecutar(idProceso, idValor, Clasificacion.Posible, new Fuente.Criterio(null));

        Assert.False(resultado.EsExito);
        Assert.False(string.IsNullOrWhiteSpace(resultado.Mensaje));
        Assert.Equal(0L, Escalar(Base, "SELECT COUNT(*) FROM afirmacion"));
    }

    [Fact]
    public void Retirar_un_par_sin_afirmacion_no_falla()
    {
        Assert.True(new RetirarAfirmacion(Base).Ejecutar(Ejemplo.Albumina, SoporteB).EsExito);
    }

    [Fact]
    public void Si_el_guardado_falla_guardar_y_retirar_devuelven_Falla_en_espanol_y_queda_lo_anterior()
    {
        Assert.True(new GuardarAfirmacion(Base)
            .Ejecutar(Ejemplo.Albumina, SoporteA, Clasificacion.Tipico, new Fuente.Criterio("Original")).EsExito);
        _constructor.FallarGuardadosEn("afirmacion");

        var cambiar = new GuardarAfirmacion(Base)
            .Ejecutar(Ejemplo.Albumina, SoporteA, Clasificacion.Excluyente, new Fuente.Atlas());
        var agregar = new GuardarAfirmacion(Base)
            .Ejecutar(Ejemplo.Albumina, BrilloA, Clasificacion.Posible, new Fuente.Atlas());
        var retirar = new RetirarAfirmacion(Base).Ejecutar(Ejemplo.Albumina, SoporteA);

        Assert.All(new[] { cambiar, agregar, retirar }, r =>
        {
            Assert.False(r.EsExito);
            Assert.Contains("No se pudo guardar", r.Mensaje);
        });
        var ficha = new AbrirFicha(_constructor.Reabrir()).Ejecutar(Ejemplo.Albumina);
        Assert.Equal(new AfirmacionVigente(Clasificacion.Tipico, new Fuente.Criterio("Original")), Fila(ficha, SoporteA).Afirmacion);
        Assert.Null(Fila(ficha, BrilloA).Afirmacion);
    }

    private static IEnumerable<FilaDeFicha> Filas(FichaDeProceso ficha) =>
        ficha.Vistas.SelectMany(v => v.Facetas).SelectMany(f => f.Filas);

    private static FilaDeFicha Fila(FichaDeProceso ficha, int idValor) => Filas(ficha).Single(f => f.IdValor == idValor);

    private static object? Escalar(BaseDeDatos baseDeDatos, string sql) => baseDeDatos.Leer(c =>
    {
        using var comando = c.CreateCommand();
        comando.CommandText = sql;
        return comando.ExecuteScalar();
    });

    private static List<object?[]> Filas(BaseDeDatos baseDeDatos, string sql) => baseDeDatos.Leer(c =>
    {
        using var comando = c.CreateCommand();
        comando.CommandText = sql;
        using var lector = comando.ExecuteReader();
        var filas = new List<object?[]>();
        while (lector.Read())
            filas.Add(Enumerable.Range(0, lector.FieldCount).Select(i => lector.IsDBNull(i) ? null : lector.GetValue(i)).ToArray());
        return filas;
    });
}

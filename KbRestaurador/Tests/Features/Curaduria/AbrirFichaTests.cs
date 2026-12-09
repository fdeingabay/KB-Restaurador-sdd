using KbRestaurador.Dominio;
using KbRestaurador.Features.Curaduria;
using KbRestaurador.Infrastructure;
using KbRestaurador.Tests.Soporte;
using Ejemplo = KbRestaurador.Tests.Soporte.ConstructorDeBase.Ejemplo;

namespace KbRestaurador.Tests.Features.Curaduria;

/// <summary>Ficha de un proceso (FR-013 a FR-018, FR-025, FR-038).</summary>
/// <remarks>
/// <see cref="ConstructorDeBase.ConEjemplo"/> con <c>Unknown</c> en Soporte, más un valor de Soporte con
/// id 3100 agregado al final: el orden de <c>filters</c> (3101, 3102, 3100) no es el de los ids.
/// Albumen tiene los especímenes 1 (3101, 701, 1501) y 2 (3101, 702): M = 2.
/// </remarks>
public sealed class AbrirFichaTests : IDisposable
{
    private const int UltimoDeSoporte = 3100;
    private static readonly int SoporteA = Ejemplo.Valor(31, 1);
    private static readonly int SoporteB = Ejemplo.Valor(31, 2);
    private static readonly int BrilloA = Ejemplo.Valor(7, 1);
    private static readonly int BrilloB = Ejemplo.Valor(7, 2);
    private static readonly int EstructuraA = Ejemplo.Valor(15, 1);

    private readonly ConstructorDeBase _constructor = new();

    public AbrirFichaTests()
    {
        _constructor.ConEjemplo(conUnknown: true).ConValor(31, UltimoDeSoporte, "Soporte agregado al final").Construir();
    }

    public void Dispose() => _constructor.Dispose();

    private BaseDeDatos Base => _constructor.Base;

    [Fact]
    public void Trae_nombre_seccion_tipo_y_M_del_proceso()
    {
        var albumina = new AbrirFicha(Base).Ejecutar(Ejemplo.Albumina);
        var sinEspecimenes = new AbrirFicha(Base).Ejecutar(Ejemplo.ProcesoSinEspecimenes);

        Assert.Equal((Ejemplo.Albumina, "Albumen", "Photographic", "Prints", 2),
            (albumina.IdProceso, albumina.Nombre, albumina.Seccion, albumina.Tipo, albumina.M));
        Assert.Equal(("Collotype", "Photomechanical", 0), (sinEspecimenes.Nombre, sinEspecimenes.Seccion, sinEspecimenes.M));
    }

    [Fact]
    [Trait("AC", "AC-17")]
    public void Tres_vistas_en_orden_con_cada_una_de_las_9_facetas_una_vez_con_nombre_en_espanol_y_del_Atlas()
    {
        var ficha = new AbrirFicha(Base).Ejecutar(Ejemplo.Albumina);

        Assert.Equal([Vista.Objeto, Vista.Superficie, Vista.Magnificacion], ficha.Vistas.Select(v => v.Vista));
        var facetas = ficha.Vistas.SelectMany(v => v.Facetas.Select(f => (v.Vista, f.IdFaceta, f.NombreEspanol, f.NombreAtlas)));
        var esperadas = TablaDeFacetas.Facetas.Select(f => (f.Vista, f.IdFaceta, f.NombreEspanol, f.NombreAtlasEsperado));
        Assert.Equal(esperadas, facetas);
    }

    [Fact]
    [Trait("AC", "AC-17")]
    public void El_nombre_del_Atlas_de_la_faceta_es_el_que_llego()
    {
        Ejecutar(Base, "UPDATE faceta SET nombre = '  layer structure  -textured ' WHERE id = 27");

        var faceta = new AbrirFicha(Base).Ejecutar(Ejemplo.Albumina).Vistas
            .SelectMany(v => v.Facetas).Single(f => f.IdFaceta == 27);

        Assert.Equal("  layer structure  -textured ", faceta.NombreAtlas);
        Assert.Equal("Estructura de capas – texturada", faceta.NombreEspanol);
    }

    [Fact]
    [Trait("AC", "AC-18")]
    public void Cada_faceta_trae_todos_sus_valores_del_vocabulario_en_el_orden_de_filters_con_N_de_M()
    {
        var ficha = new AbrirFicha(Base).Ejecutar(Ejemplo.Albumina);

        var soporte = Faceta(ficha, 31).Filas;
        Assert.Equal([SoporteA, SoporteB, UltimoDeSoporte], soporte.Select(f => f.IdValor));
        Assert.Equal(["Primary Support A", "Primary Support B", "Soporte agregado al final"], soporte.Select(f => f.NombreAtlas));
        Assert.Equal([2, 0, 0], soporte.Select(f => f.N));
        Assert.Equal(["2 de 2", "0 de 2", "0 de 2"], soporte.Select(f => f.Especimenes));

        var brillo = Faceta(ficha, 7).Filas;
        Assert.Equal([(BrilloA, "1 de 2"), (BrilloB, "1 de 2")], brillo.Select(f => (f.IdValor, f.Especimenes)));

        Assert.All(ficha.Vistas.SelectMany(v => v.Facetas), f => Assert.Equal(f.IdFaceta == 31 ? 3 : 2, f.Filas.Count));
    }

    [Fact]
    [Trait("AC", "AC-18")]
    public void Los_valores_con_N_mayor_que_cero_son_la_union_de_los_valores_de_sus_especimenes()
    {
        var ficha = new AbrirFicha(Base).Ejecutar(Ejemplo.Albumina);

        var conDatos = Filas(ficha).Where(f => f.N > 0).Select(f => f.IdValor).ToHashSet();
        Assert.Equal(new HashSet<int> { SoporteA, BrilloA, BrilloB, EstructuraA }, conDatos);
    }

    [Fact]
    public void Con_M_cero_todos_los_valores_dan_cero_de_cero()
    {
        var ficha = new AbrirFicha(Base).Ejecutar(Ejemplo.ProcesoSinEspecimenes);

        Assert.All(Filas(ficha), f => Assert.Equal("0 de 0", f.Especimenes));
    }

    [Fact]
    [Trait("AC", "AC-51")]
    public void Unknown_no_aparece_aunque_un_especimen_del_proceso_lo_tenga()
    {
        var ficha = new AbrirFicha(Base).Ejecutar(Ejemplo.Platino);

        Assert.DoesNotContain(Filas(ficha), f => f.IdValor == Ejemplo.UnknownSoporte);
        Assert.DoesNotContain(Filas(ficha), f => f.NombreAtlas == "Unknown");
        // Platinum 2 solo tiene Unknown en Soporte: cuenta en M, no en ningún N de Soporte.
        Assert.Equal(2, ficha.M);
        Assert.Equal(1, Faceta(ficha, 31).Filas.Sum(f => f.N));
    }

    [Fact]
    [Trait("AC", "AC-15")]
    public void Con_termino_cargado_lo_muestra_y_sin_termino_el_espanol_es_nulo()
    {
        Ejecutar(Base, $"INSERT INTO termino_espanol (valor_id, termino) VALUES ({SoporteA}, 'Papel')");

        var ficha = new AbrirFicha(Base).Ejecutar(Ejemplo.Albumina);

        var conTermino = Fila(ficha, SoporteA);
        var sinTermino = Fila(ficha, SoporteB);
        Assert.Equal(("Primary Support A", "Papel"), (conTermino.NombreAtlas, conTermino.TerminoEspanol));
        Assert.Equal(("Primary Support B", (string?)null), (sinTermino.NombreAtlas, sinTermino.TerminoEspanol));
        Assert.All(Filas(ficha).Where(f => f.IdValor != SoporteA), f => Assert.Null(f.TerminoEspanol));
    }

    [Fact]
    [Trait("AC", "AC-20")]
    public void Recien_ingestada_no_hay_afirmaciones_ni_excluyentes_tampoco_en_los_valores_con_N_cero()
    {
        foreach (var proceso in new[] { Ejemplo.Albumina, Ejemplo.Platino, Ejemplo.ProcesoSinEspecimenes })
        {
            var filas = Filas(new AbrirFicha(Base).Ejecutar(proceso)).ToList();

            Assert.Contains(filas, f => f.N == 0);
            Assert.All(filas, f => Assert.Null(f.Afirmacion));
        }

        Assert.Equal(0L, Escalar(Base, "SELECT COUNT(*) FROM afirmacion"));
    }

    [Fact]
    public void Cada_fila_trae_la_afirmacion_vigente_con_clasificacion_fuente_y_justificacion()
    {
        var recurso = _constructor.RecursoDeBusqueda(SoporteA);
        Ejecutar(Base,
            "INSERT INTO afirmacion (proceso_id, valor_id, clasificacion, fuente, justificacion, instantanea_id, recurso_id) VALUES " +
            $"({Ejemplo.Albumina}, {SoporteA}, 'tipico', 'atlas', NULL, 1, {recurso}), " +
            $"({Ejemplo.Albumina}, {SoporteB}, 'excluyente', 'criterio', 'Nunca sobre vidrio', NULL, NULL), " +
            $"({Ejemplo.Albumina}, {BrilloA}, 'posible', 'criterio', NULL, NULL, NULL), " +
            $"({Ejemplo.Platino}, {BrilloB}, 'tipico', 'criterio', NULL, NULL, NULL)");

        var ficha = new AbrirFicha(Base).Ejecutar(Ejemplo.Albumina);

        Assert.Equal(new AfirmacionVigente(Clasificacion.Tipico, new Fuente.Atlas()), Fila(ficha, SoporteA).Afirmacion);
        Assert.Equal(new AfirmacionVigente(Clasificacion.Excluyente, new Fuente.Criterio("Nunca sobre vidrio")),
            Fila(ficha, SoporteB).Afirmacion);
        Assert.Equal(new AfirmacionVigente(Clasificacion.Posible, new Fuente.Criterio(null)), Fila(ficha, BrilloA).Afirmacion);
        Assert.Null(Fila(ficha, BrilloB).Afirmacion);
    }

    [Fact]
    public void Guarda_el_ultimo_proceso_abierto_en_la_misma_llamada()
    {
        Assert.Null(Escalar(Base, "SELECT valor FROM sesion WHERE clave = 'ultimo_proceso'"));

        new AbrirFicha(Base).Ejecutar(Ejemplo.Albumina);
        Assert.Equal(Ejemplo.Albumina.ToString(), Escalar(_constructor.Reabrir(), "SELECT valor FROM sesion WHERE clave = 'ultimo_proceso'"));

        new AbrirFicha(Base).Ejecutar(Ejemplo.Platino);
        Assert.Equal(Ejemplo.Platino.ToString(), Escalar(_constructor.Reabrir(), "SELECT valor FROM sesion WHERE clave = 'ultimo_proceso'"));
        Assert.Equal(1L, Escalar(Base, "SELECT COUNT(*) FROM sesion"));
    }

    [Fact]
    public void Un_proceso_inexistente_es_un_error_de_uso()
    {
        Assert.Throws<ArgumentException>(() => new AbrirFicha(Base).Ejecutar(999_999));

        Assert.Equal(0L, Escalar(Base, "SELECT COUNT(*) FROM sesion"));
    }

    private static FacetaDeFicha Faceta(FichaDeProceso ficha, int idFaceta) =>
        ficha.Vistas.SelectMany(v => v.Facetas).Single(f => f.IdFaceta == idFaceta);

    private static IEnumerable<FilaDeFicha> Filas(FichaDeProceso ficha) =>
        ficha.Vistas.SelectMany(v => v.Facetas).SelectMany(f => f.Filas);

    private static FilaDeFicha Fila(FichaDeProceso ficha, int idValor) => Filas(ficha).Single(f => f.IdValor == idValor);

    private static void Ejecutar(BaseDeDatos baseDeDatos, string sql) =>
        Assert.True(baseDeDatos.Guardar((c, t) =>
        {
            using var comando = c.CreateCommand();
            comando.Transaction = t;
            comando.CommandText = sql;
            comando.ExecuteNonQuery();
        }).EsExito);

    private static object? Escalar(BaseDeDatos baseDeDatos, string sql) => baseDeDatos.Leer(c =>
    {
        using var comando = c.CreateCommand();
        comando.CommandText = sql;
        return comando.ExecuteScalar();
    });
}

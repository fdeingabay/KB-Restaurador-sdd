using KbRestaurador.Dominio;
using KbRestaurador.Features.Validacion;
using KbRestaurador.Infrastructure;
using KbRestaurador.Tests.Soporte;
using Ejemplo = KbRestaurador.Tests.Soporte.ConstructorDeBase.Ejemplo;

namespace KbRestaurador.Tests.Features.Validacion;

/// <summary>Alta, edición, lectura, lista y borrado de obras del conjunto de control (FR-026 a FR-029).</summary>
public sealed class ObrasTests : IDisposable
{
    private static readonly int SoporteA = Ejemplo.Valor(31, 1);
    private static readonly int SoporteB = Ejemplo.Valor(31, 2);
    private static readonly int BrilloA = Ejemplo.Valor(7, 1);
    private static readonly int BrilloB = Ejemplo.Valor(7, 2);
    private static readonly int EstructuraA = Ejemplo.Valor(15, 1);

    private readonly ConstructorDeBase _constructor = new();

    public ObrasTests()
    {
        _constructor.ConEjemplo(conUnknown: true).Construir();
    }

    public void Dispose() => _constructor.Dispose();

    private BaseDeDatos Base => _constructor.Base;

    [Fact]
    [Trait("AC", "AC-33")]
    public void Una_obra_con_varios_valores_en_una_faceta_conserva_valores_y_proceso_al_reabrir()
    {
        var alta = new GuardarObra(Base).Ejecutar(new ObraEditada(null, "INV-001", Ejemplo.Albumina, [SoporteA, SoporteB, BrilloA]));

        Assert.True(alta.EsExito);
        var obra = new LeerObra(_constructor.Reabrir()).Ejecutar(alta.Valor);
        Assert.Equal(new { Id = alta.Valor, Identificador = "INV-001", IdProceso = Ejemplo.Albumina },
            new { obra.Id, obra.Identificador, obra.IdProceso });
        Assert.Equal([SoporteA, SoporteB, BrilloA], obra.Valores);
    }

    [Fact]
    public void Los_valores_vuelven_en_el_orden_de_la_ficha_y_sin_repetir()
    {
        var alta = new GuardarObra(Base).Ejecutar(
            new ObraEditada(null, "INV-001", Ejemplo.Albumina, [EstructuraA, BrilloA, SoporteB, SoporteA, BrilloA]));

        Assert.Equal([SoporteA, SoporteB, BrilloA, EstructuraA], new LeerObra(Base).Ejecutar(alta.Valor).Valores);
    }

    [Fact]
    public void El_identificador_se_guarda_tal_como_se_escribio()
    {
        var alta = new GuardarObra(Base).Ejecutar(new ObraEditada(null, " inv 7 ", Ejemplo.Platino, [SoporteA]));

        Assert.Equal(" inv 7 ", new LeerObra(_constructor.Reabrir()).Ejecutar(alta.Valor).Identificador);
    }

    public static TheoryData<string, ObraEditada> Rechazos => new()
    {
        { "sin identificador", new ObraEditada(null, "  ", Ejemplo.Albumina, [3101]) },
        { "identificador de otra obra", new ObraEditada(null, "INV-001", Ejemplo.Albumina, [3101]) },
        { "sin proceso", new ObraEditada(null, "INV-002", null, [3101]) },
        { "sin valores", new ObraEditada(null, "INV-002", Ejemplo.Albumina, []) },
        { "con Unknown", new ObraEditada(null, "INV-002", Ejemplo.Albumina, [3101, Ejemplo.UnknownSoporte]) },
        { "con un valor inexistente", new ObraEditada(null, "INV-002", Ejemplo.Albumina, [999_999]) },
        { "con un proceso inexistente", new ObraEditada(null, "INV-002", 999_999, [3101]) },
    };

    [Theory]
    [Trait("AC", "AC-34")]
    [MemberData(nameof(Rechazos))]
    public void Cada_rechazo_devuelve_Falla_en_espanol_y_deja_la_base_igual(string caso, ObraEditada obra)
    {
        _ = caso;
        Assert.True(new GuardarObra(Base).Ejecutar(new ObraEditada(null, "INV-001", Ejemplo.Platino, [SoporteB])).EsExito);
        var antes = Contenido(Base);

        var resultado = new GuardarObra(Base).Ejecutar(obra);

        Assert.False(resultado.EsExito);
        Assert.False(string.IsNullOrWhiteSpace(resultado.Mensaje));
        Assert.Equal(antes, Contenido(_constructor.Reabrir()));
    }

    [Fact]
    [Trait("AC", "AC-35")]
    public void Editar_proceso_identificador_y_un_valor_se_conserva_al_reabrir()
    {
        var id = new GuardarObra(Base).Ejecutar(new ObraEditada(null, "INV-001", Ejemplo.Albumina, [SoporteA, BrilloA])).Valor;

        var edicion = new GuardarObra(Base).Ejecutar(new ObraEditada(id, "INV-001b", Ejemplo.Platino, [SoporteA, BrilloB]));

        Assert.True(edicion.EsExito);
        Assert.Equal(id, edicion.Valor);
        var obra = new LeerObra(_constructor.Reabrir()).Ejecutar(id);
        Assert.Equal(("INV-001b", Ejemplo.Platino), (obra.Identificador, obra.IdProceso));
        Assert.Equal([SoporteA, BrilloB], obra.Valores);
        Assert.Equal(2L, Escalar(Base, "SELECT COUNT(*) FROM observacion"));
        Assert.Equal(1L, Escalar(Base, "SELECT COUNT(*) FROM obra"));
    }

    [Fact]
    public void Editar_con_el_identificador_de_otra_obra_se_rechaza()
    {
        var guardar = new GuardarObra(Base);
        Assert.True(guardar.Ejecutar(new ObraEditada(null, "INV-001", Ejemplo.Albumina, [SoporteA])).EsExito);
        var segunda = guardar.Ejecutar(new ObraEditada(null, "INV-002", Ejemplo.Albumina, [SoporteA])).Valor;

        var resultado = guardar.Ejecutar(new ObraEditada(segunda, "INV-001", Ejemplo.Albumina, [SoporteA]));

        Assert.False(resultado.EsExito);
        Assert.Contains("«INV-001»", resultado.Mensaje);
        Assert.Equal("INV-002", new LeerObra(Base).Ejecutar(segunda).Identificador);
    }

    [Fact]
    public void Editar_una_obra_que_ya_no_existe_se_rechaza()
    {
        var resultado = new GuardarObra(Base).Ejecutar(new ObraEditada(12345, "INV-009", Ejemplo.Albumina, [SoporteA]));

        Assert.False(resultado.EsExito);
        Assert.False(string.IsNullOrWhiteSpace(resultado.Mensaje));
        Assert.Equal(0L, Escalar(Base, "SELECT COUNT(*) FROM obra"));
    }

    [Fact]
    [Trait("AC", "AC-36")]
    public void Borrar_una_obra_la_quita_de_la_lista_y_de_sus_observaciones()
    {
        var guardar = new GuardarObra(Base);
        var primera = guardar.Ejecutar(new ObraEditada(null, "INV-001", Ejemplo.Albumina, [SoporteA, BrilloA])).Valor;
        var segunda = guardar.Ejecutar(new ObraEditada(null, "INV-002", Ejemplo.Platino, [SoporteB])).Valor;

        Assert.True(new BorrarObra(Base).Ejecutar(primera).EsExito);

        var baseReabierta = _constructor.Reabrir();
        Assert.Equal([segunda], new ListarObras(baseReabierta).Ejecutar().Select(o => o.Id));
        Assert.Equal(0L, Escalar(baseReabierta, $"SELECT COUNT(*) FROM observacion WHERE obra_id = {primera}"));
        Assert.Equal(1L, Escalar(baseReabierta, "SELECT COUNT(*) FROM observacion"));
        Assert.Throws<ArgumentException>(() => new LeerObra(baseReabierta).Ejecutar(primera));
    }

    [Fact]
    public void La_lista_va_por_identificador_con_el_proceso_dictaminado()
    {
        var guardar = new GuardarObra(Base);
        foreach (var (identificador, proceso) in new[] { ("B", Ejemplo.Platino), ("A2", Ejemplo.Albumina), ("A10", Ejemplo.Albumina) })
            Assert.True(guardar.Ejecutar(new ObraEditada(null, identificador, proceso, [SoporteA])).EsExito);

        var lista = new ListarObras(Base).Ejecutar();

        Assert.Equal([("A10", "Albumen"), ("A2", "Albumen"), ("B", "Platinum")], lista.Select(o => (o.Identificador, o.Proceso)));
    }

    [Fact]
    public void Sin_obras_la_lista_esta_vacia()
    {
        Assert.Empty(new ListarObras(Base).Ejecutar());
    }

    [Fact]
    public void Si_el_guardado_falla_al_editar_devuelve_Falla_y_la_obra_queda_igual()
    {
        var id = new GuardarObra(Base).Ejecutar(new ObraEditada(null, "INV-001", Ejemplo.Albumina, [SoporteA, BrilloA])).Valor;
        _constructor.FallarGuardadosEn("observacion");

        var resultado = new GuardarObra(Base).Ejecutar(new ObraEditada(id, "INV-001b", Ejemplo.Platino, [SoporteB]));

        Assert.False(resultado.EsExito);
        Assert.Contains("No se pudo guardar", resultado.Mensaje);
        var obra = new LeerObra(_constructor.Reabrir()).Ejecutar(id);
        Assert.Equal(("INV-001", Ejemplo.Albumina), (obra.Identificador, obra.IdProceso));
        Assert.Equal([SoporteA, BrilloA], obra.Valores);
    }

    [Fact]
    public void Leer_una_obra_inexistente_es_un_error_de_uso()
    {
        Assert.Throws<ArgumentException>(() => new LeerObra(Base).Ejecutar(12345));
    }

    [Fact]
    public void El_formulario_ofrece_los_procesos_del_catalogo_con_su_seccion()
    {
        var opciones = new LeerFormularioDeObra(Base).Ejecutar();

        Assert.Equal(
        [
            new ProcesoDeObra(Ejemplo.Albumina, "Albumen", "Photographic"),
            new ProcesoDeObra(Ejemplo.Platino, "Platinum", "Photographic"),
            new ProcesoDeObra(Ejemplo.ProcesoSinEspecimenes, "Collotype", "Photomechanical"),
        ], opciones.Procesos);
    }

    [Fact]
    [Trait("AC", "AC-51")]
    public void El_formulario_ofrece_por_vista_y_faceta_el_vocabulario_sin_Unknown_con_su_termino()
    {
        Assert.True(Base.Guardar((c, t) =>
        {
            using var comando = c.CreateCommand();
            comando.Transaction = t;
            comando.CommandText = $"INSERT INTO termino_espanol (valor_id, termino) VALUES ({SoporteA}, 'Papel')";
            comando.ExecuteNonQuery();
        }).EsExito);

        var opciones = new LeerFormularioDeObra(Base).Ejecutar();

        Assert.Equal([Vista.Objeto, Vista.Superficie, Vista.Magnificacion], opciones.Vistas.Select(v => v.Vista));
        Assert.Equal(TablaDeFacetas.Facetas.Select(f => (f.IdFaceta, f.NombreEspanol, f.NombreAtlasEsperado)),
            opciones.Vistas.SelectMany(v => v.Facetas).Select(f => (f.IdFaceta, f.NombreEspanol, f.NombreAtlas)));
        var soporte = opciones.Vistas.SelectMany(v => v.Facetas).Single(f => f.IdFaceta == 31);
        Assert.Equal(
            [new ValorDeObra(SoporteA, "Primary Support A", "Papel"), new ValorDeObra(SoporteB, "Primary Support B", null)],
            soporte.Valores);
        Assert.DoesNotContain(opciones.Vistas.SelectMany(v => v.Facetas).SelectMany(f => f.Valores),
            v => v.Id == Ejemplo.UnknownSoporte);
    }

    private static object? Escalar(BaseDeDatos baseDeDatos, string sql) => baseDeDatos.Leer(c =>
    {
        using var comando = c.CreateCommand();
        comando.CommandText = sql;
        return comando.ExecuteScalar();
    });

    /// <summary>Filas de obra y observacion, para comparar antes y después.</summary>
    private static string Contenido(BaseDeDatos baseDeDatos) => baseDeDatos.Leer(c =>
    {
        using var comando = c.CreateCommand();
        comando.CommandText = """
            SELECT 'obra', id, identificador, proceso_id FROM obra
            UNION ALL SELECT 'observacion', obra_id, valor_id, NULL FROM observacion
            ORDER BY 1, 2, 3
            """;
        using var lector = comando.ExecuteReader();
        var filas = new List<string>();
        while (lector.Read())
            filas.Add(string.Join("|", Enumerable.Range(0, lector.FieldCount).Select(i => lector.GetValue(i))));
        return string.Join("\n", filas);
    });
}

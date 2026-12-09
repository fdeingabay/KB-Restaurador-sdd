using KbRestaurador.Features.Curaduria;
using KbRestaurador.Features.Vocabulario;
using KbRestaurador.Infrastructure;
using KbRestaurador.Tests.Soporte;
using Ejemplo = KbRestaurador.Tests.Soporte.ConstructorDeBase.Ejemplo;

namespace KbRestaurador.Tests.Features.Vocabulario;

/// <summary>Término en español de un valor del vocabulario (FR-012, FR-013, FR-037, FR-038).</summary>
public sealed class GuardarTerminoTests : IDisposable
{
    private static readonly int Papel = Ejemplo.Valor(31, 1);
    private static readonly int Vidrio = Ejemplo.Valor(31, 2);

    private readonly ConstructorDeBase _constructor = new();

    public GuardarTerminoTests()
    {
        _constructor.ConEjemplo(conUnknown: true).Construir();
    }

    public void Dispose() => _constructor.Dispose();

    [Fact]
    [Trait("AC", "AC-16")]
    public void Guardar_y_modificar_un_termino_se_conserva_al_reabrir()
    {
        Assert.True(new GuardarTermino(_constructor.Base).Ejecutar(Papel, "Papel").EsExito);
        Assert.Equal("Papel", Termino(_constructor.Reabrir(), Papel));

        Assert.True(new GuardarTermino(_constructor.Base).Ejecutar(Papel, "Papel fotográfico").EsExito);
        Assert.Equal("Papel fotográfico", Termino(_constructor.Reabrir(), Papel));
        Assert.Equal(1, Contar(_constructor.Base));
    }

    [Fact]
    public void Se_guarda_tal_como_se_escribio()
    {
        Assert.True(new GuardarTermino(_constructor.Base).Ejecutar(Papel, "  papel  SATINADO ").EsExito);

        Assert.Equal("  papel  SATINADO ", Termino(_constructor.Reabrir(), Papel));
    }

    [Theory]
    [Trait("AC", "AC-16")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Dejarlo_vacio_lo_quita_y_el_valor_se_muestra_solo_con_su_termino_del_Atlas(string? vacio)
    {
        Assert.True(new GuardarTermino(_constructor.Base).Ejecutar(Papel, "Papel").EsExito);

        Assert.True(new GuardarTermino(_constructor.Reabrir()).Ejecutar(Papel, vacio).EsExito);

        var baseReabierta = _constructor.Reabrir();
        Assert.Equal(0, Contar(baseReabierta));
        var fila = Fila(new AbrirFicha(baseReabierta).Ejecutar(Ejemplo.Albumina), Papel);
        Assert.Null(fila.TerminoEspanol);
        Assert.Equal("Primary Support A", fila.NombreAtlas);
    }

    [Fact]
    public void Quitar_un_termino_que_no_estaba_no_falla()
    {
        Assert.True(new GuardarTermino(_constructor.Base).Ejecutar(Vidrio, "").EsExito);

        Assert.Equal(0, Contar(_constructor.Base));
    }

    [Fact]
    public void Un_valor_Unknown_no_recibe_termino()
    {
        var resultado = new GuardarTermino(_constructor.Base).Ejecutar(Ejemplo.UnknownSoporte, "Desconocido");

        Assert.False(resultado.EsExito);
        Assert.False(string.IsNullOrWhiteSpace(resultado.Mensaje));
        Assert.Equal(0, Contar(_constructor.Reabrir()));
    }

    [Fact]
    public void Un_valor_inexistente_no_recibe_termino()
    {
        var resultado = new GuardarTermino(_constructor.Base).Ejecutar(999_999, "Fantasma");

        Assert.False(resultado.EsExito);
        Assert.False(string.IsNullOrWhiteSpace(resultado.Mensaje));
        Assert.Equal(0, Contar(_constructor.Reabrir()));
    }

    [Fact]
    public void Si_el_guardado_falla_devuelve_Falla_en_espanol_y_queda_el_termino_anterior()
    {
        Assert.True(new GuardarTermino(_constructor.Base).Ejecutar(Papel, "Papel").EsExito);
        _constructor.FallarGuardadosEn("termino_espanol");

        var cambiar = new GuardarTermino(_constructor.Base).Ejecutar(Papel, "Otro");
        var quitar = new GuardarTermino(_constructor.Base).Ejecutar(Papel, "");

        Assert.False(cambiar.EsExito);
        Assert.False(quitar.EsExito);
        Assert.Contains("No se pudo guardar", cambiar.Mensaje);
        Assert.Contains("No se pudo guardar", quitar.Mensaje);
        Assert.Equal("Papel", Termino(_constructor.Reabrir(), Papel));
    }

    private static string? Termino(BaseDeDatos baseDeDatos, int idValor) => baseDeDatos.Leer(c =>
    {
        using var comando = c.CreateCommand();
        comando.CommandText = "SELECT termino FROM termino_espanol WHERE valor_id = $valor";
        comando.Parameters.AddWithValue("$valor", idValor);
        return comando.ExecuteScalar() as string;
    });

    private static long Contar(BaseDeDatos baseDeDatos) => baseDeDatos.Leer(c =>
    {
        using var comando = c.CreateCommand();
        comando.CommandText = "SELECT COUNT(*) FROM termino_espanol";
        return (long)comando.ExecuteScalar()!;
    });

    private static FilaDeFicha Fila(FichaDeProceso ficha, int idValor) =>
        ficha.Vistas.SelectMany(v => v.Facetas).SelectMany(f => f.Filas).Single(f => f.IdValor == idValor);
}

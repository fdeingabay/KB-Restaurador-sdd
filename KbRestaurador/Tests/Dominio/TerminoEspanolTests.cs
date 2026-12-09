using KbRestaurador.Dominio;

namespace KbRestaurador.Tests.Dominio;

/// <summary>Normalización del término en español (FR-012, research R-13).</summary>
public class TerminoEspanolTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    [InlineData("\t\n ")]
    public void Vacio_o_solo_espacios_es_quitar(string? termino)
    {
        Assert.Null(TerminoEspanol.Normalizar(termino));
    }

    [Theory]
    [InlineData("Papel")]
    [InlineData(" Papel ")]
    [InlineData("papel  satinado")]
    [InlineData("PAPEL")]
    [InlineData("Papél")]
    public void Cualquier_otro_se_conserva_tal_como_se_escribio(string termino)
    {
        Assert.Equal(termino, TerminoEspanol.Normalizar(termino));
    }
}

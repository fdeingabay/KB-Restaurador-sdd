namespace KbRestaurador.Dominio;

/// <summary>Vistas de presentación de las facetas, en orden (FR-014).</summary>
public enum Vista
{
    Objeto,
    Superficie,
    Magnificacion,
}

/// <summary>Fila de la tabla de FR-014. <see cref="NombreAtlasEsperado"/> es solo documental.</summary>
public sealed record FacetaDeTabla(Vista Vista, int IdFaceta, string NombreAtlasEsperado, string NombreEspanol);

/// <summary>Las 9 facetas de FR-014, en orden de presentación.</summary>
public static class TablaDeFacetas
{
    public static IReadOnlyList<FacetaDeTabla> Facetas => throw new NotImplementedException();
}

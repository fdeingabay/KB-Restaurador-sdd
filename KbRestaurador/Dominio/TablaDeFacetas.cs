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
    public static IReadOnlyList<FacetaDeTabla> Facetas { get; } =
    [
        new(Vista.Objeto, 31, "Primary Support", "Soporte"),
        new(Vista.Objeto, 35, "Image Color/Tone", "Color/tono de la imagen"),
        new(Vista.Objeto, 39, "Image Deterioration", "Deterioro de la imagen"),
        new(Vista.Superficie, 7, "Surface Sheen", "Brillo de superficie"),
        new(Vista.Superficie, 11, "Surface Defects", "Defectos de superficie"),
        new(Vista.Magnificacion, 15, "Image Structure", "Estructura de la imagen"),
        new(Vista.Magnificacion, 19, "Magnification Indicators", "Indicadores bajo magnificación"),
        new(Vista.Magnificacion, 23, "Layer Structure", "Estructura de capas"),
        new(Vista.Magnificacion, 27, "Layer Structure \u2013 Textured", "Estructura de capas \u2013 texturada"),
    ];
}

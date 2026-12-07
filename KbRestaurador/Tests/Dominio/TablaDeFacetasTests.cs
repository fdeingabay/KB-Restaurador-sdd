using KbRestaurador.Dominio;

namespace KbRestaurador.Tests.Dominio;

/// <summary>Tabla de facetas de FR-014: vistas, ids, nombres del Atlas y en español.</summary>
public class TablaDeFacetasTests
{
    [Fact]
    public void Tiene_exactamente_las_9_filas_de_FR_014_en_orden()
    {
        FacetaDeTabla[] esperadas =
        [
            new(Vista.Objeto, 31, "Primary Support", "Soporte"),
            new(Vista.Objeto, 35, "Image Color/Tone", "Color/tono de la imagen"),
            new(Vista.Objeto, 39, "Image Deterioration", "Deterioro de la imagen"),
            new(Vista.Superficie, 7, "Surface Sheen", "Brillo de superficie"),
            new(Vista.Superficie, 11, "Surface Defects", "Defectos de superficie"),
            new(Vista.Magnificacion, 15, "Image Structure", "Estructura de la imagen"),
            new(Vista.Magnificacion, 19, "Magnification Indicators", "Indicadores bajo magnificación"),
            new(Vista.Magnificacion, 23, "Layer Structure", "Estructura de capas"),
            new(Vista.Magnificacion, 27, "Layer Structure – Textured", "Estructura de capas – texturada"),
        ];

        Assert.Equal(esperadas, TablaDeFacetas.Facetas);
    }

    [Fact]
    public void Las_vistas_van_en_el_orden_Objeto_Superficie_Magnificacion()
    {
        Assert.Equal([Vista.Objeto, Vista.Superficie, Vista.Magnificacion], Enum.GetValues<Vista>());
    }

    [Fact]
    public void Las_facetas_de_cada_vista_van_juntas_en_el_orden_de_las_vistas()
    {
        var vistas = TablaDeFacetas.Facetas.Select(f => f.Vista).ToArray();

        Assert.Equal(vistas.Order(), vistas);
    }
}

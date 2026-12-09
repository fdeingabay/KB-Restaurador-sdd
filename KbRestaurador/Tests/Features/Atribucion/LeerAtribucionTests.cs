using KbRestaurador.Features.Atribucion;

namespace KbRestaurador.Tests.Features.Atribucion;

/// <summary>Atribución del Atlas (FR-034).</summary>
public class LeerAtribucionTests
{
    [Fact]
    [Trait("AC", "AC-40")]
    public void Devuelve_la_fuente_el_aviso_y_la_direccion_exactos()
    {
        var atribucion = new LeerAtribucion().Ejecutar();

        Assert.Equal("Graphics Atlas — Image Permanence Institute (IPI)", atribucion.Fuente);
        Assert.Equal("Copyright © Rochester Institute of Technology. All Rights Reserved.", atribucion.Aviso);
        Assert.Equal("https://www.rit.edu/ipi/graphicsatlas/", atribucion.Direccion);
    }
}

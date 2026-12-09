namespace KbRestaurador.Features.Atribucion;

/// <summary>Atribución del Atlas (FR-034).</summary>
public sealed record Atribucion(string Fuente, string Aviso, string Direccion);

/// <summary>Devuelve la atribución del Atlas, siempre visible en la pantalla principal (FR-034, AC-40).</summary>
public sealed class LeerAtribucion
{
    public const string Fuente = "Graphics Atlas — Image Permanence Institute (IPI)";
    public const string Aviso = "Copyright © Rochester Institute of Technology. All Rights Reserved.";
    public const string Direccion = "https://www.rit.edu/ipi/graphicsatlas/";

    public Atribucion Ejecutar() => new(Fuente, Aviso, Direccion);
}

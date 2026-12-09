namespace KbRestaurador.Features.Atribucion;

/// <summary>Atribución del Atlas (FR-034).</summary>
public sealed record Atribucion(string Fuente, string Aviso, string Direccion);

/// <summary>Devuelve la atribución del Atlas, siempre visible en la pantalla principal (FR-034, AC-40).</summary>
public sealed class LeerAtribucion
{
    public Atribucion Ejecutar() => throw new NotImplementedException();
}

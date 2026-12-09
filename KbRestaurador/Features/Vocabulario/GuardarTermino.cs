using KbRestaurador.Dominio;
using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Vocabulario;

/// <summary>Carga, cambia o quita el término en español de un valor del vocabulario (FR-012).</summary>
public sealed class GuardarTermino
{
    private readonly BaseDeDatos _base;

    public GuardarTermino(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    /// <summary>Vacío o solo espacios quita el término.</summary>
    public Resultado Ejecutar(int idValor, string? termino) => throw new NotImplementedException();
}

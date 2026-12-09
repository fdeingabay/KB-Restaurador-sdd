using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Curaduria;

/// <summary>Arma la ficha de un proceso y guarda que fue la última abierta (FR-025, FR-038).</summary>
public sealed class AbrirFicha
{
    private readonly BaseDeDatos _base;

    public AbrirFicha(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    /// <exception cref="ArgumentException">El proceso no está en la instantánea.</exception>
    public FichaDeProceso Ejecutar(int idProceso) => throw new NotImplementedException();
}

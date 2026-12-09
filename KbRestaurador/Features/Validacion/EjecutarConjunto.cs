using KbRestaurador.Dominio;
using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Validacion;

/// <summary>Ejecuta el conjunto con solo lecturas (FR-030 a FR-033); sin obras, Falla.</summary>
public sealed class EjecutarConjunto
{
    private readonly BaseDeDatos _base;

    public EjecutarConjunto(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    public Resultado<Ejecucion> Ejecutar() => throw new NotImplementedException();
}

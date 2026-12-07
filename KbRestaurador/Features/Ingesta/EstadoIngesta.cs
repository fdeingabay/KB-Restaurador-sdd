using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Ingesta;

/// <summary>Lee en qué estado está la instantánea.</summary>
public sealed class EstadoIngesta
{
    public EstadoIngesta(BaseDeDatos baseDeDatos)
    {
        _ = baseDeDatos;
    }

    public EstadoDeIngesta Leer() => throw new NotImplementedException();
}

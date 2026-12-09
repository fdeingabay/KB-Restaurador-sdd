namespace KbRestaurador.Dominio;

/// <summary>
/// Fuente obligatoria de una afirmación (FR-020): <see cref="Atlas"/> o <see cref="Criterio"/> del
/// restaurador, con justificación opcional. No hay otras: el constructor es privado.
/// </summary>
public abstract record Fuente
{
    private Fuente()
    {
    }

    /// <summary>Remite a la instantánea y al recurso de búsqueda del valor; sin justificación.</summary>
    public sealed record Atlas : Fuente;

    /// <summary>Criterio del restaurador, con justificación opcional.</summary>
    public sealed record Criterio(string? Justificacion) : Fuente;
}

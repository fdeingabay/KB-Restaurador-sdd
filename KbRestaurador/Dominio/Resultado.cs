namespace KbRestaurador.Dominio;

/// <summary>Resultado de una operación: éxito, o falla con un mensaje en español para el restaurador.</summary>
public sealed class Resultado
{
    private static readonly Resultado ExitoUnico = new(null);

    private Resultado(string? mensaje) => Mensaje = mensaje;

    public bool EsExito => Mensaje is null;

    /// <summary>Mensaje para el restaurador; nulo si la operación tuvo éxito.</summary>
    public string? Mensaje { get; }

    public static Resultado Exito() => ExitoUnico;

    public static Resultado Falla(string mensaje)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mensaje);
        return new Resultado(mensaje);
    }
}

/// <summary>Resultado con un valor en caso de éxito.</summary>
public sealed class Resultado<T>
{
    private Resultado(T? valor, string? mensaje)
    {
        Valor = valor;
        Mensaje = mensaje;
    }

    public bool EsExito => Mensaje is null;

    /// <summary>Mensaje para el restaurador; nulo si la operación tuvo éxito.</summary>
    public string? Mensaje { get; }

    /// <summary>Valor producido; solo tiene sentido si la operación tuvo éxito.</summary>
    public T? Valor { get; }

    public static Resultado<T> Exito(T valor) => new(valor, null);

    public static Resultado<T> Falla(string mensaje)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mensaje);
        return new Resultado<T>(default, mensaje);
    }
}

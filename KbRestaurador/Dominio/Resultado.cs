namespace KbRestaurador.Dominio;

/// <summary>Resultado de una operación: éxito, o falla con un mensaje en español para el restaurador.</summary>
public sealed class Resultado
{
    public bool EsExito => throw new NotImplementedException();

    public string? Mensaje => throw new NotImplementedException();

    public static Resultado Exito() => throw new NotImplementedException();

    public static Resultado Falla(string mensaje) => throw new NotImplementedException();
}

/// <summary>Resultado con un valor en caso de éxito.</summary>
public sealed class Resultado<T>
{
    public bool EsExito => throw new NotImplementedException();

    public string? Mensaje => throw new NotImplementedException();

    public T? Valor => throw new NotImplementedException();

    public static Resultado<T> Exito(T valor) => throw new NotImplementedException();

    public static Resultado<T> Falla(string mensaje) => throw new NotImplementedException();
}

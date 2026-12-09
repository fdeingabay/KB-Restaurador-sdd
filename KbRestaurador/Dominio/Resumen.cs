namespace KbRestaurador.Dominio;

/// <summary>Cantidad y porcentaje de obras con un resultado.</summary>
public sealed record CifraDeResultado(TipoDeResultado Resultado, int Cantidad, decimal Porcentaje);

/// <summary>Resumen de una ejecución (FR-032): una cifra por resultado, en el orden de <see cref="TipoDeResultado"/>.</summary>
public sealed record Resumen(IReadOnlyList<CifraDeResultado> Cifras)
{
    public CifraDeResultado CifraDe(TipoDeResultado resultado) => throw new NotImplementedException();

    /// <summary>Porcentaje con un decimal y las mitades hacia arriba, sobre el total de obras.</summary>
    public static Resumen Calcular(IReadOnlyCollection<TipoDeResultado> resultados) => throw new NotImplementedException();
}

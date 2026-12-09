namespace KbRestaurador.Dominio;

/// <summary>Cantidad y porcentaje de obras con un resultado.</summary>
public sealed record CifraDeResultado(TipoDeResultado Resultado, int Cantidad, decimal Porcentaje);

/// <summary>Resumen de una ejecución (FR-032): una cifra por resultado, en el orden de <see cref="TipoDeResultado"/>.</summary>
public sealed record Resumen(IReadOnlyList<CifraDeResultado> Cifras)
{
    public CifraDeResultado CifraDe(TipoDeResultado resultado) => Cifras.Single(c => c.Resultado == resultado);

    /// <summary>
    /// Porcentaje con un decimal y las mitades hacia arriba, sobre el total de obras (research R-13);
    /// no se ajusta para que la suma dé 100.
    /// </summary>
    public static Resumen Calcular(IReadOnlyCollection<TipoDeResultado> resultados)
    {
        ArgumentNullException.ThrowIfNull(resultados);
        var total = resultados.Count;
        return new Resumen(Enum.GetValues<TipoDeResultado>()
            .Select(tipo =>
            {
                var cantidad = resultados.Count(r => r == tipo);
                var porcentaje = total == 0
                    ? 0m
                    : Math.Round(100m * cantidad / total, 1, MidpointRounding.AwayFromZero);
                return new CifraDeResultado(tipo, cantidad, porcentaje);
            })
            .ToList());
    }
}

namespace KbRestaurador.Dominio;

/// <summary>Un valor importado de una faceta, con el nombre tal como llegó.</summary>
public sealed record ValorImportado(int Id, int IdFaceta, string Nombre);

/// <summary>Una entrada de la matriz: el espécimen tiene el valor.</summary>
public readonly record struct EntradaMatriz(int IdValor, int IdEspecimen);

/// <summary>Borrador del rango de un proceso: "N de M" por valor del vocabulario (FR-015, FR-016).</summary>
public sealed class Borrador
{
    private readonly Dictionary<int, int> _nPorValor;

    private Borrador(int m, Dictionary<int, int> nPorValor)
    {
        M = m;
        _nPorValor = nPorValor;
        ValoresConDatos = nPorValor.Where(par => par.Value > 0).Select(par => par.Key).ToHashSet();
    }

    /// <summary>Especímenes del proceso.</summary>
    public int M { get; }

    /// <summary>N de cada valor del vocabulario (sin <c>Unknown</c>), incluidos los que tienen N = 0.</summary>
    public IReadOnlyDictionary<int, int> NPorValor => _nPorValor;

    /// <summary>Valores con N &gt; 0.</summary>
    public IReadOnlySet<int> ValoresConDatos { get; }

    /// <summary>"N de M" de un valor del vocabulario.</summary>
    public string NDeM(int idValor) => $"{_nPorValor[idValor]} de {M}";

    /// <param name="especimenesDelProceso">Ids de los especímenes del proceso (M).</param>
    /// <param name="valores">Valores importados; <c>Unknown</c> queda fuera (FR-011).</param>
    /// <param name="matriz">Entradas de la matriz; las de otros procesos se ignoran.</param>
    public static Borrador Calcular(
        IReadOnlyCollection<int> especimenesDelProceso, IEnumerable<ValorImportado> valores, IEnumerable<EntradaMatriz> matriz)
    {
        var especimenes = especimenesDelProceso.ToHashSet();
        var nPorValor = valores
            .Where(v => ValidacionAfirmacion.EsVocabulario(v.Nombre))
            .ToDictionary(v => v.Id, _ => 0);

        foreach (var entrada in matriz.Distinct())
            if (especimenes.Contains(entrada.IdEspecimen) && nPorValor.TryGetValue(entrada.IdValor, out var n))
                nPorValor[entrada.IdValor] = n + 1;

        return new Borrador(especimenes.Count, nPorValor);
    }
}

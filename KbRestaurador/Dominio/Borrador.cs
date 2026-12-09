namespace KbRestaurador.Dominio;

/// <summary>Un valor importado de una faceta, con el nombre tal como llegó.</summary>
public sealed record ValorImportado(int Id, int IdFaceta, string Nombre);

/// <summary>Una entrada de la matriz: el espécimen tiene el valor.</summary>
public readonly record struct EntradaMatriz(int IdValor, int IdEspecimen);

/// <summary>Borrador del rango de un proceso: "N de M" por valor del vocabulario (FR-015, FR-016).</summary>
public sealed class Borrador
{
    private Borrador()
    {
        throw new NotImplementedException();
    }

    /// <summary>Especímenes del proceso.</summary>
    public int M => throw new NotImplementedException();

    /// <summary>N de cada valor del vocabulario (sin <c>Unknown</c>), incluidos los que tienen N = 0.</summary>
    public IReadOnlyDictionary<int, int> NPorValor => throw new NotImplementedException();

    /// <summary>Valores con N &gt; 0.</summary>
    public IReadOnlySet<int> ValoresConDatos => throw new NotImplementedException();

    /// <summary>"N de M" de un valor del vocabulario.</summary>
    public string NDeM(int idValor) => throw new NotImplementedException();

    public static Borrador Calcular(
        IReadOnlyCollection<int> especimenesDelProceso, IEnumerable<ValorImportado> valores, IEnumerable<EntradaMatriz> matriz) =>
        throw new NotImplementedException();
}

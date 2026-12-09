namespace KbRestaurador.Dominio;

/// <summary>
/// Cobertura de un proceso (FR-021, AC-27): especímenes (E = M), afirmaciones (pares típico, posible
/// o excluyente) y facetas sin datos (de las 9, las que no tienen ninguna afirmación).
/// </summary>
public sealed record Cobertura(int Especimenes, int Afirmaciones, int FacetasSinDatos)
{
    /// <param name="m">Especímenes del proceso.</param>
    /// <param name="facetaDeCadaAfirmacion">El id de faceta de cada afirmación del proceso, una entrada por afirmación.</param>
    public static Cobertura Calcular(int m, IReadOnlyCollection<int> facetaDeCadaAfirmacion)
    {
        ArgumentNullException.ThrowIfNull(facetaDeCadaAfirmacion);
        var conDatos = TablaDeFacetas.Facetas.Count(f => facetaDeCadaAfirmacion.Contains(f.IdFaceta));
        return new Cobertura(m, facetaDeCadaAfirmacion.Count, TablaDeFacetas.Facetas.Count - conDatos);
    }
}

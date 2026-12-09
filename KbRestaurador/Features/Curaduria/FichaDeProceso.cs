using KbRestaurador.Dominio;

namespace KbRestaurador.Features.Curaduria;

/// <summary>
/// Ficha de un proceso (FR-014 a FR-022): encabezado con cobertura y marca de acervo y, por vista,
/// sus facetas.
/// </summary>
public sealed record FichaDeProceso(
    int IdProceso,
    string Nombre,
    string Seccion,
    string Tipo,
    int M,
    IReadOnlyList<VistaDeFicha> Vistas,
    Cobertura Cobertura,
    bool EnAcervo);

/// <summary>Una vista con sus facetas, en el orden de FR-014.</summary>
public sealed record VistaDeFicha(Vista Vista, IReadOnlyList<FacetaDeFicha> Facetas);

/// <summary>Una faceta: su nombre en español, el del Atlas tal como llegó y sus valores en el orden de <c>filters</c>.</summary>
public sealed record FacetaDeFicha(int IdFaceta, string NombreEspanol, string NombreAtlas, IReadOnlyList<FilaDeFicha> Filas);

/// <summary>
/// Un valor del vocabulario: término del Atlas, término en español (nulo si no se cargó), N,
/// "N de M" y la afirmación vigente (nula = sin datos).
/// </summary>
public sealed record FilaDeFicha(
    int IdValor, string NombreAtlas, string? TerminoEspanol, int N, string Especimenes, AfirmacionVigente? Afirmacion);

/// <summary>Clasificación y fuente guardadas de un par (FR-018).</summary>
public sealed record AfirmacionVigente(Clasificacion Clasificacion, Fuente Fuente);

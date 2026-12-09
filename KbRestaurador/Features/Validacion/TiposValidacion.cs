using KbRestaurador.Dominio;

namespace KbRestaurador.Features.Validacion;

/// <summary>Una obra en la lista del conjunto.</summary>
public sealed record ObraResumida(int Id, string Identificador, string Proceso);

/// <summary>Una obra guardada, para editarla; valores en el orden de la ficha.</summary>
public sealed record ObraDeControl(int Id, string Identificador, int IdProceso, IReadOnlyList<int> Valores);

/// <summary>Lo que ofrece el formulario de obra: procesos del catálogo y vocabulario por vista y faceta.</summary>
public sealed record OpcionesDeObra(IReadOnlyList<ProcesoDeObra> Procesos, IReadOnlyList<VistaDeObra> Vistas);

/// <summary>Un proceso elegible como dictaminado, con su sección.</summary>
public sealed record ProcesoDeObra(int Id, string Nombre, string Seccion);

/// <summary>Una vista del formulario con sus facetas.</summary>
public sealed record VistaDeObra(Vista Vista, IReadOnlyList<FacetaDeObra> Facetas);

/// <summary>Una faceta con los valores del vocabulario en el orden de <c>filters</c>.</summary>
public sealed record FacetaDeObra(int IdFaceta, string NombreEspanol, string NombreAtlas, IReadOnlyList<ValorDeObra> Valores);

/// <summary>Un valor del vocabulario, con su término en español si se cargó.</summary>
public sealed record ValorDeObra(int Id, string NombreAtlas, string? TerminoEspanol);

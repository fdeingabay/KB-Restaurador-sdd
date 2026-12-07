namespace KbRestaurador.Externos.Atlas;

// Modelo crudo de los recursos del Atlas (contracts/atlas.md): solo lo que se importa, con los
// nombres tal como llegaron y en el orden del arreglo.

/// <summary>Faceta de <c>filters</c> (<c>types[*]</c>) con sus valores en orden.</summary>
public sealed record FacetaAtlas(int Id, string Nombre, IReadOnlyList<ValorAtlas> Valores);

/// <summary>Valor de una faceta (<c>items[*]</c>).</summary>
public sealed record ValorAtlas(int Id, string Nombre);

/// <summary>Sección del catálogo o de una búsqueda.</summary>
public sealed record SeccionAtlas(int Id, string Nombre, IReadOnlyList<TipoAtlas> Tipos);

/// <summary>Tipo (<c>image_types[*]</c>).</summary>
public sealed record TipoAtlas(int Id, string Nombre, IReadOnlyList<ProcesoAtlas> Procesos);

/// <summary>Proceso (<c>images[*]</c>).</summary>
public sealed record ProcesoAtlas(int Id, string Nombre, IReadOnlyList<EspecimenAtlas> Especimenes);

/// <summary>Espécimen (<c>subtypes[*]</c>).</summary>
public sealed record EspecimenAtlas(int Id, string Nombre);

using KbRestaurador.Dominio;

namespace KbRestaurador.Features.Curaduria;

/// <summary>Cómo se guardan la clasificación y la fuente en la tabla <c>afirmacion</c>.</summary>
internal static class CodigosAfirmacion
{
    public const string FuenteAtlas = "atlas";
    public const string FuenteCriterio = "criterio";

    public static string Codigo(Clasificacion clasificacion) => clasificacion switch
    {
        Clasificacion.Tipico => "tipico",
        Clasificacion.Posible => "posible",
        Clasificacion.Excluyente => "excluyente",
        _ => throw new ArgumentOutOfRangeException(nameof(clasificacion), clasificacion, null),
    };

    public static Clasificacion LeerClasificacion(string codigo) => codigo switch
    {
        "tipico" => Clasificacion.Tipico,
        "posible" => Clasificacion.Posible,
        "excluyente" => Clasificacion.Excluyente,
        _ => throw new InvalidOperationException($"Clasificación desconocida en la base: {codigo}"),
    };

    public static Fuente LeerFuente(string codigo, string? justificacion) => codigo switch
    {
        FuenteAtlas => new Fuente.Atlas(),
        FuenteCriterio => new Fuente.Criterio(justificacion),
        _ => throw new InvalidOperationException($"Fuente desconocida en la base: {codigo}"),
    };
}

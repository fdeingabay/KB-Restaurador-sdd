namespace KbRestaurador.Dominio;

/// <summary>Una obra tal como la dejó el formulario: alta si <see cref="Id"/> es nulo, edición si no.</summary>
public sealed record ObraEditada(int? Id, string? Identificador, int? IdProceso, IReadOnlyCollection<int> Valores);

/// <summary>Reglas de una obra del conjunto de control (FR-027, FR-028).</summary>
public static class ValidacionObra
{
    /// <param name="obrasPorIdentificador">Identificador → id de cada obra guardada (comparación exacta).</param>
    /// <param name="procesos">Ids de los procesos de la instantánea.</param>
    /// <param name="valores">Id → nombre de cada valor importado (con <c>Unknown</c>).</param>
    /// <returns>Éxito, o Falla con todos los errores, uno por línea.</returns>
    public static Resultado Validar(
        ObraEditada obra,
        IReadOnlyDictionary<string, int> obrasPorIdentificador,
        IReadOnlySet<int> procesos,
        IReadOnlyDictionary<int, string> valores) => throw new NotImplementedException();
}

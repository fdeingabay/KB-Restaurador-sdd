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
        IReadOnlyDictionary<int, string> valores)
    {
        ArgumentNullException.ThrowIfNull(obra);
        var errores = new List<string>();

        if (string.IsNullOrWhiteSpace(obra.Identificador))
            errores.Add("Falta el identificador de la obra.");
        else if (obrasPorIdentificador.TryGetValue(obra.Identificador, out var otra) && otra != obra.Id)
            errores.Add($"Ya hay otra obra con el identificador «{obra.Identificador}».");

        if (obra.IdProceso is null)
            errores.Add("Falta el proceso dictaminado.");
        else if (!procesos.Contains(obra.IdProceso.Value))
            errores.Add("El proceso dictaminado no está en los datos del Atlas.");

        if (obra.Valores is null || obra.Valores.Count == 0)
        {
            errores.Add("Hace falta marcar al menos un valor observado.");
        }
        else
        {
            foreach (var id in obra.Valores.Distinct())
            {
                if (!valores.TryGetValue(id, out var nombre))
                    errores.Add($"Un valor observado no está en los datos del Atlas (id {id}).");
                else if (!ValidacionAfirmacion.EsVocabulario(nombre))
                    errores.Add("«Unknown» no se puede elegir como observación: no es parte del vocabulario.");
            }
        }

        return errores.Count == 0 ? Resultado.Exito() : Resultado.Falla(string.Join("\n", errores));
    }
}

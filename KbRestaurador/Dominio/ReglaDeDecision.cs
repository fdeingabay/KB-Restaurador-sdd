using System.Globalization;

namespace KbRestaurador.Dominio;

/// <summary>Regla de decisión (FR-030) con su explicación (FR-031), pura (research R-13).</summary>
public static class ReglaDeDecision
{
    /// <summary>
    /// De la A a la Z: <see cref="CultureInfo.InvariantCulture"/> sin distinguir mayúsculas y, a
    /// igualdad, ordinal, para que el orden sea total y no dependa de la máquina.
    /// </summary>
    public static readonly IComparer<string> PorNombre = Comparer<string>.Create((a, b) =>
    {
        var cultural = string.Compare(a, b, CultureInfo.InvariantCulture, CompareOptions.IgnoreCase);
        return cultural != 0 ? cultural : string.CompareOrdinal(a, b);
    });

    /// <remarks>
    /// Descarta un proceso si algún valor observado es excluyente para él; ordena los demás por
    /// típicos y después posibles (cada valor suma por separado, sin pesos); los empates comparten
    /// puesto (ranking de competencia, "1, 1, 3") y van por nombre. Los descartados van por nombre y
    /// citan cada observación excluyente en el orden de la obra.
    /// </remarks>
    /// <exception cref="ArgumentException">El proceso dictaminado no está entre los procesos.</exception>
    public static ResultadoObra Evaluar(
        IReadOnlyCollection<ProcesoDeRegla> procesos, IReadOnlyCollection<AfirmacionDeRegla> afirmaciones, ObraAEvaluar obra)
    {
        ArgumentNullException.ThrowIfNull(procesos);
        ArgumentNullException.ThrowIfNull(afirmaciones);
        ArgumentNullException.ThrowIfNull(obra);

        var dictaminado = procesos.FirstOrDefault(p => p.Id == obra.IdProcesoDictaminado)
            ?? throw new ArgumentException(
                $"El proceso dictaminado {obra.IdProcesoDictaminado} no está entre los procesos.", nameof(obra));

        var porPar = afirmaciones.ToDictionary(a => (a.IdProceso, a.IdValor));
        var valores = obra.Valores.DistinctBy(v => v.Id).ToList();

        var descartados = new List<ProcesoDescartado>();
        var noDescartados = new List<(ProcesoDeRegla Proceso, List<ValorObservado> Tipicos, List<ValorObservado> Posibles)>();
        foreach (var proceso in procesos)
        {
            var motivos = new List<MotivoDeDescarte>();
            var tipicos = new List<ValorObservado>();
            var posibles = new List<ValorObservado>();
            foreach (var valor in valores)
            {
                if (!porPar.TryGetValue((proceso.Id, valor.Id), out var afirmacion))
                    continue;
                switch (afirmacion.Clasificacion)
                {
                    case Clasificacion.Excluyente:
                        motivos.Add(new MotivoDeDescarte(valor, afirmacion.Clasificacion, afirmacion.Fuente));
                        break;
                    case Clasificacion.Tipico:
                        tipicos.Add(valor);
                        break;
                    case Clasificacion.Posible:
                        posibles.Add(valor);
                        break;
                }
            }

            if (motivos.Count > 0)
                descartados.Add(new ProcesoDescartado(proceso, motivos));
            else
                noDescartados.Add((proceso, tipicos, posibles));
        }

        var ordenados = noDescartados
            .OrderByDescending(c => c.Tipicos.Count)
            .ThenByDescending(c => c.Posibles.Count)
            .ThenBy(c => c.Proceso.Nombre, PorNombre)
            .ToList();

        var candidatos = new List<Candidato>(ordenados.Count);
        for (var i = 0; i < ordenados.Count; i++)
        {
            var (proceso, tipicos, posibles) = ordenados[i];
            var empataConElAnterior = i > 0
                && tipicos.Count == ordenados[i - 1].Tipicos.Count
                && posibles.Count == ordenados[i - 1].Posibles.Count;
            var puesto = empataConElAnterior ? candidatos[i - 1].Puesto : i + 1;
            candidatos.Add(new Candidato(puesto, proceso, tipicos, posibles));
        }

        return new ResultadoObra(
            obra.Identificador,
            dictaminado,
            Resultado(dictaminado, candidatos),
            descartados.OrderBy(d => d.Proceso.Nombre, PorNombre).ToList(),
            candidatos);
    }

    private static TipoDeResultado Resultado(ProcesoDeRegla dictaminado, List<Candidato> candidatos)
    {
        var candidato = candidatos.FirstOrDefault(c => c.Proceso.Id == dictaminado.Id);
        if (candidato is null)
            return TipoDeResultado.Incompatible;

        var primeroSinEmpate = candidato.Puesto == 1 && candidatos.Count(c => c.Puesto == 1) == 1;
        return primeroSinEmpate ? TipoDeResultado.MismoProceso : TipoDeResultado.CandidatosQueLoContienen;
    }
}

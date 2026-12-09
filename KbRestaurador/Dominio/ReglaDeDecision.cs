namespace KbRestaurador.Dominio;

/// <summary>Regla de decisión (FR-030) con su explicación (FR-031), pura (research R-13).</summary>
public static class ReglaDeDecision
{
    /// <exception cref="ArgumentException">El proceso dictaminado no está entre los procesos.</exception>
    public static ResultadoObra Evaluar(
        IReadOnlyCollection<ProcesoDeRegla> procesos, IReadOnlyCollection<AfirmacionDeRegla> afirmaciones, ObraAEvaluar obra) =>
        throw new NotImplementedException();
}

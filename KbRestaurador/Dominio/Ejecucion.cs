namespace KbRestaurador.Dominio;

/// <summary>Resultado de una obra respecto de su proceso dictaminado (FR-030).</summary>
public enum TipoDeResultado
{
    MismoProceso,
    CandidatosQueLoContienen,
    Incompatible,
}

/// <summary>Un proceso del catálogo, tal como interviene en la regla.</summary>
public sealed record ProcesoDeRegla(int Id, string Nombre);

/// <summary>Una afirmación vigente: clasificación y fuente de un par proceso-valor.</summary>
public sealed record AfirmacionDeRegla(int IdProceso, int IdValor, Clasificacion Clasificacion, Fuente Fuente);

/// <summary>Un valor observado en una obra.</summary>
public sealed record ValorObservado(int Id, string Nombre);

/// <summary>Una obra del conjunto de control, con sus valores observados en el orden de la ficha.</summary>
public sealed record ObraAEvaluar(string Identificador, int IdProcesoDictaminado, IReadOnlyList<ValorObservado> Valores);

/// <summary>Resultado de una obra con su explicación (FR-030, FR-031).</summary>
public sealed record ResultadoObra(
    string Identificador,
    ProcesoDeRegla ProcesoDictaminado,
    TipoDeResultado Resultado,
    IReadOnlyList<ProcesoDescartado> Descartados,
    IReadOnlyList<Candidato> Candidatos);

/// <summary>Un proceso descartado, con cada observación que lo descartó.</summary>
public sealed record ProcesoDescartado(ProcesoDeRegla Proceso, IReadOnlyList<MotivoDeDescarte> Motivos);

/// <summary>Una observación y la afirmación excluyente que la convierte en descarte.</summary>
public sealed record MotivoDeDescarte(ValorObservado Valor, Clasificacion Clasificacion, Fuente Fuente);

/// <summary>Un candidato con su puesto y los valores observados que son típicos y posibles.</summary>
public sealed record Candidato(
    int Puesto, ProcesoDeRegla Proceso, IReadOnlyList<ValorObservado> Tipicos, IReadOnlyList<ValorObservado> Posibles);

/// <summary>Una ejecución del conjunto: resultado por obra y resumen. No se guarda (FR-033).</summary>
public sealed record Ejecucion(IReadOnlyList<ResultadoObra> Obras, Resumen Resumen);

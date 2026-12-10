using System.Globalization;
using KbRestaurador.Dominio;
using KbRestaurador.UI.Comun;

namespace KbRestaurador.UI.Validacion;

/// <summary>
/// Reporte de una ejecución (contracts/pantallas.md): resumen arriba y, por obra, el resultado con su
/// explicación. Solo muestra la <see cref="Ejecucion"/>: no guarda nada (FR-033).
/// </summary>
public sealed class ReporteViewModel : ObservableBase
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-AR");

    public ReporteViewModel(Ejecucion ejecucion, Action volver)
    {
        ArgumentNullException.ThrowIfNull(ejecucion);
        Resumen = string.Join(" · ", ejecucion.Resumen.Cifras.Select(c =>
            $"{Texto(c.Resultado)}: {c.Cantidad} ({c.Porcentaje.ToString("0.0", Cultura)} %)"));
        Obras = ejecucion.Obras.Select(o => new ObraDelReporte(
            o.Identificador,
            o.ProcesoDictaminado.Nombre,
            Texto(o.Resultado),
            o.Candidatos.Select(Describir).ToList(),
            o.Descartados.Select(Describir).ToList())).ToList();
        Volver = new ComandoRelevo(volver);
    }

    /// <summary>"Mismo proceso: 15 (75,0 %) · Candidatos que lo contienen: 4 (20,0 %) · Incompatible: 1 (5,0 %)".</summary>
    public string Resumen { get; }

    public IReadOnlyList<ObraDelReporte> Obras { get; }

    public ComandoRelevo Volver { get; }

    public static string Texto(TipoDeResultado resultado) => resultado switch
    {
        TipoDeResultado.MismoProceso => "Mismo proceso",
        TipoDeResultado.CandidatosQueLoContienen => "Candidatos que lo contienen",
        _ => "Incompatible",
    };

    /// <summary>"1.º Albumen · típicos (2): Paper, Brown · posibles (1): Glossy".</summary>
    private static string Describir(Candidato candidato) =>
        $"{candidato.Puesto}.º {candidato.Proceso.Nombre} · típicos ({candidato.Tipicos.Count}): {Nombres(candidato.Tipicos)}" +
        $" · posibles ({candidato.Posibles.Count}): {Nombres(candidato.Posibles)}";

    /// <summary>"Salted Paper: Glossy es excluyente (criterio del restaurador: «Sin brillo»)".</summary>
    private static string Describir(ProcesoDescartado descartado) =>
        $"{descartado.Proceso.Nombre}: " + string.Join("; ", descartado.Motivos.Select(m =>
            $"{m.Valor.Nombre} es excluyente ({Texto(m.Fuente)})"));

    private static string Nombres(IReadOnlyList<ValorObservado> valores) =>
        valores.Count == 0 ? "ninguno" : string.Join(", ", valores.Select(v => v.Nombre));

    private static string Texto(Fuente fuente) => fuente switch
    {
        Fuente.Atlas => "fuente: Atlas",
        Fuente.Criterio { Justificacion: null } => "fuente: criterio del restaurador",
        Fuente.Criterio c => $"fuente: criterio del restaurador, «{c.Justificacion}»",
        _ => "",
    };
}

/// <summary>Una obra del reporte con su explicación.</summary>
public sealed record ObraDelReporte(
    string Identificador, string Proceso, string Resultado, IReadOnlyList<string> Candidatos, IReadOnlyList<string> Descartados)
{
    public bool HayCandidatos => Candidatos.Count > 0;
    /// <summary>Lo que leen la accesibilidad y los lectores de pantalla.</summary>
    public override string ToString() => $"{Identificador}: {Resultado}";


    public bool HayDescartados => Descartados.Count > 0;

    public bool SinCandidatos => Candidatos.Count == 0;
}

using KbRestaurador.Dominio;
using KbRestaurador.Features.Curaduria;
using KbRestaurador.Features.Vocabulario;
using KbRestaurador.UI.Comun;

namespace KbRestaurador.UI.Curaduria;

/// <summary>
/// Ficha de un proceso (contracts/pantallas.md): encabezado y, por vista y faceta, una fila por valor
/// del vocabulario. Muestra lo que devuelven los casos de uso; no tiene reglas propias.
/// </summary>
public sealed class FichaViewModel : ObservableBase
{
    private string? _mensaje;

    public FichaViewModel(
        FichaDeProceso ficha, GuardarAfirmacion guardar, RetirarAfirmacion retirar, GuardarTermino guardarTermino)
    {
        ArgumentNullException.ThrowIfNull(ficha);
        IdProceso = ficha.IdProceso;
        Nombre = ficha.Nombre;
        Ubicacion = $"{ficha.Seccion} › {ficha.Tipo}";
        Especimenes = ficha.M == 1 ? "1 espécimen en el Atlas" : $"{ficha.M} especímenes en el Atlas";
        Vistas = ficha.Vistas.Select(v => new VistaViewModel(
            NombreDe(v.Vista),
            v.Facetas.Select(f => new FacetaViewModel(
                f.NombreEspanol,
                f.NombreAtlas,
                f.Filas.Select(fila => new FilaViewModel(
                    ficha.IdProceso, fila, guardar, retirar, guardarTermino, m => Mensaje = m)).ToList())).ToList())).ToList();
    }

    public int IdProceso { get; }

    public string Nombre { get; }

    /// <summary>Sección y tipo.</summary>
    public string Ubicacion { get; }

    public string Especimenes { get; }

    public IReadOnlyList<VistaViewModel> Vistas { get; }

    /// <summary>Último error de guardado; se borra con la acción siguiente.</summary>
    public string? Mensaje
    {
        get => _mensaje;
        private set => Asignar(ref _mensaje, value);
    }

    private static string NombreDe(Vista vista) => vista switch
    {
        Vista.Objeto => "Objeto",
        Vista.Superficie => "Superficie",
        Vista.Magnificacion => "Magnificación",
        _ => vista.ToString(),
    };
}

/// <summary>Una vista con sus facetas.</summary>
public sealed record VistaViewModel(string Nombre, IReadOnlyList<FacetaViewModel> Facetas);

/// <summary>Una faceta con su nombre en español y el del Atlas.</summary>
public sealed record FacetaViewModel(string NombreEspanol, string NombreAtlas, IReadOnlyList<FilaViewModel> Filas);

/// <summary>Una opción de la columna Clasificación; "Sin datos" no tiene valor.</summary>
public sealed record OpcionClasificacion(string Texto, Clasificacion? Valor)
{
    public override string ToString() => Texto;
}

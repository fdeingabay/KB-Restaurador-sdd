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
    private readonly MarcarAcervo _marcarAcervo;
    private readonly int _m;
    private readonly List<(int IdFaceta, FilaViewModel Fila)> _filas = [];

    private string? _mensaje;
    private bool _enAcervo;
    private Cobertura _cobertura;

    public FichaViewModel(
        FichaDeProceso ficha,
        GuardarAfirmacion guardar,
        RetirarAfirmacion retirar,
        GuardarTermino guardarTermino,
        MarcarAcervo marcarAcervo)
    {
        ArgumentNullException.ThrowIfNull(ficha);
        ArgumentNullException.ThrowIfNull(marcarAcervo);
        _marcarAcervo = marcarAcervo;
        _m = ficha.M;
        _cobertura = ficha.Cobertura;
        _enAcervo = ficha.EnAcervo;
        IdProceso = ficha.IdProceso;
        Nombre = ficha.Nombre;
        Ubicacion = $"{ficha.Seccion} › {ficha.Tipo}";
        Vistas = ficha.Vistas.Select(v => new VistaViewModel(
            NombreDe(v.Vista),
            v.Facetas.Select(f => new FacetaViewModel(
                f.NombreEspanol,
                f.NombreAtlas,
                f.Filas.Select(fila => Fila(f.IdFaceta, new FilaViewModel(
                    ficha.IdProceso, fila, guardar, retirar, guardarTermino, m => Mensaje = m))).ToList())).ToList())).ToList();
    }

    /// <summary>Se guardó la marca de acervo desde la ficha.</summary>
    public event EventHandler<bool>? AcervoCambiado;

    public int IdProceso { get; }

    public string Nombre { get; }

    /// <summary>Sección y tipo.</summary>
    public string Ubicacion { get; }

    /// <summary>"M especímenes · A afirmaciones · S facetas sin datos" (FR-021), recalculada tras cada guardado.</summary>
    public string Cobertura =>
        $"{Contar(_cobertura.Especimenes, "espécimen", "especímenes")} · " +
        $"{Contar(_cobertura.Afirmaciones, "afirmación", "afirmaciones")} · " +
        $"{Contar(_cobertura.FacetasSinDatos, "faceta sin datos", "facetas sin datos")}";

    /// <summary>Casilla de acervo del encabezado (FR-022); si no se puede guardar, vuelve a lo guardado.</summary>
    public bool EnAcervo
    {
        get => _enAcervo;
        set
        {
            if (value == _enAcervo)
                return;
            var resultado = _marcarAcervo.Ejecutar(IdProceso, value);
            Mensaje = resultado.Mensaje;
            if (resultado.EsExito)
            {
                _enAcervo = value;
                Avisar(nameof(EnAcervo));
                AcervoCambiado?.Invoke(this, value);
            }
            else
            {
                AvisarDespues(nameof(EnAcervo));
            }
        }
    }

    public IReadOnlyList<VistaViewModel> Vistas { get; }

    /// <summary>Último error de guardado; se borra con la acción siguiente.</summary>
    public string? Mensaje
    {
        get => _mensaje;
        private set => Asignar(ref _mensaje, value);
    }

    /// <summary>Muestra una marca guardada desde la lista, sin volver a guardarla.</summary>
    public void MostrarAcervo(bool enAcervo)
    {
        _enAcervo = enAcervo;
        Avisar(nameof(EnAcervo));
    }

    private FilaViewModel Fila(int idFaceta, FilaViewModel fila)
    {
        _filas.Add((idFaceta, fila));
        // La fila avisa FuenteVigente cada vez que muestra lo guardado: se recalcula la cobertura.
        fila.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(FilaViewModel.FuenteVigente))
                RecalcularCobertura();
        };
        return fila;
    }

    private void RecalcularCobertura()
    {
        _cobertura = Dominio.Cobertura.Calcular(_m, _filas.Where(f => f.Fila.TieneAfirmacion).Select(f => f.IdFaceta).ToList());
        Avisar(nameof(Cobertura));
    }

    private static string Contar(int cantidad, string singular, string plural) =>
        $"{cantidad} {(cantidad == 1 ? singular : plural)}";

    private void AvisarDespues(string propiedad)
    {
        var despachador = System.Windows.Application.Current?.Dispatcher;
        if (despachador is null)
            Avisar(propiedad);
        else
            despachador.BeginInvoke(() => Avisar(propiedad));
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
public sealed record VistaViewModel(string Nombre, IReadOnlyList<FacetaViewModel> Facetas)
{
    /// <summary>Lo que leen la accesibilidad y los lectores de pantalla.</summary>
    public override string ToString() => Nombre;
}

/// <summary>Una faceta con su nombre en español y el del Atlas.</summary>
public sealed record FacetaViewModel(string NombreEspanol, string NombreAtlas, IReadOnlyList<FilaViewModel> Filas)
{
    /// <summary>Lo que leen la accesibilidad y los lectores de pantalla.</summary>
    public override string ToString() => $"{NombreEspanol} · {NombreAtlas}";
}

/// <summary>Una opción de la columna Clasificación; "Sin datos" no tiene valor.</summary>
public sealed record OpcionClasificacion(string Texto, Clasificacion? Valor)
{
    public override string ToString() => Texto;
}

using KbRestaurador.Dominio;
using KbRestaurador.Features.Validacion;
using KbRestaurador.UI.Comun;

namespace KbRestaurador.UI.Validacion;

/// <summary>
/// Formulario de obra (contracts/pantallas.md): identificador, proceso dictaminado y, por vista y
/// faceta, casillas de los valores del vocabulario (varios por faceta; ninguno = no observada).
/// "Guardar" muestra los errores de FR-027 y no guarda; si el guardado falla, el formulario conserva
/// lo escrito y no se cierra (FR-037).
/// </summary>
public sealed class ObraViewModel : ObservableBase
{
    private readonly GuardarObra _guardar;
    private readonly int? _id;
    private readonly Action _volver;

    private string _identificador;
    private ProcesoDeObra? _proceso;
    private string? _errores;

    /// <param name="obra">La obra a editar, o <c>null</c> para una nueva.</param>
    /// <param name="volver">Vuelve al conjunto de control.</param>
    public ObraViewModel(OpcionesDeObra opciones, GuardarObra guardar, ObraDeControl? obra, Action volver)
    {
        ArgumentNullException.ThrowIfNull(opciones);
        _guardar = guardar;
        _volver = volver;
        _id = obra?.Id;
        _identificador = obra?.Identificador ?? "";
        Titulo = obra is null ? "Nueva obra" : $"Editar obra «{obra.Identificador}»";
        Procesos = opciones.Procesos;
        _proceso = Procesos.FirstOrDefault(p => p.Id == obra?.IdProceso);

        var marcados = obra?.Valores.ToHashSet() ?? [];
        Vistas = opciones.Vistas.Select(v => new VistaDeObraViewModel(
            NombreDe(v.Vista),
            v.Facetas.Select(f => new FacetaDeObraViewModel(
                $"{f.NombreEspanol} · {f.NombreAtlas}",
                f.Valores.Select(valor => new CasillaDeValor(valor, marcados.Contains(valor.Id))).ToList())).ToList())).ToList();

        Guardar = new ComandoRelevo(GuardarObra);
        Cancelar = new ComandoRelevo(volver);
    }

    public string Titulo { get; }

    public IReadOnlyList<ProcesoDeObra> Procesos { get; }

    public IReadOnlyList<VistaDeObraViewModel> Vistas { get; }

    public ComandoRelevo Guardar { get; }

    public ComandoRelevo Cancelar { get; }

    public string Identificador
    {
        get => _identificador;
        set => Asignar(ref _identificador, value ?? "");
    }

    public ProcesoDeObra? Proceso
    {
        get => _proceso;
        set => Asignar(ref _proceso, value);
    }

    /// <summary>Errores del último intento de guardar, uno por línea.</summary>
    public string? Errores
    {
        get => _errores;
        private set => Asignar(ref _errores, value);
    }

    private void GuardarObra()
    {
        var valores = Vistas.SelectMany(v => v.Facetas).SelectMany(f => f.Valores).Where(c => c.Marcada).Select(c => c.Id).ToList();
        var resultado = _guardar.Ejecutar(new ObraEditada(_id, Identificador, Proceso?.Id, valores));
        if (resultado.EsExito)
            _volver();
        else
            Errores = resultado.Mensaje;
    }

    private static string NombreDe(Vista vista) => vista switch
    {
        Vista.Objeto => "Objeto",
        Vista.Superficie => "Superficie",
        Vista.Magnificacion => "Magnificación",
        _ => vista.ToString(),
    };
}

/// <summary>Una vista del formulario.</summary>
public sealed record VistaDeObraViewModel(string Nombre, IReadOnlyList<FacetaDeObraViewModel> Facetas)
{
    /// <summary>Lo que leen la accesibilidad y los lectores de pantalla.</summary>
    public override string ToString() => Nombre;
}

/// <summary>Una faceta con sus casillas.</summary>
public sealed record FacetaDeObraViewModel(string Titulo, IReadOnlyList<CasillaDeValor> Valores)
{
    /// <summary>Lo que leen la accesibilidad y los lectores de pantalla.</summary>
    public override string ToString() => Titulo;
}

/// <summary>Casilla de un valor del vocabulario: término del Atlas y, si se cargó, el español.</summary>
public sealed class CasillaDeValor : ObservableBase
{
    private bool _marcada;

    public CasillaDeValor(ValorDeObra valor, bool marcada)
    {
        Id = valor.Id;
        Texto = valor.TerminoEspanol is null ? valor.NombreAtlas : $"{valor.NombreAtlas} ({valor.TerminoEspanol})";
        _marcada = marcada;
    }

    public int Id { get; }

    public string Texto { get; }

    /// <summary>Lo que leen la accesibilidad y los lectores de pantalla.</summary>
    public override string ToString() => Texto;

    public bool Marcada
    {
        get => _marcada;
        set => Asignar(ref _marcada, value);
    }
}

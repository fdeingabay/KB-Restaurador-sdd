using KbRestaurador.Features.Validacion;
using KbRestaurador.UI.Comun;

namespace KbRestaurador.UI.Validacion;

/// <summary>
/// Conjunto de control (contracts/pantallas.md): lista por identificador con el proceso dictaminado;
/// "Nueva obra", "Editar", "Borrar" y "Ejecutar". Con el conjunto vacío, "Ejecutar" está
/// deshabilitado y se avisa que hace falta al menos una obra (FR-030).
/// </summary>
public sealed class ConjuntoViewModel : ObservableBase
{
    private readonly ListarObras _listar;
    private readonly LeerObra _leer;
    private readonly GuardarObra _guardar;
    private readonly BorrarObra _borrar;
    private readonly EjecutarConjunto _ejecutar;
    private readonly LeerFormularioDeObra _formulario;
    private readonly Action<object> _mostrar;

    private IReadOnlyList<ObraResumida> _obras = [];
    private ObraResumida? _seleccionada;
    private string? _mensaje;

    /// <param name="mostrar">Muestra una pantalla en el contenido de la ventana.</param>
    public ConjuntoViewModel(
        ListarObras listar,
        LeerObra leer,
        GuardarObra guardar,
        BorrarObra borrar,
        EjecutarConjunto ejecutar,
        LeerFormularioDeObra formulario,
        Action<object> mostrar)
    {
        _listar = listar;
        _leer = leer;
        _guardar = guardar;
        _borrar = borrar;
        _ejecutar = ejecutar;
        _formulario = formulario;
        _mostrar = mostrar;
        NuevaObra = new ComandoRelevo(() => AbrirFormulario(null));
        Editar = new ComandoRelevo(() => AbrirFormulario(Seleccionada!.Id), () => Seleccionada is not null);
        Borrar = new ComandoRelevo(BorrarSeleccionada, () => Seleccionada is not null);
        Ejecutar = new ComandoRelevo(EjecutarObras, () => Obras.Count > 0);
        Recargar();
    }

    public string AvisoSinObras => EjecutarConjunto.SinObras;

    public ComandoRelevo NuevaObra { get; }

    public ComandoRelevo Editar { get; }

    public ComandoRelevo Borrar { get; }

    public ComandoRelevo Ejecutar { get; }

    public IReadOnlyList<ObraResumida> Obras
    {
        get => _obras;
        private set
        {
            if (Asignar(ref _obras, value))
                Avisar(nameof(SinObras));
        }
    }

    public bool SinObras => Obras.Count == 0;

    public ObraResumida? Seleccionada
    {
        get => _seleccionada;
        set
        {
            if (!Asignar(ref _seleccionada, value))
                return;
            Editar.Reevaluar();
            Borrar.Reevaluar();
        }
    }

    /// <summary>Error de la última acción.</summary>
    public string? Mensaje
    {
        get => _mensaje;
        private set => Asignar(ref _mensaje, value);
    }

    private void Recargar()
    {
        Obras = _listar.Ejecutar();
        Seleccionada = null;
        Ejecutar.Reevaluar();
    }

    private void Volver()
    {
        Mensaje = null;
        Recargar();
        _mostrar(this);
    }

    private void AbrirFormulario(int? idObra)
    {
        Mensaje = null;
        var obra = idObra is null ? null : _leer.Ejecutar(idObra.Value);
        _mostrar(new ObraViewModel(_formulario.Ejecutar(), _guardar, obra, Volver));
    }

    private void BorrarSeleccionada()
    {
        var resultado = _borrar.Ejecutar(Seleccionada!.Id);
        Recargar();
        Mensaje = resultado.Mensaje;
    }

    private void EjecutarObras()
    {
        var resultado = _ejecutar.Ejecutar();
        Mensaje = resultado.Mensaje;
        if (resultado.EsExito)
            _mostrar(new ReporteViewModel(resultado.Valor!, Volver));
    }
}

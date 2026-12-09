using KbRestaurador.Features.Curaduria;
using KbRestaurador.Features.Ingesta;
using KbRestaurador.UI.Comun;
using KbRestaurador.UI.Curaduria;

namespace KbRestaurador.UI.Principal;

/// <summary>
/// Viewmodel de la ventana principal: el contenido de la derecha es el viewmodel de la pantalla
/// actual, que la ventana dibuja con su <c>DataTemplate</c> (research R-12). Sin instantánea
/// completa, la lista y el conjunto de control no están disponibles (FR-025).
/// </summary>
public sealed class VentanaPrincipalViewModel : ObservableBase
{
    public const string AvisoSinInstantanea = "Primero hay que completar la ingesta";

    private readonly PantallaPrincipalViewModel _principal;
    private readonly EstadoIngesta _estado;
    private readonly Func<int, FichaViewModel> _crearFicha;

    private object? _contenido;
    private bool _hayInstantaneaCompleta;

    /// <param name="crearFicha">Abre la ficha de un proceso (guarda que fue la última abierta).</param>
    /// <param name="inicio">Qué se muestra al iniciar: la última ficha abierta o la principal (FR-025).</param>
    public VentanaPrincipalViewModel(
        PantallaPrincipalViewModel principal,
        ListaProcesosViewModel lista,
        EstadoIngesta estado,
        Func<int, FichaViewModel> crearFicha,
        PantallaDeInicio inicio)
    {
        ArgumentNullException.ThrowIfNull(inicio);
        ArgumentNullException.ThrowIfNull(principal);
        ArgumentNullException.ThrowIfNull(lista);
        ArgumentNullException.ThrowIfNull(estado);
        ArgumentNullException.ThrowIfNull(crearFicha);
        _principal = principal;
        _estado = estado;
        _crearFicha = crearFicha;
        Lista = lista;
        IrAInicio = new ComandoRelevo(MostrarPrincipal);

        _principal.InstantaneaCompletada += (_, _) => Actualizar();
        Lista.ProcesoElegido += (_, idProceso) => MostrarFicha(idProceso);
        Actualizar();
        if (inicio is PantallaDeInicio.Ficha ficha)
            MostrarFicha(ficha.IdProceso);
        else
            MostrarPrincipal();
    }

    public ListaProcesosViewModel Lista { get; }

    public ComandoRelevo IrAInicio { get; }

    public object? Contenido
    {
        get => _contenido;
        private set => Asignar(ref _contenido, value);
    }

    public bool HayInstantaneaCompleta
    {
        get => _hayInstantaneaCompleta;
        private set
        {
            if (Asignar(ref _hayInstantaneaCompleta, value))
                Avisar(nameof(MostrarAvisoSinInstantanea));
        }
    }

    public bool MostrarAvisoSinInstantanea => !HayInstantaneaCompleta;

    /// <summary>El conjunto de control llega con US3; hasta entonces el botón queda deshabilitado.</summary>
    public bool ConjuntoDisponible => false;

    private void Actualizar()
    {
        HayInstantaneaCompleta = _estado.Leer() is EstadoDeIngesta.Completa;
        Lista.Recargar(HayInstantaneaCompleta);
    }

    private void MostrarFicha(int idProceso)
    {
        Contenido = _crearFicha(idProceso);
        Lista.Marcar(idProceso);
    }

    private void MostrarPrincipal()
    {
        Contenido = _principal;
        Lista.Marcar(null);
    }
}

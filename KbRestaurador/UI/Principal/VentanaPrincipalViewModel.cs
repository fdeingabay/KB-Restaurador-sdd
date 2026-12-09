using KbRestaurador.Features.Curaduria;
using KbRestaurador.Features.Ingesta;
using KbRestaurador.UI.Comun;
using KbRestaurador.UI.Curaduria;
using KbRestaurador.UI.Validacion;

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
    private readonly Func<Action<object>, ConjuntoViewModel> _crearConjunto;

    private object? _contenido;
    private bool _hayInstantaneaCompleta;

    /// <param name="crearFicha">Abre la ficha de un proceso (guarda que fue la última abierta).</param>
    /// <param name="crearConjunto">Abre el conjunto de control; recibe cómo mostrar sus pantallas.</param>
    /// <param name="inicio">Qué se muestra al iniciar: la última ficha abierta o la principal (FR-025).</param>
    public VentanaPrincipalViewModel(
        PantallaPrincipalViewModel principal,
        ListaProcesosViewModel lista,
        EstadoIngesta estado,
        Func<int, FichaViewModel> crearFicha,
        Func<Action<object>, ConjuntoViewModel> crearConjunto,
        PantallaDeInicio inicio)
    {
        ArgumentNullException.ThrowIfNull(crearConjunto);
        ArgumentNullException.ThrowIfNull(inicio);
        _crearConjunto = crearConjunto;
        ArgumentNullException.ThrowIfNull(principal);
        ArgumentNullException.ThrowIfNull(lista);
        ArgumentNullException.ThrowIfNull(estado);
        ArgumentNullException.ThrowIfNull(crearFicha);
        _principal = principal;
        _estado = estado;
        _crearFicha = crearFicha;
        Lista = lista;
        IrAInicio = new ComandoRelevo(MostrarPrincipal);
        AbrirConjunto = new ComandoRelevo(MostrarConjunto, () => HayInstantaneaCompleta);

        _principal.InstantaneaCompletada += (_, _) => Actualizar();
        Lista.ProcesoElegido += (_, idProceso) => MostrarFicha(idProceso);
        Lista.AcervoCambiado += (_, cambio) =>
        {
            if (Contenido is FichaViewModel abierta && abierta.IdProceso == cambio.IdProceso)
                abierta.MostrarAcervo(cambio.EnAcervo);
        };
        Actualizar();
        if (inicio is PantallaDeInicio.Ficha ficha)
            MostrarFicha(ficha.IdProceso);
        else
            MostrarPrincipal();
    }

    public ListaProcesosViewModel Lista { get; }

    public ComandoRelevo IrAInicio { get; }

    /// <summary>"Conjunto de control": disponible solo con instantánea completa (FR-025).</summary>
    public ComandoRelevo AbrirConjunto { get; }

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
            if (!Asignar(ref _hayInstantaneaCompleta, value))
                return;
            Avisar(nameof(MostrarAvisoSinInstantanea));
            AbrirConjunto?.Reevaluar();
        }
    }

    public bool MostrarAvisoSinInstantanea => !HayInstantaneaCompleta;

    private void Actualizar()
    {
        HayInstantaneaCompleta = _estado.Leer() is EstadoDeIngesta.Completa;
        Lista.Recargar(HayInstantaneaCompleta);
    }

    private void MostrarFicha(int idProceso)
    {
        Medicion.Medir("abrir ficha");
        var ficha = _crearFicha(idProceso);
        ficha.AcervoCambiado += (_, enAcervo) => Lista.MostrarAcervo(ficha.IdProceso, enAcervo);
        Contenido = ficha;
        Lista.Marcar(idProceso);
    }

    private void MostrarConjunto()
    {
        Contenido = _crearConjunto(pantalla => Contenido = pantalla);
        Lista.Marcar(null);
    }

    private void MostrarPrincipal()
    {
        Contenido = _principal;
        Lista.Marcar(null);
    }
}

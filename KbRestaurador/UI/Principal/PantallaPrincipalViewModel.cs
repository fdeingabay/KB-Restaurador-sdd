using System.Globalization;
using KbRestaurador.Features.Atribucion;
using KbRestaurador.Features.Ingesta;
using KbRestaurador.UI.Comun;

namespace KbRestaurador.UI.Principal;

/// <summary>
/// Pantalla principal (contracts/pantallas.md): atribución del Atlas siempre visible (AC-40) y estado
/// de la instantánea. Sin instantánea completa ofrece descargarla; completa, muestra su fecha y la
/// acción no existe (AC-57).
/// </summary>
public sealed class PantallaPrincipalViewModel : ObservableBase
{
    private readonly EstadoIngesta _estado;
    private readonly Ingerir _ingerir;
    private readonly CancellationToken _cierre;

    private bool _hayInstantaneaCompleta;
    private string? _fechaInstantanea;
    private bool _descargando;
    private string? _mensaje;

    public PantallaPrincipalViewModel(
        EstadoIngesta estado, Ingerir ingerir, LeerAtribucion leerAtribucion, CancellationToken cierre)
    {
        ArgumentNullException.ThrowIfNull(leerAtribucion);
        Atribucion = leerAtribucion.Ejecutar();
        _estado = estado;
        _ingerir = ingerir;
        _cierre = cierre;
        Descargar = new ComandoRelevo(IniciarDescarga, () => !_hayInstantaneaCompleta && !_descargando);
        Actualizar();
    }

    /// <summary>Se dispara cuando la instantánea queda completa.</summary>
    public event EventHandler? InstantaneaCompletada;

    public ComandoRelevo Descargar { get; }

    /// <summary>Fuente, aviso y dirección del Atlas (FR-034).</summary>
    public Atribucion Atribucion { get; }

    public bool HayInstantaneaCompleta
    {
        get => _hayInstantaneaCompleta;
        private set
        {
            if (Asignar(ref _hayInstantaneaCompleta, value))
                Avisar(nameof(MostrarDescarga));
        }
    }

    /// <summary>El botón "Descargar datos del Atlas" existe solo sin instantánea completa.</summary>
    public bool MostrarDescarga => !HayInstantaneaCompleta;

    public string? FechaInstantanea
    {
        get => _fechaInstantanea;
        private set => Asignar(ref _fechaInstantanea, value);
    }

    public bool Descargando
    {
        get => _descargando;
        private set => Asignar(ref _descargando, value);
    }

    /// <summary>Resultado de la última descarga que no terminó completa.</summary>
    public string? Mensaje
    {
        get => _mensaje;
        private set => Asignar(ref _mensaje, value);
    }

    private void Actualizar()
    {
        var estado = _estado.Leer();
        HayInstantaneaCompleta = estado is EstadoDeIngesta.Completa;
        FechaInstantanea = estado is EstadoDeIngesta.Completa completa
            ? "Datos del Atlas descargados el " +
              completa.Fecha.ToLocalTime().ToString("d 'de' MMMM 'de' yyyy, HH:mm", CultureInfo.CurrentCulture) + "."
            : null;
        Descargar.Reevaluar();
    }

    private async void IniciarDescarga()
    {
        Descargando = true;
        Mensaje = null;
        Descargar.Reevaluar();
        try
        {
            var fin = await Task.Run(() => _ingerir.Ejecutar(null, _cierre));
            Mensaje = fin switch
            {
                FinDeIngesta.Cortada cortada => cortada.Mensaje,
                FinDeIngesta.Interrumpida interrumpida => interrumpida.Mensaje,
                _ => null,
            };
        }
        catch (Exception ex)
        {
            Mensaje = $"La descarga se detuvo por un error inesperado. ({ex.Message})";
        }
        finally
        {
            Descargando = false;
            Actualizar();
        }

        if (HayInstantaneaCompleta)
            InstantaneaCompletada?.Invoke(this, EventArgs.Empty);
    }
}

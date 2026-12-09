using System.Globalization;
using KbRestaurador.Features.Atribucion;
using KbRestaurador.Features.Ingesta;
using KbRestaurador.UI.Comun;

namespace KbRestaurador.UI.Principal;

/// <summary>
/// Pantalla principal (contracts/pantallas.md): atribución del Atlas siempre visible (AC-40) y estado
/// de la instantánea. Sin instantánea ofrece descargarla; en curso o cortada, retomarla, con el
/// progreso "N de T recursos" (FR-008); completa, muestra su fecha y la acción no existe (AC-57).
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
    private bool _enCurso;
    private string? _progreso;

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

    /// <summary>El botón de descarga existe solo sin instantánea completa.</summary>
    public bool MostrarDescarga => !HayInstantaneaCompleta;

    /// <summary>"Descargar datos del Atlas" o, con una ingesta sin completar, "Retomar descarga".</summary>
    public string TextoDescarga => _enCurso ? "Retomar descarga" : "Descargar datos del Atlas";

    /// <summary>Explicación junto al botón.</summary>
    public string Explicacion => _enCurso
        ? "La descarga de los datos del Atlas quedó sin terminar. Al retomarla no se vuelve a pedir lo ya descargado (hace falta conexión a internet)."
        : "Todavía no hay datos del Atlas. Para empezar, descargalos (hace falta conexión a internet).";

    /// <summary>"N de T recursos", o "N recursos" mientras T no se conoce; nulo sin ingesta empezada.</summary>
    public string? Progreso
    {
        get => _progreso;
        private set => Asignar(ref _progreso, value);
    }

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
        _enCurso = estado is EstadoDeIngesta.EnCurso;
        Avisar(nameof(TextoDescarga));
        Avisar(nameof(Explicacion));
        Progreso = estado is EstadoDeIngesta.EnCurso enCurso ? TextoDeProgreso(enCurso.Descargados, enCurso.Total) : null;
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
            // Progress<T> se crea en el hilo de la interfaz: cada informe vuelve a ese hilo.
            var progreso = new Progress<ProgresoIngesta>(p => Progreso = TextoDeProgreso(p.Descargados, p.Total));
            var fin = await Task.Run(() => _ingerir.Ejecutar(progreso, _cierre));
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

    private static string TextoDeProgreso(int descargados, int? total)
    {
        var unidad = (total ?? descargados) == 1 ? "recurso" : "recursos";
        return total is null ? $"{descargados} {unidad}" : $"{descargados} de {total} {unidad}";
    }
}

using System.Windows;
using KbRestaurador.Dominio;
using KbRestaurador.Features.Curaduria;
using KbRestaurador.UI.Comun;

namespace KbRestaurador.UI.Principal;

/// <summary>
/// Un proceso de la lista, con su sección para agruparlo en la vista y su casilla de acervo (FR-022).
/// Si marcar o desmarcar devuelve Falla, la casilla vuelve a mostrar lo guardado (FR-037).
/// </summary>
public sealed class ElementoDeLista : ObservableBase
{
    private readonly Func<ElementoDeLista, bool, bool> _marcar;
    private bool _enAcervo;

    /// <param name="marcar">Guarda la marca; devuelve si se pudo.</param>
    public ElementoDeLista(int id, string nombre, string seccion, bool enAcervo, Func<ElementoDeLista, bool, bool> marcar)
    {
        Id = id;
        Nombre = nombre;
        Seccion = seccion;
        _enAcervo = enAcervo;
        _marcar = marcar;
    }

    public int Id { get; }

    public string Nombre { get; }

    public string Seccion { get; }

    public bool EnAcervo
    {
        get => _enAcervo;
        set
        {
            if (value == _enAcervo)
                return;
            if (_marcar(this, value))
            {
                _enAcervo = value;
                Avisar(nameof(EnAcervo));
            }
            else
            {
                AvisarDespues(nameof(EnAcervo));
            }
        }
    }

    /// <summary>Muestra una marca guardada en otra pantalla, sin volver a guardarla.</summary>
    public void Mostrar(bool enAcervo)
    {
        _enAcervo = enAcervo;
        Avisar(nameof(EnAcervo));
    }

    /// <summary>El nombre, que también es lo que leen la accesibilidad y los lectores de pantalla.</summary>
    public override string ToString() => Nombre;

    private void AvisarDespues(string propiedad)
    {
        var despachador = Application.Current?.Dispatcher;
        if (despachador is null)
            Avisar(propiedad);
        else
            despachador.BeginInvoke(() => Avisar(propiedad));
    }
}

/// <summary>
/// Lista de procesos del panel izquierdo, agrupada por sección en el orden del catálogo, con
/// búsqueda por nombre, filtro "Solo del acervo" y la casilla de acervo de cada proceso
/// (FR-022 a FR-024). Sin instantánea completa está deshabilitada (FR-025).
/// </summary>
public sealed class ListaProcesosViewModel : ObservableBase
{
    private readonly ListarProcesos _listar;
    private readonly MarcarAcervo _marcarAcervo;

    private IReadOnlyList<ElementoDeLista> _procesos = [];
    private ElementoDeLista? _seleccionado;
    private bool _habilitada;
    private bool _seleccionandoDesdeAfuera;
    private string _textoBusqueda = "";
    private bool _soloAcervo;
    private string? _mensaje;

    public ListaProcesosViewModel(ListarProcesos listar, MarcarAcervo marcarAcervo)
    {
        ArgumentNullException.ThrowIfNull(listar);
        ArgumentNullException.ThrowIfNull(marcarAcervo);
        _listar = listar;
        _marcarAcervo = marcarAcervo;
    }

    /// <summary>El restaurador eligió un proceso en la lista.</summary>
    public event EventHandler<int>? ProcesoElegido;

    /// <summary>Se guardó la marca de acervo de un proceso desde la lista.</summary>
    public event EventHandler<(int IdProceso, bool EnAcervo)>? AcervoCambiado;

    public IReadOnlyList<ElementoDeLista> Procesos
    {
        get => _procesos;
        private set
        {
            if (Asignar(ref _procesos, value))
                Avisar(nameof(SinCoincidencias));
        }
    }

    /// <summary>Con la lista habilitada, ningún proceso cumple la búsqueda o el filtro.</summary>
    public bool SinCoincidencias => Habilitada && Procesos.Count == 0;

    public ElementoDeLista? Seleccionado
    {
        get => _seleccionado;
        set
        {
            if (Asignar(ref _seleccionado, value) && value is not null && !_seleccionandoDesdeAfuera)
                ProcesoElegido?.Invoke(this, value.Id);
        }
    }

    public bool Habilitada
    {
        get => _habilitada;
        private set
        {
            if (Asignar(ref _habilitada, value))
                Avisar(nameof(SinCoincidencias));
        }
    }

    /// <summary>Parte del nombre a buscar, sin distinguir mayúsculas (FR-024).</summary>
    public string TextoBusqueda
    {
        get => _textoBusqueda;
        set
        {
            if (!Asignar(ref _textoBusqueda, value ?? ""))
                return;
            Medicion.Medir("buscar");
            Releer();
        }
    }

    /// <summary>"Solo del acervo" (FR-023).</summary>
    public bool SoloAcervo
    {
        get => _soloAcervo;
        set
        {
            if (Asignar(ref _soloAcervo, value))
                Releer();
        }
    }

    /// <summary>Error de la última marca de acervo.</summary>
    public string? Mensaje
    {
        get => _mensaje;
        private set => Asignar(ref _mensaje, value);
    }

    /// <summary>Vuelve a leer la lista; se habilita solo con instantánea completa.</summary>
    public void Recargar(bool hayInstantaneaCompleta)
    {
        Habilitada = hayInstantaneaCompleta;
        Releer();
    }

    /// <summary>Marca un proceso (o ninguno) sin avisar que se eligió: la ficha ya está abierta.</summary>
    public void Marcar(int? idProceso)
    {
        _seleccionandoDesdeAfuera = true;
        try
        {
            Seleccionado = idProceso is null ? null : Procesos.FirstOrDefault(p => p.Id == idProceso);
        }
        finally
        {
            _seleccionandoDesdeAfuera = false;
        }
    }

    /// <summary>Muestra una marca de acervo guardada desde la ficha.</summary>
    public void MostrarAcervo(int idProceso, bool enAcervo)
    {
        if (SoloAcervo)
            Releer();
        else
            Procesos.FirstOrDefault(p => p.Id == idProceso)?.Mostrar(enAcervo);
    }

    private void Releer()
    {
        var seleccionado = Seleccionado?.Id;
        Procesos = Habilitada
            ? _listar.Ejecutar(TextoBusqueda, SoloAcervo)
                .SelectMany(s => s.Procesos.Select(p => new ElementoDeLista(p.Id, p.Nombre, s.Nombre, p.EnAcervo, GuardarMarca)))
                .ToList()
            : [];
        Marcar(seleccionado);
    }

    private bool GuardarMarca(ElementoDeLista elemento, bool enAcervo)
    {
        var resultado = _marcarAcervo.Ejecutar(elemento.Id, enAcervo);
        Mensaje = resultado.Mensaje;
        if (!resultado.EsExito)
            return false;

        AcervoCambiado?.Invoke(this, (elemento.Id, enAcervo));
        if (SoloAcervo && !enAcervo)
        {
            // Se quita de la lista después de que la casilla termine de actualizarse (AC-29).
            var despachador = Application.Current?.Dispatcher;
            if (despachador is null)
                Releer();
            else
                despachador.BeginInvoke(Releer);
        }

        return true;
    }
}

using KbRestaurador.Features.Curaduria;
using KbRestaurador.UI.Comun;

namespace KbRestaurador.UI.Principal;

/// <summary>Un proceso de la lista, con su sección para agruparlo en la vista.</summary>
public sealed record ElementoDeLista(int Id, string Nombre, string Seccion)
{
    /// <summary>El nombre, que también es lo que leen la accesibilidad y los lectores de pantalla.</summary>
    public override string ToString() => Nombre;
}

/// <summary>
/// Lista de procesos del panel izquierdo, agrupada por sección en el orden del catálogo (FR-024).
/// Sin instantánea completa está deshabilitada (FR-025).
/// </summary>
public sealed class ListaProcesosViewModel : ObservableBase
{
    private readonly ListarProcesos _listar;

    private IReadOnlyList<ElementoDeLista> _procesos = [];
    private ElementoDeLista? _seleccionado;
    private bool _habilitada;
    private bool _seleccionandoDesdeAfuera;

    public ListaProcesosViewModel(ListarProcesos listar)
    {
        ArgumentNullException.ThrowIfNull(listar);
        _listar = listar;
    }

    /// <summary>El restaurador eligió un proceso en la lista.</summary>
    public event EventHandler<int>? ProcesoElegido;

    public IReadOnlyList<ElementoDeLista> Procesos
    {
        get => _procesos;
        private set => Asignar(ref _procesos, value);
    }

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
        private set => Asignar(ref _habilitada, value);
    }

    /// <summary>Vuelve a leer la lista; se habilita solo con instantánea completa.</summary>
    public void Recargar(bool hayInstantaneaCompleta)
    {
        Habilitada = hayInstantaneaCompleta;
        Procesos = hayInstantaneaCompleta
            ? _listar.Ejecutar("", soloAcervo: false)
                .SelectMany(s => s.Procesos.Select(p => new ElementoDeLista(p.Id, p.Nombre, s.Nombre)))
                .ToList()
            : [];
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
}

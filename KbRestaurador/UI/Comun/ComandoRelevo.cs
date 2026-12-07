using System.Windows.Input;

namespace KbRestaurador.UI.Comun;

/// <summary>
/// <see cref="ICommand"/> que delega en una acción y, opcionalmente, en una condición. La vista
/// vuelve a consultar la condición solo cuando el viewmodel llama a <see cref="Reevaluar"/>
/// (research R-12).
/// </summary>
public sealed class ComandoRelevo : ICommand
{
    private readonly Action _ejecutar;
    private readonly Func<bool>? _puedeEjecutar;

    public ComandoRelevo(Action ejecutar, Func<bool>? puedeEjecutar = null)
    {
        ArgumentNullException.ThrowIfNull(ejecutar);
        _ejecutar = ejecutar;
        _puedeEjecutar = puedeEjecutar;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _puedeEjecutar?.Invoke() ?? true;

    public void Execute(object? parameter)
    {
        if (CanExecute(parameter))
            _ejecutar();
    }

    /// <summary>Avisa a la vista que la condición puede haber cambiado.</summary>
    public void Reevaluar() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

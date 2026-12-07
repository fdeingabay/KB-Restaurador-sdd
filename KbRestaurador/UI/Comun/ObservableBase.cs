using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace KbRestaurador.UI.Comun;

/// <summary>Base de los viewmodels: avisa a la vista cuando cambia una propiedad (research R-12).</summary>
public abstract class ObservableBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Asigna <paramref name="valor"/> y avisa solo si cambió. Devuelve si cambió.</summary>
    protected bool Asignar<T>(ref T campo, T valor, [CallerMemberName] string? propiedad = null)
    {
        if (EqualityComparer<T>.Default.Equals(campo, valor))
            return false;

        campo = valor;
        Avisar(propiedad);
        return true;
    }

    /// <summary>Avisa que cambió una propiedad calculada.</summary>
    protected void Avisar([CallerMemberName] string? propiedad = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propiedad));
}

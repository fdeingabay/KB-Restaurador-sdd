using KbRestaurador.UI.Comun;

namespace KbRestaurador.UI.Principal;

/// <summary>
/// Viewmodel de la ventana principal: el contenido de la derecha es el viewmodel de la pantalla
/// actual, que la ventana dibuja con su <c>DataTemplate</c> (research R-12). Las pantallas se
/// agregan con sus historias.
/// </summary>
public sealed class VentanaPrincipalViewModel : ObservableBase
{
    private object? _contenido;

    public object? Contenido
    {
        get => _contenido;
        set => Asignar(ref _contenido, value);
    }
}

using System.Windows;

namespace KbRestaurador.UI.Principal;

/// <summary>
/// Pantalla de error de arranque (FR-035, FR-037): muestra el mensaje y no ofrece ninguna función;
/// al cerrarla se cierra la aplicación.
/// </summary>
public partial class ErrorDeArranqueWindow : Window
{
    public ErrorDeArranqueWindow(string mensaje)
    {
        InitializeComponent();
        TextoMensaje.Text = mensaje;
    }

    private void Cerrar_Click(object sender, RoutedEventArgs e) => Close();
}

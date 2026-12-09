using System.Windows.Controls;
using System.Windows.Input;

namespace KbRestaurador.UI.Curaduria;

public partial class FichaView : UserControl
{
    public FichaView()
    {
        InitializeComponent();
    }

    /// <summary>Enter guarda el término como al salir del campo (FR-038).</summary>
    private void Termino_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || sender is not TextBox campo)
            return;

        campo.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        e.Handled = true;
    }
}

using System.Windows.Controls;
using System.Windows.Input;

namespace KbRestaurador.UI.Validacion;

public partial class ConjuntoView : UserControl
{
    public ConjuntoView()
    {
        InitializeComponent();
    }

    /// <summary>Doble clic en una obra la abre para editar, como "Editar".</summary>
    private void Lista_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is ConjuntoViewModel conjunto && conjunto.Editar.CanExecute(null))
            conjunto.Editar.Execute(null);
    }
}

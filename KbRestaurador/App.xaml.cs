using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using KbRestaurador.Infrastructure;
using KbRestaurador.UI.Principal;
using Microsoft.Data.Sqlite;

namespace KbRestaurador;

/// <summary>
/// Raíz de composición (research R-12): abre la carpeta de datos junto al .exe y la base, y arma la
/// ventana principal. Si la carpeta no se puede usar, muestra la pantalla de error de arranque.
/// </summary>
public partial class App : Application
{
    private const string MensajeOtraInstancia = "La aplicación ya está abierta.";

    private const string MensajeSinEscritura =
        "No se puede guardar en la carpeta de la aplicación. Copiala a una carpeta donde tengas " +
        "permiso de escritura (por ejemplo, Documentos) y abrila desde ahí.";

    private CarpetaDatos? _carpeta;
    private BaseDeDatos? _base;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        AplicarCultura();

        // AppContext.BaseDirectory: la carpeta del .exe, también en single-file (nunca Assembly.Location).
        _carpeta = new CarpetaDatos(AppContext.BaseDirectory);
        switch (_carpeta.Abrir())
        {
            case EstadoCarpeta.OtraInstancia:
                MostrarErrorDeArranque(MensajeOtraInstancia);
                return;
            case EstadoCarpeta.SinEscritura:
                MostrarErrorDeArranque(MensajeSinEscritura);
                return;
        }

        try
        {
            _base = new BaseDeDatos(_carpeta.RutaDatos);
        }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException)
        {
            MostrarErrorDeArranque(MensajeSinEscritura);
            return;
        }

        MainWindow = new MainWindow { DataContext = new VentanaPrincipalViewModel() };
        MainWindow.Show();
    }

    /// <summary>Cierre ordenado: checkpoint del WAL y después se suelta el bloqueo (research R-07).</summary>
    protected override void OnExit(ExitEventArgs e)
    {
        _base?.Dispose();
        _carpeta?.Dispose();
        base.OnExit(e);
    }

    private void MostrarErrorDeArranque(string mensaje)
    {
        _carpeta?.Dispose();
        _carpeta = null;
        MainWindow = new ErrorDeArranqueWindow(mensaje);
        MainWindow.Show();
    }

    /// <summary>Números y porcentajes con coma decimal ("66,7 %"), también en los bindings (research R-12).</summary>
    private static void AplicarCultura()
    {
        var cultura = CultureInfo.GetCultureInfo("es-AR");
        CultureInfo.DefaultThreadCurrentCulture = cultura;
        CultureInfo.DefaultThreadCurrentUICulture = cultura;
        CultureInfo.CurrentCulture = cultura;
        CultureInfo.CurrentUICulture = cultura;
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(cultura.IetfLanguageTag)));
    }
}

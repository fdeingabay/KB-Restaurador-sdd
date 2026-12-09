using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using KbRestaurador.Externos.Atlas;
using KbRestaurador.Features.Atribucion;
using KbRestaurador.Features.Curaduria;
using KbRestaurador.Features.Ingesta;
using KbRestaurador.Features.Validacion;
using KbRestaurador.Features.Vocabulario;
using KbRestaurador.Infrastructure;
using KbRestaurador.UI.Curaduria;
using KbRestaurador.UI.Principal;
using KbRestaurador.UI.Validacion;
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

    private readonly CancellationTokenSource _cierre = new();

    private CarpetaDatos? _carpeta;
    private BaseDeDatos? _base;
    private ClienteAtlas? _clienteAtlas;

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

        _clienteAtlas = new ClienteAtlas(TimeProvider.System);
        var almacen = new AlmacenRecursos(_carpeta.RutaRecursos);
        var estadoIngesta = new EstadoIngesta(_base, almacen);
        var ingerir = new Ingerir(_base, almacen, _clienteAtlas, TimeProvider.System);

        var principal = new PantallaPrincipalViewModel(estadoIngesta, ingerir, new LeerAtribucion(), _cierre.Token);
        var marcarAcervo = new MarcarAcervo(_base);
        var lista = new ListaProcesosViewModel(new ListarProcesos(_base), marcarAcervo);
        var abrirFicha = new AbrirFicha(_base);
        var guardarAfirmacion = new GuardarAfirmacion(_base);
        var retirarAfirmacion = new RetirarAfirmacion(_base);
        var guardarTermino = new GuardarTermino(_base);
        FichaViewModel CrearFicha(int idProceso) =>
            new(abrirFicha.Ejecutar(idProceso), guardarAfirmacion, retirarAfirmacion, guardarTermino, marcarAcervo);

        var listarObras = new ListarObras(_base);
        var leerObra = new LeerObra(_base);
        var guardarObra = new GuardarObra(_base);
        var borrarObra = new BorrarObra(_base);
        var ejecutarConjunto = new EjecutarConjunto(_base);
        var formularioDeObra = new LeerFormularioDeObra(_base);
        ConjuntoViewModel CrearConjunto(Action<object> mostrar) =>
            new(listarObras, leerObra, guardarObra, borrarObra, ejecutarConjunto, formularioDeObra, mostrar);

        MainWindow = new MainWindow
        {
            DataContext = new VentanaPrincipalViewModel(
                principal, lista, estadoIngesta, CrearFicha, CrearConjunto, new PantallaInicial(_base).Ejecutar()),
        };
        // Cerrar la ventana durante una ingesta la corta: termina como Cortada y conserva lo guardado.
        MainWindow.Closing += (_, _) => _cierre.Cancel();
        MainWindow.Show();
    }

    /// <summary>
    /// Cierre ordenado: se corta la ingesta, checkpoint del WAL y después se suelta el bloqueo
    /// (research R-07). <see cref="BaseDeDatos"/> serializa los accesos: un guardado en curso
    /// termina antes de cerrar.
    /// </summary>
    protected override void OnExit(ExitEventArgs e)
    {
        _cierre.Cancel();
        _clienteAtlas?.Dispose();
        _base?.Dispose();
        _carpeta?.Dispose();
        _cierre.Dispose();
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

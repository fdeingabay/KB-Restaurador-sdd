using System.Windows;
using KbRestaurador.Dominio;
using KbRestaurador.Features.Curaduria;
using KbRestaurador.Features.Vocabulario;
using KbRestaurador.UI.Comun;

namespace KbRestaurador.UI.Curaduria;

/// <summary>
/// Una fila de la ficha: valor (Atlas y término en español editable), "N de M", clasificación y
/// fuente. Elegir típico, posible o excluyente abre el panel de fuente, precargado con la vigente
/// (FR-018); "Guardar" exige una fuente (FR-020). "Sin datos" retira en el acto. Si un guardado
/// falla, se muestra el mensaje y la fila vuelve a lo guardado (FR-037).
/// </summary>
public sealed class FilaViewModel : ObservableBase
{
    public static readonly IReadOnlyList<OpcionClasificacion> Opciones =
    [
        new("Sin datos", null),
        new("Típico", Clasificacion.Tipico),
        new("Posible", Clasificacion.Posible),
        new("Excluyente", Clasificacion.Excluyente),
    ];

    private readonly int _idProceso;
    private readonly GuardarAfirmacion _guardar;
    private readonly RetirarAfirmacion _retirar;
    private readonly GuardarTermino _guardarTermino;
    private readonly Action<string?> _informar;

    private AfirmacionVigente? _vigente;
    private string? _terminoGuardado;
    private string _termino;
    private OpcionClasificacion _elegida;
    private bool _panelAbierto;
    private bool _fuenteAtlas;
    private bool _fuenteCriterio;
    private string? _justificacion;

    public FilaViewModel(
        int idProceso,
        FilaDeFicha fila,
        GuardarAfirmacion guardar,
        RetirarAfirmacion retirar,
        GuardarTermino guardarTermino,
        Action<string?> informar)
    {
        _idProceso = idProceso;
        _guardar = guardar;
        _retirar = retirar;
        _guardarTermino = guardarTermino;
        _informar = informar;
        IdValor = fila.IdValor;
        NombreAtlas = fila.NombreAtlas;
        Especimenes = fila.Especimenes;
        _vigente = fila.Afirmacion;
        _terminoGuardado = fila.TerminoEspanol;
        _termino = fila.TerminoEspanol ?? "";
        _elegida = OpcionDe(_vigente);
        GuardarClasificacion = new ComandoRelevo(Guardar, () => FuenteAtlas || FuenteCriterio);
        Cancelar = new ComandoRelevo(CerrarPanel);
    }

    public int IdValor { get; }

    public string NombreAtlas { get; }

    /// <summary>"N de M".</summary>
    public string Especimenes { get; }

    public IReadOnlyList<OpcionClasificacion> OpcionesDeClasificacion => Opciones;

    public ComandoRelevo GuardarClasificacion { get; }

    public ComandoRelevo Cancelar { get; }

    /// <summary>Término en español; se guarda al salir del campo o con Enter (FR-038).</summary>
    public string Termino
    {
        get => _termino;
        set
        {
            if (!Asignar(ref _termino, value ?? ""))
                return;
            if (TerminoEspanol.Normalizar(_termino) == _terminoGuardado)
                return;

            var resultado = _guardarTermino.Ejecutar(IdValor, _termino);
            _informar(resultado.Mensaje);
            if (resultado.EsExito)
            {
                _terminoGuardado = TerminoEspanol.Normalizar(_termino);
                if (_terminoGuardado is null)
                    _termino = "";
            }
            else
            {
                _termino = _terminoGuardado ?? "";
            }

            AvisarDespues(nameof(Termino));
        }
    }

    public OpcionClasificacion ClasificacionElegida
    {
        get => _elegida;
        set
        {
            if (value is null || !Asignar(ref _elegida, value))
                return;

            if (value.Valor is null)
                Retirar();
            else if (!PanelAbierto)
                AbrirPanel();
        }
    }

    /// <summary>Lo que leen la accesibilidad y los lectores de pantalla.</summary>
    public override string ToString() => NombreAtlas;

    /// <summary>El par tiene una afirmación guardada (típico, posible o excluyente).</summary>
    public bool TieneAfirmacion => _vigente is not null;

    /// <summary>Fuente de la afirmación vigente, para la columna Fuente.</summary>
    public string FuenteVigente => _vigente?.Fuente switch
    {
        Dominio.Fuente.Atlas => "Atlas",
        Dominio.Fuente.Criterio => "Criterio del restaurador",
        _ => "",
    };

    /// <summary>Justificación vigente (se muestra al pasar el mouse por la fuente).</summary>
    public string? JustificacionVigente => (_vigente?.Fuente as Fuente.Criterio)?.Justificacion;

    public bool PanelAbierto
    {
        get => _panelAbierto;
        private set => Asignar(ref _panelAbierto, value);
    }

    public bool FuenteAtlas
    {
        get => _fuenteAtlas;
        set
        {
            if (!Asignar(ref _fuenteAtlas, value))
                return;
            if (value)
                FuenteCriterio = false;
            GuardarClasificacion.Reevaluar();
        }
    }

    public bool FuenteCriterio
    {
        get => _fuenteCriterio;
        set
        {
            if (!Asignar(ref _fuenteCriterio, value))
                return;
            if (value)
                FuenteAtlas = false;
            GuardarClasificacion.Reevaluar();
        }
    }

    public string? Justificacion
    {
        get => _justificacion;
        set => Asignar(ref _justificacion, value);
    }

    private static OpcionClasificacion OpcionDe(AfirmacionVigente? afirmacion) =>
        Opciones.First(o => o.Valor == afirmacion?.Clasificacion);

    private void AbrirPanel()
    {
        _informar(null);
        FuenteAtlas = _vigente?.Fuente is Fuente.Atlas;
        FuenteCriterio = _vigente?.Fuente is Fuente.Criterio;
        Justificacion = JustificacionVigente;
        PanelAbierto = true;
    }

    private void Guardar()
    {
        var clasificacion = _elegida.Valor;
        if (clasificacion is null)
            return;

        Medicion.Medir("guardar afirmación");
        Fuente fuente = FuenteAtlas ? new Fuente.Atlas() : new Fuente.Criterio(Justificacion);
        var resultado = _guardar.Ejecutar(_idProceso, IdValor, clasificacion.Value, fuente);
        _informar(resultado.Mensaje);
        if (resultado.EsExito)
        {
            var guardada = fuente is Fuente.Criterio c && string.IsNullOrWhiteSpace(c.Justificacion)
                ? new Fuente.Criterio(null)
                : fuente;
            _vigente = new AfirmacionVigente(clasificacion.Value, guardada);
        }

        CerrarPanel();
    }

    private void Retirar()
    {
        PanelAbierto = false;
        if (_vigente is null)
        {
            _informar(null);
            return;
        }

        var resultado = _retirar.Ejecutar(_idProceso, IdValor);
        _informar(resultado.Mensaje);
        if (resultado.EsExito)
            _vigente = null;
        MostrarVigente();
    }

    /// <summary>Cierra el panel y vuelve a mostrar lo guardado.</summary>
    private void CerrarPanel()
    {
        PanelAbierto = false;
        MostrarVigente();
    }

    private void MostrarVigente()
    {
        _elegida = OpcionDe(_vigente);
        Avisar(nameof(FuenteVigente));
        Avisar(nameof(JustificacionVigente));
        // La lista desplegable no toma un cambio hecho mientras actualiza su propia selección.
        AvisarDespues(nameof(ClasificacionElegida));
    }

    private void AvisarDespues(string propiedad)
    {
        var despachador = Application.Current?.Dispatcher;
        if (despachador is null)
            Avisar(propiedad);
        else
            despachador.BeginInvoke(() => Avisar(propiedad));
    }
}

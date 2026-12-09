using System.IO;
using System.Text.RegularExpressions;
using KbRestaurador.Dominio;
using KbRestaurador.Features.Curaduria;
using KbRestaurador.Features.Ingesta;
using KbRestaurador.Features.Validacion;
using KbRestaurador.Features.Vocabulario;
using KbRestaurador.Infrastructure;
using KbRestaurador.Tests.Soporte;

namespace KbRestaurador.Tests.Infrastructure;

/// <summary>
/// La carpeta de datos es todo: copiarla a otra ruta la lleva entera (AC-44), y copiar un respaldo
/// encima vuelve a sus datos (AC-45). Ningún dato guarda rutas absolutas (RNF-04).
/// </summary>
public sealed class PortabilidadTests : IDisposable
{
    private readonly EntornoIngesta _entorno = new();
    private readonly CarpetaTemporal _otra = new();

    private int _proceso;
    private int _valor;

    public void Dispose()
    {
        _entorno.Dispose();
        _otra.Dispose();
    }

    private string RutaDatos => Path.GetDirectoryName(_entorno.RutaRecursos)!;

    /// <summary>Ingesta completa con los fixtures reales y un dato de cada tipo.</summary>
    private async Task Preparar()
    {
        Assert.IsType<FinDeIngesta.Completa>(await _entorno.ServirReales().Ejecutar());
        _proceso = Convert.ToInt32(_entorno.Filas("SELECT id FROM proceso ORDER BY id LIMIT 1")[0][0]);
        _valor = Convert.ToInt32(_entorno.Filas("SELECT id FROM valor WHERE nombre <> 'Unknown' ORDER BY id LIMIT 1")[0][0]);
        var baseDeDatos = _entorno.Base;
        Assert.True(new GuardarAfirmacion(baseDeDatos).Ejecutar(_proceso, _valor, Clasificacion.Tipico, new Fuente.Atlas()).EsExito);
        Assert.True(new GuardarTermino(baseDeDatos).Ejecutar(_valor, "Término").EsExito);
        Assert.True(new MarcarAcervo(baseDeDatos).Ejecutar(_proceso, presente: true).EsExito);
        Assert.True(new GuardarObra(baseDeDatos).Ejecutar(new ObraEditada(null, "INV-001", _proceso, [_valor])).EsExito);
        new AbrirFicha(baseDeDatos).Ejecutar(_proceso);
    }

    [Fact]
    [Trait("AC", "AC-44")]
    public async Task Copiar_la_carpeta_cerrada_a_otra_ruta_lleva_la_instantanea_y_todos_los_datos()
    {
        await Preparar();
        _entorno.Base.Dispose();
        var destino = Path.Combine(_otra.Ruta, "otra máquina", "datos");
        CopiarCarpeta(RutaDatos, destino);

        using var copia = new BaseDeDatos(destino);
        var almacen = new AlmacenRecursos(Path.Combine(destino, "recursos"));
        Assert.IsType<EstadoDeIngesta.Completa>(new EstadoIngesta(copia, almacen).Leer());
        foreach (var fila in Filas(copia, "SELECT sha256 FROM recurso"))
            Assert.True(almacen.Leer((string)fila[0]!).EsExito);

        Assert.Equal(new PantallaDeInicio.Ficha(_proceso), new PantallaInicial(copia).Ejecutar());
        var ficha = new AbrirFicha(copia).Ejecutar(_proceso);
        var fila0 = ficha.Vistas.SelectMany(v => v.Facetas).SelectMany(f => f.Filas).Single(f => f.IdValor == _valor);
        Assert.Equal(new AfirmacionVigente(Clasificacion.Tipico, new Fuente.Atlas()), fila0.Afirmacion);
        Assert.Equal("Término", fila0.TerminoEspanol);
        Assert.True(ficha.EnAcervo);
        Assert.Equal(["INV-001"], new ListarObras(copia).Ejecutar().Select(o => o.Identificador));
    }

    [Fact]
    [Trait("AC", "AC-44")]
    public async Task Ninguna_fila_guarda_una_ruta_absoluta()
    {
        await Preparar();
        var rutaAbsoluta = new Regex(@"^([A-Za-z]:[\\/]|\\\\|/)");

        foreach (var tabla in Filas(_entorno.Base, "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%'"))
        foreach (var fila in Filas(_entorno.Base, $"SELECT * FROM {tabla[0]}"))
        foreach (var texto in fila.OfType<string>())
        {
            Assert.DoesNotContain(RutaDatos, texto, StringComparison.OrdinalIgnoreCase);
            Assert.False(rutaAbsoluta.IsMatch(texto), $"{tabla[0]} guarda una ruta absoluta: {texto}");
        }
    }

    [Fact]
    [Trait("AC", "AC-45")]
    public async Task Copiar_un_respaldo_encima_vuelve_a_los_datos_del_respaldo()
    {
        await Preparar();
        _entorno.Base.Dispose();
        var respaldo = Path.Combine(_otra.Ruta, "respaldo");
        CopiarCarpeta(RutaDatos, respaldo);

        _entorno.Reabrir();
        var baseDeDatos = _entorno.Base;
        Assert.True(new RetirarAfirmacion(baseDeDatos).Ejecutar(_proceso, _valor).EsExito);
        Assert.True(new GuardarTermino(baseDeDatos).Ejecutar(_valor, "Cambiado").EsExito);
        Assert.True(new MarcarAcervo(baseDeDatos).Ejecutar(_proceso, presente: false).EsExito);
        var otra = new GuardarObra(baseDeDatos).Ejecutar(new ObraEditada(null, "INV-002", _proceso, [_valor]));
        Assert.True(otra.EsExito);
        baseDeDatos.Dispose();

        // El restaurador copia el respaldo encima, reemplazando los archivos que haya.
        CopiarCarpeta(respaldo, RutaDatos);

        _entorno.Reabrir();
        var ficha = new AbrirFicha(_entorno.Base).Ejecutar(_proceso);
        var fila = ficha.Vistas.SelectMany(v => v.Facetas).SelectMany(f => f.Filas).Single(f => f.IdValor == _valor);
        Assert.Equal(new AfirmacionVigente(Clasificacion.Tipico, new Fuente.Atlas()), fila.Afirmacion);
        Assert.Equal("Término", fila.TerminoEspanol);
        Assert.True(ficha.EnAcervo);
        Assert.Equal(["INV-001"], new ListarObras(_entorno.Base).Ejecutar().Select(o => o.Identificador));
    }

    private static void CopiarCarpeta(string origen, string destino)
    {
        Directory.CreateDirectory(destino);
        foreach (var archivo in Directory.EnumerateFiles(origen))
            File.Copy(archivo, Path.Combine(destino, Path.GetFileName(archivo)), overwrite: true);
        foreach (var carpeta in Directory.EnumerateDirectories(origen))
            CopiarCarpeta(carpeta, Path.Combine(destino, Path.GetFileName(carpeta)));
    }

    private static List<object?[]> Filas(BaseDeDatos baseDeDatos, string sql) => baseDeDatos.Leer(c =>
    {
        using var comando = c.CreateCommand();
        comando.CommandText = sql;
        using var lector = comando.ExecuteReader();
        var filas = new List<object?[]>();
        while (lector.Read())
        {
            var valores = new object?[lector.FieldCount];
            for (var i = 0; i < valores.Length; i++)
                valores[i] = lector.IsDBNull(i) ? null : lector.GetValue(i);
            filas.Add(valores);
        }

        return filas;
    });
}

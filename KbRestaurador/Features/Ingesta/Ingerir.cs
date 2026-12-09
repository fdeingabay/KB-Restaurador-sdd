using System.IO;
using KbRestaurador.Dominio;
using KbRestaurador.Externos.Atlas;
using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Ingesta;

/// <summary>
/// Descarga los recursos del Atlas, los guarda con su hash y carga la instantánea (FR-001 a FR-010;
/// research R-03 a R-06).
/// </summary>
/// <remarks>
/// Pedidos de a uno, con 1 s de espera (en el <see cref="TimeProvider"/>) antes de cada uno:
/// <c>filters</c>, el catálogo y una búsqueda por valor en el orden de <c>filters</c>, incluido
/// <c>Unknown</c>. Cada respuesta se valida y se guarda (archivo y fila de <c>recurso</c>) antes del
/// pedido siguiente; con los 37 guardados se carga la instantánea en una transacción.
/// Un corte conserva lo guardado; un contenido que no cierra descarta todo.
/// </remarks>
public sealed class Ingerir
{
    private const int IdInstantanea = 1;
    private static readonly TimeSpan EsperaEntrePedidos = TimeSpan.FromSeconds(1);

    private readonly BaseDeDatos _base;
    private readonly AlmacenRecursos _almacen;
    private readonly ClienteAtlas _cliente;
    private readonly TimeProvider _reloj;

    public Ingerir(BaseDeDatos baseDeDatos, AlmacenRecursos almacen, ClienteAtlas cliente, TimeProvider reloj)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        ArgumentNullException.ThrowIfNull(almacen);
        ArgumentNullException.ThrowIfNull(cliente);
        ArgumentNullException.ThrowIfNull(reloj);
        _base = baseDeDatos;
        _almacen = almacen;
        _cliente = cliente;
        _reloj = reloj;
    }

    /// <exception cref="InvalidOperationException">La instantánea ya está completa (AC-57).</exception>
    public async Task<FinDeIngesta> Ejecutar(IProgress<ProgresoIngesta>? progreso, CancellationToken ct)
    {
        var estado = new EstadoIngesta(_base, _almacen).Leer();
        if (estado is EstadoDeIngesta.Completa)
            throw new InvalidOperationException("La instantánea ya está completa: no se vuelve a descargar el Atlas.");

        try
        {
            // Hasta US5 (T099), una ingesta cortada no se reanuda: se descarta y se empieza de cero.
            if (estado is EstadoDeIngesta.EnCurso)
                Descartar();

            Iniciar();
            var descarga = await Descargar(progreso, ct);
            Exigir(CargaInstantanea.Cargar(_base, descarga, _reloj.GetUtcNow()));
            return new FinDeIngesta.Completa();
        }
        catch (CorteException ex)
        {
            return new FinDeIngesta.Cortada(
                $"Se cortó la descarga: {EnMinuscula(SinPuntoFinal(ex.Motivo))}. Podés volver a iniciarla cuando quieras.");
        }
        catch (NoCierraException ex)
        {
            Descartar(silencioso: true);
            return new FinDeIngesta.Interrumpida($"La descarga se interrumpió: {ex.Detalle} Se descartó lo descargado.");
        }
    }

    private async Task<DescargaCompleta> Descargar(IProgress<ProgresoIngesta>? progreso, CancellationToken ct)
    {
        var orden = 0;

        var urlFilters = ClienteAtlas.UrlFilters;
        var bytesFilters = await Pedir(urlFilters, _cliente.Filters, ct);
        var facetas = Interpretar(LectorAtlas.LeerFilters(urlFilters, bytesFilters));
        Validar(ValidacionConsistencia.ValidarFilters(facetas));
        var recursoFilters = Guardar(urlFilters, bytesFilters, orden++);
        var valores = facetas.SelectMany(f => f.Valores).ToList();
        var total = 2 + valores.Count;
        progreso?.Report(new ProgresoIngesta(orden, total));

        var urlCatalogo = ClienteAtlas.UrlCatalogo;
        var bytesCatalogo = await Pedir(urlCatalogo, _cliente.SectionsWithRelations, ct);
        var catalogo = Interpretar(LectorAtlas.LeerCatalogo(urlCatalogo, bytesCatalogo));
        Validar(ValidacionConsistencia.ValidarCatalogo(catalogo));
        var recursoCatalogo = Guardar(urlCatalogo, bytesCatalogo, orden++);
        progreso?.Report(new ProgresoIngesta(orden, total));

        var indice = ValidacionConsistencia.Indexar(catalogo);
        var busquedas = new List<BusquedaDescargada>(valores.Count);
        foreach (var valor in valores)
        {
            var url = ClienteAtlas.UrlBusqueda(valor.Id);
            var bytes = await Pedir(url, c => _cliente.ProcessSearch(valor.Id, c), ct);
            var busqueda = Interpretar(LectorAtlas.LeerBusqueda(url, bytes));
            Validar(ValidacionConsistencia.ValidarBusqueda(valor.Id, busqueda, indice));
            var recurso = Guardar(url, bytes, orden++);
            var especimenes = busqueda.SelectMany(s => s.Tipos).SelectMany(t => t.Procesos)
                .SelectMany(p => p.Especimenes).Select(e => e.Id).ToList();
            busquedas.Add(new BusquedaDescargada(valor.Id, recurso, especimenes));
            progreso?.Report(new ProgresoIngesta(orden, total));
        }

        return new DescargaCompleta(facetas, recursoFilters, catalogo, recursoCatalogo, busquedas);
    }

    /// <summary>Espera 1 s y hace el pedido; devuelve los bytes o sale con un corte o un "no cierra".</summary>
    private async Task<byte[]> Pedir(string url, Func<CancellationToken, Task<RespuestaAtlas>> pedido, CancellationToken ct)
    {
        try
        {
            await Task.Delay(EsperaEntrePedidos, _reloj, ct);
        }
        catch (OperationCanceledException)
        {
            throw new CorteException("se canceló la descarga");
        }

        return await pedido(ct) switch
        {
            RespuestaAtlas.Bytes bytes => bytes.Contenido,
            RespuestaAtlas.Corte corte => throw new CorteException(corte.Motivo),
            RespuestaAtlas.Inexistente => throw new NoCierraException($"el Atlas no tiene el recurso {url} (no existe)."),
            RespuestaAtlas.DemasiadoGrande => throw new NoCierraException(
                $"el recurso {url} del Atlas supera el límite de {ClienteAtlas.TamanoMaximo / (1024 * 1024)} MiB."),
            var otra => throw new InvalidOperationException($"Respuesta desconocida del Atlas: {otra}"),
        };
    }

    private static T Interpretar<T>(LecturaAtlas<T> lectura) =>
        lectura.EsValida
            ? lectura.Valor!
            : throw new NoCierraException(
                $"el Atlas respondió con un formato que esta versión no reconoce en {lectura.Falla!.Url} " +
                $"(en {lectura.Falla.RutaJson} se esperaba {lectura.Falla.Esperado}).");

    private static void Validar(string? detalle)
    {
        if (detalle is not null)
            throw new NoCierraException(detalle);
    }

    /// <summary>Guarda el archivo y después, en su transacción, la fila de <c>recurso</c> (FR-004).</summary>
    private long Guardar(string url, byte[] bytes, int orden)
    {
        var archivo = _almacen.Guardar(bytes);
        if (!archivo.EsExito)
            throw new CorteException(archivo.Mensaje!);

        long id = 0;
        Exigir(_base.Guardar((c, t) =>
        {
            using var comando = c.CreateCommand();
            comando.Transaction = t;
            comando.CommandText = """
                INSERT INTO recurso (instantanea_id, url, sha256, tamano, descargado_en, orden)
                VALUES ($inst, $url, $sha, $tamano, $fecha, $orden)
                RETURNING id
                """;
            comando.Parameters.AddWithValue("$inst", IdInstantanea);
            comando.Parameters.AddWithValue("$url", url);
            comando.Parameters.AddWithValue("$sha", archivo.Valor!.Sha256);
            comando.Parameters.AddWithValue("$tamano", archivo.Valor.Tamano);
            comando.Parameters.AddWithValue("$fecha", _reloj.GetUtcNow().ToString("O"));
            comando.Parameters.AddWithValue("$orden", orden);
            id = (long)comando.ExecuteScalar()!;
        }));
        return id;
    }

    private void Iniciar() =>
        Exigir(_base.Guardar((c, t) =>
        {
            using var comando = c.CreateCommand();
            comando.Transaction = t;
            comando.CommandText = "INSERT INTO instantanea (id, estado, iniciada_en) VALUES ($id, 'en_curso', $fecha)";
            comando.Parameters.AddWithValue("$id", IdInstantanea);
            comando.Parameters.AddWithValue("$fecha", _reloj.GetUtcNow().ToString("O"));
            comando.ExecuteNonQuery();
        }));

    /// <summary>
    /// Borra las filas de <c>recurso</c>, la instantánea en curso y los archivos de <c>recursos/</c>.
    /// Como la carga es una sola transacción, una instantánea en curso no tiene datos importados.
    /// </summary>
    private void Descartar(bool silencioso = false)
    {
        var resultado = _base.Guardar((c, t) =>
        {
            using var comando = c.CreateCommand();
            comando.Transaction = t;
            comando.CommandText = "DELETE FROM recurso; DELETE FROM instantanea WHERE estado = 'en_curso';";
            comando.ExecuteNonQuery();
        });

        try
        {
            if (resultado.EsExito)
                _almacen.BorrarTodo();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Los archivos que queden no tienen fila: no cuentan y se borran en el próximo intento.
        }

        if (!resultado.EsExito && !silencioso)
            throw new CorteException(resultado.Mensaje!);
    }

    private static void Exigir(Resultado resultado)
    {
        if (!resultado.EsExito)
            throw new CorteException(resultado.Mensaje!);
    }

    private static string SinPuntoFinal(string texto) => texto.TrimEnd().TrimEnd('.');

    private static string EnMinuscula(string texto) =>
        texto.Length == 0 ? texto : char.ToLowerInvariant(texto[0]) + texto[1..];

    /// <summary>Se detiene conservando lo guardado (FR-007a, FR-037).</summary>
    private sealed class CorteException(string motivo) : Exception(motivo)
    {
        public string Motivo { get; } = motivo;
    }

    /// <summary>El contenido no cierra: se descarta todo (FR-007).</summary>
    private sealed class NoCierraException(string detalle) : Exception(detalle)
    {
        public string Detalle { get; } = detalle;
    }
}

using System.IO;
using System.Net;
using System.Net.Http;
using Microsoft.Extensions.Time.Testing;

namespace KbRestaurador.Tests.Soporte;

/// <summary>
/// Atlas falso para los tests (research R-04): sirve archivos de fixtures por URL, registra cada
/// pedido con su hora del <see cref="FakeTimeProvider"/>, detecta pedidos simultáneos y permite
/// configurar fallas por URL. Nunca usa la red.
/// </summary>
/// <remarks>
/// Una URL sin archivo ni falla configurada responde 404, que la ingesta trata como "recurso
/// inexistente": así un fixture incompleto se nota en vez de pasar en silencio.
/// </remarks>
public sealed class HandlerAtlasFalso : HttpMessageHandler
{
    public const string UrlBase = "https://www.rit.edu/ipi/graphicsatlas/api/images/";
    public const string UrlFilters = UrlBase + "filters";
    public const string UrlCatalogo = UrlBase + "sections/with-relations";

    public static string UrlBusqueda(int idValor) => $"{UrlBase}process-search?items={idValor}";

    private readonly FakeTimeProvider _reloj;
    private readonly Dictionary<string, string> _archivos = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Falla> _fallas = new(StringComparer.Ordinal);
    private readonly List<PedidoRegistrado> _pedidos = [];
    private readonly Lock _candado = new();
    private int _enCurso;
    private CuerpoGrande? _cuerpoGrande;

    public HandlerAtlasFalso(FakeTimeProvider reloj) => _reloj = reloj;

    /// <summary>Pedidos recibidos, en orden de llegada.</summary>
    public IReadOnlyList<PedidoRegistrado> Pedidos
    {
        get
        {
            lock (_candado)
                return [.. _pedidos];
        }
    }

    /// <summary>Si en algún momento hubo dos pedidos en curso a la vez.</summary>
    public bool HuboPedidosSimultaneos { get; private set; }

    /// <summary>Bytes del cuerpo grande que el cliente llegó a leer.</summary>
    public long BytesLeidosDelCuerpoGrande => _cuerpoGrande?.Leidos ?? 0;

    /// <summary>
    /// Sirve los archivos de una carpeta: según su <c>manifiesto.tsv</c> si lo tiene, o por nombre
    /// (<c>filters.json</c>, <c>sections-with-relations.json</c>, <c>process-search-&lt;id&gt;.json</c>).
    /// Llamarlo con otra carpeta después reemplaza solo los archivos que esa carpeta trae.
    /// </summary>
    public HandlerAtlasFalso ServirCarpeta(string carpeta)
    {
        var manifiesto = Path.Combine(carpeta, "manifiesto.tsv");
        if (File.Exists(manifiesto))
        {
            foreach (var linea in File.ReadLines(manifiesto).Skip(1).Where(l => l.Length > 0))
            {
                var columnas = linea.Split('\t');
                Servir(columnas[0], Path.Combine(carpeta, columnas[1]));
            }

            return this;
        }

        foreach (var archivo in Directory.EnumerateFiles(carpeta, "*.json"))
        {
            var nombre = Path.GetFileNameWithoutExtension(archivo);
            if (nombre == "filters")
                Servir(UrlFilters, archivo);
            else if (nombre == "sections-with-relations")
                Servir(UrlCatalogo, archivo);
            else if (nombre.StartsWith("process-search-", StringComparison.Ordinal))
                Servir(UrlBusqueda(int.Parse(nombre["process-search-".Length..])), archivo);
        }

        return this;
    }

    public HandlerAtlasFalso Servir(string url, string archivo)
    {
        _archivos[url] = archivo;
        return this;
    }

    /// <summary>Responde con ese código, sin cuerpo (con <c>Location</c> si se indica).</summary>
    public HandlerAtlasFalso ResponderCodigo(string url, HttpStatusCode codigo, string? location = null) =>
        Configurar(url, new Falla.Codigo(codigo, location));

    /// <summary>Lanza <see cref="HttpRequestException"/>, como una falla de red.</summary>
    public HandlerAtlasFalso FallarRed(string url) => Configurar(url, new Falla.Red());

    /// <summary>Espera <paramref name="demora"/> (en el reloj falso) antes de responder normalmente.</summary>
    public HandlerAtlasFalso Demorar(string url, TimeSpan demora) => Configurar(url, new Falla.Demora(demora));

    /// <summary>Responde 200 con un cuerpo de <paramref name="bytes"/> bytes, como flujo y sin longitud declarada.</summary>
    public HandlerAtlasFalso ServirCuerpoGrande(string url, long bytes) => Configurar(url, new Falla.Grande(bytes));

    /// <summary>Quita todas las fallas configuradas; los archivos servidos quedan.</summary>
    public HandlerAtlasFalso QuitarFallas()
    {
        _fallas.Clear();
        return this;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken ct)
    {
        var url = pedido.RequestUri!.AbsoluteUri;
        lock (_candado)
        {
            _pedidos.Add(new PedidoRegistrado(_reloj.GetUtcNow(), url));
            if (++_enCurso > 1)
                HuboPedidosSimultaneos = true;
        }

        try
        {
            switch (_fallas.GetValueOrDefault(url))
            {
                case Falla.Codigo(var codigo, var location):
                    var respuesta = new HttpResponseMessage(codigo) { Content = new ByteArrayContent([]) };
                    if (location is not null)
                        respuesta.Headers.Location = new Uri(location);
                    return respuesta;
                case Falla.Red:
                    throw new HttpRequestException("Falla de red simulada.");
                case Falla.Demora(var demora):
                    await Task.Delay(demora, _reloj, ct);
                    break;
                case Falla.Grande(var bytes):
                    _cuerpoGrande = new CuerpoGrande(bytes);
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(_cuerpoGrande) };
            }

            if (!_archivos.TryGetValue(url, out var archivo))
                return new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new ByteArrayContent([]) };

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(await File.ReadAllBytesAsync(archivo, ct)),
            };
        }
        finally
        {
            lock (_candado)
                _enCurso--;
        }
    }

    private HandlerAtlasFalso Configurar(string url, Falla falla)
    {
        _fallas[url] = falla;
        return this;
    }

    private abstract record Falla
    {
        public sealed record Codigo(HttpStatusCode Valor, string? Location) : Falla;

        public sealed record Red : Falla;

        public sealed record Demora(TimeSpan Valor) : Falla;

        public sealed record Grande(long Bytes) : Falla;
    }

    /// <summary>Flujo de solo lectura, sin longitud conocida, que genera bytes a pedido y cuenta los leídos.</summary>
    private sealed class CuerpoGrande(long total) : Stream
    {
        public long Leidos { get; private set; }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            var n = (int)Math.Min(count, total - Leidos);
            Array.Fill(buffer, (byte)' ', offset, n);
            Leidos += n;
            return n;
        }

        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}

/// <summary>Un pedido recibido por <see cref="HandlerAtlasFalso"/>.</summary>
public sealed record PedidoRegistrado(DateTimeOffset Hora, string Url);

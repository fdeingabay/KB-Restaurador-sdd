using System.IO;
using System.Security.Cryptography;
using System.Text;
using KbRestaurador.Infrastructure;
using KbRestaurador.Tests.Soporte;

namespace KbRestaurador.Tests.Infrastructure;

/// <summary>
/// Almacén de recursos crudos nombrados por su SHA-256 (research R-05; FR-004).
/// </summary>
public sealed class AlmacenRecursosTests : IDisposable
{
    private readonly CarpetaTemporal _temporal = new();
    private readonly string _recursos;
    private readonly AlmacenRecursos _almacen;

    public AlmacenRecursosTests()
    {
        _recursos = Path.Combine(_temporal.Ruta, "recursos");
        Directory.CreateDirectory(_recursos);
        _almacen = new AlmacenRecursos(_recursos);
    }

    public void Dispose() => _temporal.Dispose();

    private static readonly byte[] ContenidoA = Encoding.UTF8.GetBytes("""{"filters":[1,2,3]}""");
    private static readonly byte[] ContenidoB = Encoding.UTF8.GetBytes("[]");

    private static string Sha256(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    private string[] Archivos() =>
        Directory.EnumerateFileSystemEntries(_recursos).Select(Path.GetFileName).Order().ToArray()!;

    [Fact]
    public void Guardar_deja_el_archivo_nombrado_por_su_hash_y_devuelve_hash_y_tamano()
    {
        var resultado = _almacen.Guardar(ContenidoA);

        Assert.True(resultado.EsExito, resultado.Mensaje);
        var hash = Sha256(ContenidoA);
        Assert.Equal(hash, resultado.Valor!.Sha256);
        Assert.Equal(ContenidoA.LongLength, resultado.Valor.Tamano);
        Assert.Equal(ContenidoA, File.ReadAllBytes(Path.Combine(_recursos, $"{hash}.json")));
    }

    [Fact]
    public void El_hash_tiene_64_hex_en_minusculas()
    {
        var resultado = _almacen.Guardar(ContenidoA);

        Assert.Matches("^[0-9a-f]{64}$", resultado.Valor!.Sha256);
    }

    [Fact]
    public void Guardar_no_deja_temporales()
    {
        _almacen.Guardar(ContenidoA);

        Assert.Equal([$"{Sha256(ContenidoA)}.json"], Archivos());
    }

    [Fact]
    public void Dos_contenidos_identicos_comparten_archivo()
    {
        var primero = _almacen.Guardar(ContenidoB);
        var segundo = _almacen.Guardar(ContenidoB);

        Assert.True(primero.EsExito, primero.Mensaje);
        Assert.True(segundo.EsExito, segundo.Mensaje);
        Assert.Equal(primero.Valor!.Sha256, segundo.Valor!.Sha256);
        Assert.Equal([$"{Sha256(ContenidoB)}.json"], Archivos());
    }

    [Fact]
    public void Limpiar_borra_los_temporales_y_los_archivos_sin_fila()
    {
        var conFila = _almacen.Guardar(ContenidoA).Valor!.Sha256;
        var sinFila = _almacen.Guardar(ContenidoB).Valor!.Sha256;
        File.WriteAllText(Path.Combine(_recursos, $"{Sha256([1, 2, 3])}.json.tmp"), "a medio guardar");
        File.WriteAllText(Path.Combine(_recursos, "otro.tmp"), "a medio guardar");

        _almacen.Limpiar([conFila]);

        Assert.Equal([$"{conFila}.json"], Archivos());
        Assert.False(File.Exists(Path.Combine(_recursos, $"{sinFila}.json")));
    }

    [Fact]
    public void Limpiar_sin_hashes_con_fila_borra_todos_los_recursos()
    {
        _almacen.Guardar(ContenidoA);
        _almacen.Guardar(ContenidoB);

        _almacen.Limpiar([]);

        Assert.Empty(Archivos());
    }

    [Fact]
    public void BorrarTodo_vacia_recursos()
    {
        _almacen.Guardar(ContenidoA);
        _almacen.Guardar(ContenidoB);
        File.WriteAllText(Path.Combine(_recursos, "x.json.tmp"), "a medio guardar");

        _almacen.BorrarTodo();

        Assert.True(Directory.Exists(_recursos));
        Assert.Empty(Archivos());
    }
}

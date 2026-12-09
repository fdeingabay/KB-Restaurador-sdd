using System.IO;
using System.Text.Json;
using KbRestaurador.Externos.Atlas;
using KbRestaurador.Features.Ingesta;
using KbRestaurador.Infrastructure;
using Microsoft.Extensions.Time.Testing;

namespace KbRestaurador.Tests.Soporte;

/// <summary>
/// Todo lo que una ingesta necesita sobre SQLite y disco reales, con el Atlas falso y el reloj
/// falso: carpeta temporal con <c>recursos/</c>, base, almacén, cliente e <see cref="Ingerir"/>.
/// </summary>
public sealed class EntornoIngesta : IDisposable
{
    public static readonly DateTimeOffset Inicio = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly CarpetaTemporal _temporal = new();
    private readonly ClienteAtlas _cliente;

    public EntornoIngesta()
    {
        RutaRecursos = Path.Combine(_temporal.Ruta, "recursos");
        Directory.CreateDirectory(RutaRecursos);
        Reloj = new FakeTimeProvider(Inicio);
        Atlas = new HandlerAtlasFalso(Reloj);
        _cliente = new ClienteAtlas(Atlas, Reloj);
        Almacen = new AlmacenRecursos(RutaRecursos);
        try
        {
            Base = new BaseDeDatos(_temporal.Ruta);
        }
        catch
        {
            _cliente.Dispose();
            _temporal.Dispose();
            throw;
        }

        Ingerir = new Ingerir(Base, Almacen, _cliente, Reloj);
        Estado = new EstadoIngesta(Base, Almacen);
    }

    public FakeTimeProvider Reloj { get; }
    public HandlerAtlasFalso Atlas { get; }
    public BaseDeDatos Base { get; private set; }
    public AlmacenRecursos Almacen { get; private set; }
    public Ingerir Ingerir { get; private set; }
    public EstadoIngesta Estado { get; private set; }

    /// <summary>
    /// Cierra la base y vuelve a abrir base y carpeta de recursos desde el disco, como al reabrir la
    /// app; el Atlas falso y el reloj siguen siendo los mismos.
    /// </summary>
    public void Reabrir()
    {
        Base.Dispose();
        Base = new BaseDeDatos(_temporal.Ruta);
        Almacen = new AlmacenRecursos(RutaRecursos);
        Ingerir = new Ingerir(Base, Almacen, _cliente, Reloj);
        Estado = new EstadoIngesta(Base, Almacen);
    }
    public string RutaRecursos { get; }

    public static string Reales => Path.Combine(AppContext.BaseDirectory, "Fixtures", "Atlas", "Reales");

    public static string Sintetico(string variante) =>
        Path.Combine(AppContext.BaseDirectory, "Fixtures", "Atlas", "Sinteticos", variante);

    public EntornoIngesta ServirReales()
    {
        Atlas.ServirCarpeta(Reales);
        return this;
    }

    /// <summary>Sirve el Atlas mínimo sintético con las variantes superpuestas, en orden.</summary>
    public EntornoIngesta ServirSintetico(params string[] variantes)
    {
        Atlas.ServirCarpeta(Sintetico("Minimo"));
        foreach (var variante in variantes)
            Atlas.ServirCarpeta(Sintetico(variante));
        return this;
    }

    /// <summary>Corre la ingesta avanzando el reloj falso hasta que termina.</summary>
    public Task<FinDeIngesta> Ejecutar(CancellationToken? ct = null) =>
        Reloj.AvanzarHasta(Ingerir.Ejecutar(null, ct ?? TestContext.Current.CancellationToken));

    /// <summary>Como <see cref="Ejecutar(CancellationToken?)"/>, registrando cada progreso informado.</summary>
    public async Task<(FinDeIngesta Fin, List<ProgresoIngesta> Progresos)> EjecutarConProgreso()
    {
        var registro = new RegistroDeProgreso();
        var fin = await Reloj.AvanzarHasta(Ingerir.Ejecutar(registro, TestContext.Current.CancellationToken));
        return (fin, registro.Progresos);
    }

    /// <summary>Registra los progresos en el momento en que se informan (sin contexto de sincronización).</summary>
    private sealed class RegistroDeProgreso : IProgress<ProgresoIngesta>
    {
        public List<ProgresoIngesta> Progresos { get; } = [];

        public void Report(ProgresoIngesta value) => Progresos.Add(value);
    }

    // ---- Consultas ----

    public long Contar(string sql) => Base.Leer(c =>
    {
        using var comando = c.CreateCommand();
        comando.CommandText = sql;
        return (long)comando.ExecuteScalar()!;
    });

    public List<object?[]> Filas(string sql) => Base.Leer(c =>
    {
        using var comando = c.CreateCommand();
        comando.CommandText = sql;
        using var lector = comando.ExecuteReader();
        var filas = new List<object?[]>();
        while (lector.Read())
        {
            var fila = new object?[lector.FieldCount];
            for (var i = 0; i < fila.Length; i++)
                fila[i] = lector.IsDBNull(i) ? null : lector.GetValue(i);
            filas.Add(fila);
        }

        return filas;
    });

    public string[] ArchivosEnRecursos() =>
        Directory.EnumerateFiles(RutaRecursos).Select(Path.GetFileName).Order().ToArray()!;

    public void Dispose()
    {
        Base.Dispose();
        _cliente.Dispose();
        _temporal.Dispose();
    }

    // ---- Lectura independiente de los fixtures (sin LectorAtlas) ----

    /// <summary>Facetas de un <c>filters.json</c>: (id, nombre, valores (id, nombre)) en orden.</summary>
    public static List<(int Id, string Nombre, List<(int Id, string Nombre)> Valores)> FacetasDe(string archivo)
    {
        using var documento = JsonDocument.Parse(File.ReadAllBytes(archivo));
        return documento.RootElement.EnumerateArray()
            .SelectMany(s => s.GetProperty("types").EnumerateArray())
            .Select(t => (t.GetProperty("id").GetInt32(), t.GetProperty("name").GetString()!,
                t.GetProperty("items").EnumerateArray()
                    .Select(i => (i.GetProperty("id").GetInt32(), i.GetProperty("name").GetString()!)).ToList()))
            .ToList();
    }

    /// <summary>Especímenes de un catálogo o búsqueda: (sección, tipo, proceso, espécimen) con ids y nombres.</summary>
    public static List<FilaArbol> ArbolDe(string archivo)
    {
        using var documento = JsonDocument.Parse(File.ReadAllBytes(archivo));
        var filas = new List<FilaArbol>();
        foreach (var s in documento.RootElement.EnumerateArray())
        foreach (var t in s.GetProperty("image_types").EnumerateArray())
        foreach (var p in t.GetProperty("images").EnumerateArray())
        {
            var especimenes = p.GetProperty("subtypes").EnumerateArray().ToList();
            if (especimenes.Count == 0)
                filas.Add(new FilaArbol(Id(s), Nombre(s), Id(t), Nombre(t), Id(p), Nombre(p), null, null));
            foreach (var e in especimenes)
                filas.Add(new FilaArbol(Id(s), Nombre(s), Id(t), Nombre(t), Id(p), Nombre(p), Id(e), Nombre(e)));
        }

        return filas;

        static int Id(JsonElement e) => e.GetProperty("id").GetInt32();
        static string Nombre(JsonElement e) => e.GetProperty("name").GetString()!;
    }

    public sealed record FilaArbol(
        int Seccion, string NombreSeccion, int Tipo, string NombreTipo, int Proceso, string NombreProceso,
        int? Especimen, string? NombreEspecimen);
}

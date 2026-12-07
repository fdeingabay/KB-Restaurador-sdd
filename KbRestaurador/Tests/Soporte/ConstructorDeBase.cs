using System.Text.RegularExpressions;
using KbRestaurador.Dominio;
using KbRestaurador.Infrastructure;
using Microsoft.Data.Sqlite;

namespace KbRestaurador.Tests.Soporte;

/// <summary>
/// Arma por SQL, sobre una <see cref="BaseDeDatos"/> real en una <see cref="CarpetaTemporal"/>, una
/// instantánea <c>completa</c> con datos importados, para que US2 a US4 no dependan de la ingesta.
/// </summary>
/// <remarks>
/// Siempre carga la instantánea, los recursos <c>filters</c> y catálogo, y las 9 facetas de
/// <see cref="TablaDeFacetas"/>. Lo demás se agrega con los métodos <c>Con…</c>, en el orden de las
/// llamadas: ese orden es el <c>orden</c> que queda guardado. Cada valor trae su recurso de búsqueda.
/// </remarks>
public sealed partial class ConstructorDeBase : IDisposable
{
    public const int IdInstantanea = 1;
    public const int IdRecursoFilters = 1;
    public const int IdRecursoCatalogo = 2;

    private const string UrlBase = "https://www.rit.edu/ipi/graphicsatlas/api/images/";

    private readonly CarpetaTemporal _temporal = new();
    private readonly List<Action<SqliteConnection, SqliteTransaction>> _pendientes = [];

    private readonly Dictionary<int, int> _ordenValorPorFaceta = [];
    private readonly Dictionary<int, int> _recursoPorValor = [];
    private readonly Dictionary<string, int> _secciones = [];
    private readonly Dictionary<(int Seccion, string Tipo), int> _tipos = [];
    private int _siguienteRecurso = IdRecursoCatalogo + 1;
    private int _ordenProceso;
    private int _ordenEspecimen;
    private bool _baseCargada;

    public ConstructorDeBase()
    {
        try
        {
            Base = new BaseDeDatos(_temporal.Ruta);
        }
        catch
        {
            _temporal.Dispose();
            throw;
        }
    }

    /// <summary>La base abierta; cambia con <see cref="Reabrir"/>.</summary>
    public BaseDeDatos Base { get; private set; }

    /// <summary>Carpeta donde vive <c>kb.sqlite</c>.</summary>
    public string RutaDatos => _temporal.Ruta;

    /// <summary>Recurso de búsqueda (<c>process-search?items=&lt;id&gt;</c>) de un valor agregado.</summary>
    public int RecursoDeBusqueda(int idValor) => _recursoPorValor[idValor];

    /// <summary>Agrega un valor a una faceta de la tabla, con su recurso de búsqueda.</summary>
    public ConstructorDeBase ConValor(int idFaceta, int idValor, string nombre)
    {
        if (TablaDeFacetas.Facetas.All(f => f.IdFaceta != idFaceta))
            throw new ArgumentException($"La faceta {idFaceta} no está en la tabla de FR-014.", nameof(idFaceta));

        var orden = _ordenValorPorFaceta.GetValueOrDefault(idFaceta);
        _ordenValorPorFaceta[idFaceta] = orden + 1;
        var recurso = _siguienteRecurso++;
        _recursoPorValor[idValor] = recurso;

        _pendientes.Add((c, t) =>
        {
            Ejecutar(c, t,
                "INSERT INTO recurso (id, instantanea_id, url, sha256, tamano, descargado_en, orden) " +
                "VALUES ($id, $inst, $url, $sha, 2, '2026-01-01T00:00:00Z', $orden)",
                ("$id", recurso), ("$inst", IdInstantanea), ("$url", $"{UrlBase}process-search?items={idValor}"),
                ("$sha", HashFicticio(recurso)), ("$orden", recurso - 1));
            Ejecutar(c, t,
                "INSERT INTO valor (id, faceta_id, instantanea_id, recurso_id, nombre, orden) " +
                "VALUES ($id, $faceta, $inst, $rec, $nombre, $orden)",
                ("$id", idValor), ("$faceta", idFaceta), ("$inst", IdInstantanea), ("$rec", IdRecursoFilters),
                ("$nombre", nombre), ("$orden", orden));
        });
        return this;
    }

    /// <summary>Agrega <c>Unknown</c> a una faceta: queda importado pero fuera del vocabulario (FR-011).</summary>
    public ConstructorDeBase ConUnknown(int idFaceta, int idValor) => ConValor(idFaceta, idValor, "Unknown");

    /// <summary>Agrega un proceso (sin especímenes: M = 0 hasta que se le agreguen).</summary>
    public ConstructorDeBase ConProceso(int idProceso, string nombre, string seccion = "Sección", string tipo = "Tipo")
    {
        var idSeccion = Seccion(seccion);
        var idTipo = Tipo(idSeccion, tipo);
        var orden = _ordenProceso++;

        _pendientes.Add((c, t) => Ejecutar(c, t,
            "INSERT INTO proceso (id, tipo_id, instantanea_id, recurso_id, nombre, orden) " +
            "VALUES ($id, $tipo, $inst, $rec, $nombre, $orden)",
            ("$id", idProceso), ("$tipo", idTipo), ("$inst", IdInstantanea), ("$rec", IdRecursoCatalogo),
            ("$nombre", nombre), ("$orden", orden)));
        return this;
    }

    /// <summary>Agrega un espécimen de un proceso y sus entradas en la matriz.</summary>
    public ConstructorDeBase ConEspecimen(int idEspecimen, int idProceso, string nombre, params int[] valores)
    {
        var orden = _ordenEspecimen++;
        var recursos = valores.Select(v => (Valor: v, Recurso: _recursoPorValor[v])).ToArray();

        _pendientes.Add((c, t) =>
        {
            Ejecutar(c, t,
                "INSERT INTO especimen (id, proceso_id, instantanea_id, recurso_id, nombre, orden) " +
                "VALUES ($id, $proceso, $inst, $rec, $nombre, $orden)",
                ("$id", idEspecimen), ("$proceso", idProceso), ("$inst", IdInstantanea),
                ("$rec", IdRecursoCatalogo), ("$nombre", nombre), ("$orden", orden));
            foreach (var (valor, recurso) in recursos)
                Ejecutar(c, t,
                    "INSERT INTO matriz (valor_id, especimen_id, instantanea_id, recurso_id) " +
                    "VALUES ($valor, $esp, $inst, $rec)",
                    ("$valor", valor), ("$esp", idEspecimen), ("$inst", IdInstantanea), ("$rec", recurso));
        });
        return this;
    }

    /// <summary>
    /// Datos de ejemplo: dos valores por faceta (ids <c>idFaceta * 100 + 1</c> y <c>+ 2</c>), tres
    /// procesos en dos secciones y cuatro especímenes; el proceso <see cref="Ejemplo.ProcesoSinEspecimenes"/>
    /// tiene M = 0. Con <paramref name="conUnknown"/>, agrega <c>Unknown</c> en Soporte
    /// (<see cref="Ejemplo.UnknownSoporte"/>) con un espécimen que lo tiene.
    /// </summary>
    public ConstructorDeBase ConEjemplo(bool conUnknown = false)
    {
        foreach (var faceta in TablaDeFacetas.Facetas)
        {
            ConValor(faceta.IdFaceta, Ejemplo.Valor(faceta.IdFaceta, 1), $"{faceta.NombreAtlasEsperado} A");
            ConValor(faceta.IdFaceta, Ejemplo.Valor(faceta.IdFaceta, 2), $"{faceta.NombreAtlasEsperado} B");
        }

        if (conUnknown)
            ConUnknown(31, Ejemplo.UnknownSoporte);

        ConProceso(Ejemplo.Albumina, "Albumen", "Photographic", "Prints");
        ConProceso(Ejemplo.Platino, "Platinum", "Photographic", "Prints");
        ConProceso(Ejemplo.ProcesoSinEspecimenes, "Collotype", "Photomechanical", "Prints");

        ConEspecimen(1, Ejemplo.Albumina, "Albumen 1", Ejemplo.Valor(31, 1), Ejemplo.Valor(7, 1), Ejemplo.Valor(15, 1));
        ConEspecimen(2, Ejemplo.Albumina, "Albumen 2", Ejemplo.Valor(31, 1), Ejemplo.Valor(7, 2));
        ConEspecimen(3, Ejemplo.Platino, "Platinum 1", Ejemplo.Valor(31, 2), Ejemplo.Valor(7, 2));
        if (conUnknown)
            ConEspecimen(4, Ejemplo.Platino, "Platinum 2", Ejemplo.UnknownSoporte, Ejemplo.Valor(35, 1));
        else
            ConEspecimen(4, Ejemplo.Platino, "Platinum 2", Ejemplo.Valor(35, 1));

        return this;
    }

    /// <summary>Inserta lo pendiente en una sola transacción y devuelve la base.</summary>
    public BaseDeDatos Construir()
    {
        var pendientes = _pendientes.ToArray();
        _pendientes.Clear();
        var cargarBase = !_baseCargada;

        var resultado = Base.Guardar((c, t) =>
        {
            if (cargarBase)
                CargarInstantaneaYFacetas(c, t);
            foreach (var pendiente in pendientes)
                pendiente(c, t);
        });

        if (!resultado.EsExito)
            throw new InvalidOperationException($"No se pudo construir la base de prueba: {resultado.Mensaje}");

        _baseCargada = true;
        return Base;
    }

    /// <summary>Cierra la base y la vuelve a abrir desde el disco.</summary>
    public BaseDeDatos Reabrir()
    {
        Base.Dispose();
        Base = new BaseDeDatos(RutaDatos);
        return Base;
    }

    /// <summary>
    /// Hace fallar todo INSERT, UPDATE o DELETE sobre <paramref name="tabla"/>, como un disco lleno
    /// (FR-037). Los triggers quedan en el archivo: siguen activos al reabrir.
    /// </summary>
    public ConstructorDeBase FallarGuardadosEn(string tabla)
    {
        if (!Identificador().IsMatch(tabla))
            throw new ArgumentException($"Nombre de tabla inválido: {tabla}", nameof(tabla));

        var resultado = Base.Guardar((c, t) =>
        {
            foreach (var operacion in new[] { "INSERT", "UPDATE", "DELETE" })
                Ejecutar(c, t,
                    $"CREATE TRIGGER falla_{tabla}_{operacion.ToLowerInvariant()} BEFORE {operacion} ON {tabla} " +
                    "BEGIN SELECT RAISE(ABORT, 'falla simulada'); END");
        });

        if (!resultado.EsExito)
            throw new InvalidOperationException($"No se pudo instalar la falla en {tabla}: {resultado.Mensaje}");
        return this;
    }

    public void Dispose()
    {
        Base.Dispose();
        _temporal.Dispose();
    }

    /// <summary>Ids de <see cref="ConEjemplo"/>.</summary>
    public static class Ejemplo
    {
        public const int Albumina = 10;
        public const int Platino = 11;
        public const int ProcesoSinEspecimenes = 12;
        public const int UnknownSoporte = 3199;

        public static int Valor(int idFaceta, int numero) => idFaceta * 100 + numero;
    }

    private void CargarInstantaneaYFacetas(SqliteConnection c, SqliteTransaction t)
    {
        Ejecutar(c, t,
            "INSERT INTO instantanea (id, estado, iniciada_en, completada_en) " +
            "VALUES ($id, 'completa', '2026-01-01T00:00:00Z', '2026-01-01T01:00:00Z')",
            ("$id", IdInstantanea));

        foreach (var (id, url) in new[] { (IdRecursoFilters, "filters"), (IdRecursoCatalogo, "sections/with-relations") })
            Ejecutar(c, t,
                "INSERT INTO recurso (id, instantanea_id, url, sha256, tamano, descargado_en, orden) " +
                "VALUES ($id, $inst, $url, $sha, 2, '2026-01-01T00:00:00Z', $orden)",
                ("$id", id), ("$inst", IdInstantanea), ("$url", UrlBase + url), ("$sha", HashFicticio(id)),
                ("$orden", id - 1));

        for (var i = 0; i < TablaDeFacetas.Facetas.Count; i++)
        {
            var faceta = TablaDeFacetas.Facetas[i];
            Ejecutar(c, t,
                "INSERT INTO faceta (id, instantanea_id, recurso_id, nombre, orden) VALUES ($id, $inst, $rec, $nombre, $orden)",
                ("$id", faceta.IdFaceta), ("$inst", IdInstantanea), ("$rec", IdRecursoFilters),
                ("$nombre", faceta.NombreAtlasEsperado), ("$orden", i));
        }
    }

    private int Seccion(string nombre)
    {
        if (_secciones.TryGetValue(nombre, out var id))
            return id;

        id = _secciones.Count + 1;
        _secciones[nombre] = id;
        var orden = id - 1;
        _pendientes.Add((c, t) => Ejecutar(c, t,
            "INSERT INTO seccion (id, instantanea_id, recurso_id, nombre, orden) VALUES ($id, $inst, $rec, $nombre, $orden)",
            ("$id", id), ("$inst", IdInstantanea), ("$rec", IdRecursoCatalogo), ("$nombre", nombre), ("$orden", orden)));
        return id;
    }

    private int Tipo(int idSeccion, string nombre)
    {
        if (_tipos.TryGetValue((idSeccion, nombre), out var id))
            return id;

        id = _tipos.Count + 1;
        _tipos[(idSeccion, nombre)] = id;
        var orden = id - 1;
        _pendientes.Add((c, t) => Ejecutar(c, t,
            "INSERT INTO tipo (id, seccion_id, instantanea_id, recurso_id, nombre, orden) " +
            "VALUES ($id, $seccion, $inst, $rec, $nombre, $orden)",
            ("$id", id), ("$seccion", idSeccion), ("$inst", IdInstantanea), ("$rec", IdRecursoCatalogo),
            ("$nombre", nombre), ("$orden", orden)));
        return id;
    }

    private static string HashFicticio(int recurso) => recurso.ToString("x64");

    private static void Ejecutar(
        SqliteConnection conexion, SqliteTransaction transaccion, string sql, params (string Nombre, object Valor)[] parametros)
    {
        using var comando = conexion.CreateCommand();
        comando.Transaction = transaccion;
        comando.CommandText = sql;
        foreach (var (nombre, valor) in parametros)
            comando.Parameters.AddWithValue(nombre, valor);
        comando.ExecuteNonQuery();
    }

    [GeneratedRegex("^[a-z_]+$")]
    private static partial Regex Identificador();
}

using System.Globalization;
using KbRestaurador.Externos.Atlas;
using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Ingesta;

/// <summary>Lee en qué estado está la instantánea: sin instantánea, en curso o completa.</summary>
public sealed class EstadoIngesta
{
    private readonly BaseDeDatos _base;
    private readonly AlmacenRecursos _almacen;

    /// <param name="almacen">Para leer el <c>filters</c> guardado y calcular el total (FR-008).</param>
    public EstadoIngesta(BaseDeDatos baseDeDatos, AlmacenRecursos almacen)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        ArgumentNullException.ThrowIfNull(almacen);
        _base = baseDeDatos;
        _almacen = almacen;
    }

    /// <remarks>
    /// En curso, el total es 2 + los valores de <c>filters</c> (incluidos los <c>Unknown</c>) desde que
    /// ese recurso está guardado; antes, o si su archivo no se puede leer, queda sin informar (FR-008).
    /// </remarks>
    public EstadoDeIngesta Leer()
    {
        var (estado, descargados, shaFilters) = _base.Leer(c =>
        {
            using var comando = c.CreateCommand();
            comando.CommandText = """
                SELECT i.estado, i.completada_en, (SELECT COUNT(*) FROM recurso),
                       (SELECT sha256 FROM recurso WHERE url = $filters)
                FROM instantanea i WHERE i.id = 1
                """;
            comando.Parameters.AddWithValue("$filters", ClienteAtlas.UrlFilters);
            using var lector = comando.ExecuteReader();
            if (!lector.Read())
                return ((EstadoDeIngesta?)new EstadoDeIngesta.SinInstantanea(), 0, (string?)null);
            if (lector.GetString(0) == "completa")
                return (new EstadoDeIngesta.Completa(DateTimeOffset.Parse(
                    lector.GetString(1), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)), 0, null);
            return (null, lector.GetInt32(2), lector.IsDBNull(3) ? null : lector.GetString(3));
        });

        return estado ?? new EstadoDeIngesta.EnCurso(descargados, Total(shaFilters));
    }

    /// <summary>2 + valores del <c>filters</c> guardado, o nulo si no está o no se puede leer.</summary>
    internal int? Total(string? shaFilters)
    {
        if (shaFilters is null)
            return null;
        var bytes = _almacen.Leer(shaFilters);
        if (!bytes.EsExito)
            return null;
        var filters = LectorAtlas.LeerFilters(ClienteAtlas.UrlFilters, bytes.Valor!);
        return filters.EsValida ? 2 + filters.Valor!.Sum(f => f.Valores.Count) : null;
    }
}

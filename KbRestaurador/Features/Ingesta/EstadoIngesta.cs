using System.Globalization;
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
    /// En curso, <see cref="EstadoDeIngesta.EnCurso.Total"/> queda sin informar: el progreso visible
    /// (FR-008) llega con la reanudación (US5).
    /// </remarks>
    public EstadoDeIngesta Leer() => _base.Leer<EstadoDeIngesta>(c =>
    {
        using var comando = c.CreateCommand();
        comando.CommandText = """
            SELECT estado, completada_en, (SELECT COUNT(*) FROM recurso)
            FROM instantanea WHERE id = 1
            """;
        using var lector = comando.ExecuteReader();
        if (!lector.Read())
            return new EstadoDeIngesta.SinInstantanea();

        return lector.GetString(0) == "completa"
            ? new EstadoDeIngesta.Completa(DateTimeOffset.Parse(
                lector.GetString(1), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind))
            : new EstadoDeIngesta.EnCurso(lector.GetInt32(2), null);
    });
}

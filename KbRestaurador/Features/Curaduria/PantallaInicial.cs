using System.Globalization;
using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Curaduria;

/// <summary>Qué se abre al iniciar (FR-025).</summary>
public abstract record PantallaDeInicio
{
    private PantallaDeInicio()
    {
    }

    public sealed record Principal : PantallaDeInicio;

    public sealed record Ficha(int IdProceso) : PantallaDeInicio;
}

/// <summary>La ficha del último proceso abierto o, si no hay, la pantalla principal (FR-025).</summary>
public sealed class PantallaInicial
{
    private readonly BaseDeDatos _base;

    public PantallaInicial(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    /// <summary>Sin instantánea completa, o si el último proceso ya no está, es la principal.</summary>
    public PantallaDeInicio Ejecutar() => _base.Leer<PantallaDeInicio>(c =>
    {
        using var comando = c.CreateCommand();
        comando.CommandText = """
            SELECT s.valor
            FROM sesion s
            WHERE s.clave = 'ultimo_proceso'
              AND EXISTS (SELECT 1 FROM instantanea WHERE estado = 'completa')
              AND EXISTS (SELECT 1 FROM proceso p WHERE CAST(p.id AS TEXT) = s.valor)
            """;
        return comando.ExecuteScalar() is string valor
               && int.TryParse(valor, NumberStyles.None, CultureInfo.InvariantCulture, out var idProceso)
            ? new PantallaDeInicio.Ficha(idProceso)
            : new PantallaDeInicio.Principal();
    });
}

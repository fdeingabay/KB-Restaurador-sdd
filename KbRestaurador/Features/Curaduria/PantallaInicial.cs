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

    public PantallaDeInicio Ejecutar() => throw new NotImplementedException();
}

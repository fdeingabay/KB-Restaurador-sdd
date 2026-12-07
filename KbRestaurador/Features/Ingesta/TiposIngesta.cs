namespace KbRestaurador.Features.Ingesta;

/// <summary>Estado de la instantánea (contracts/casos-de-uso.md).</summary>
public abstract record EstadoDeIngesta
{
    private EstadoDeIngesta()
    {
    }

    public sealed record SinInstantanea : EstadoDeIngesta;

    /// <summary>Ingesta empezada y no terminada (cortada o corriendo).</summary>
    public sealed record EnCurso(int Descargados, int? Total) : EstadoDeIngesta;

    /// <summary>Instantánea completa; <paramref name="Fecha"/> es su <c>completada_en</c>.</summary>
    public sealed record Completa(DateTimeOffset Fecha) : EstadoDeIngesta;
}

/// <summary>Avance de la ingesta, informado tras cada pedido (FR-008).</summary>
public sealed record ProgresoIngesta(int Descargados, int? Total);

/// <summary>Cómo terminó una ingesta.</summary>
public abstract record FinDeIngesta
{
    private FinDeIngesta()
    {
    }

    public sealed record Completa : FinDeIngesta;

    /// <summary>Corte: se conserva lo descargado y se puede volver a iniciar (FR-007a).</summary>
    public sealed record Cortada(string Mensaje) : FinDeIngesta;

    /// <summary>Contenido que no cierra: se descartó todo (FR-007).</summary>
    public sealed record Interrumpida(string Mensaje) : FinDeIngesta;
}

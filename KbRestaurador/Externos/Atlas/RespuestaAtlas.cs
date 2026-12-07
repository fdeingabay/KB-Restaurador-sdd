namespace KbRestaurador.Externos.Atlas;

/// <summary>Respuesta del cliente: los bytes tal como llegaron o la falla clasificada (research R-03).</summary>
public abstract record RespuestaAtlas
{
    private RespuestaAtlas()
    {
    }

    public sealed record Bytes(byte[] Contenido) : RespuestaAtlas;

    /// <summary>Red, tiempo agotado, 3xx, 4xx distinto de 404/410, 5xx o cancelación: reanudable.</summary>
    public sealed record Corte(string Motivo) : RespuestaAtlas;

    /// <summary>404 o 410: contenido que no cierra.</summary>
    public sealed record Inexistente(string Url) : RespuestaAtlas;

    /// <summary>Más de 32 MiB: contenido que no cierra.</summary>
    public sealed record DemasiadoGrande(string Url) : RespuestaAtlas;
}

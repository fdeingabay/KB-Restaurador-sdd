namespace KbRestaurador.Infrastructure;

public enum EstadoCarpeta
{
    Abierta,
    OtraInstancia,
    SinEscritura,
}

/// <summary>
/// Carpeta <c>datos/</c> junto a la aplicación: la crea, sondea escritura y toma
/// <c>.bloqueo</c> en exclusiva mientras vive (contracts/carpeta-datos.md, research R-08, R-09).
/// </summary>
public sealed class CarpetaDatos : IDisposable
{
    public CarpetaDatos(string rutaBase)
    {
        _ = rutaBase;
    }

    public string RutaDatos => throw new NotImplementedException();

    public string RutaRecursos => throw new NotImplementedException();

    public EstadoCarpeta Abrir() => throw new NotImplementedException();

    public void Dispose() => throw new NotImplementedException();
}

using System.IO;

namespace KbRestaurador.Infrastructure;

public enum EstadoCarpeta
{
    Abierta,
    OtraInstancia,
    SinEscritura,
}

/// <summary>
/// Carpeta <c>datos/</c> junto a la aplicación: la crea, toma <c>.bloqueo</c> en exclusiva mientras
/// vive y sondea escritura (contracts/carpeta-datos.md, research R-08, R-09).
/// La aplicación pasa <c>AppContext.BaseDirectory</c>; nunca se usa otra ubicación.
/// </summary>
public sealed class CarpetaDatos : IDisposable
{
    private const int ErrorSharingViolation = 32;
    private const int ErrorLockViolation = 33;

    private FileStream? _bloqueo;

    public CarpetaDatos(string rutaBase)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rutaBase);
        RutaDatos = Path.Combine(rutaBase, "datos");
        RutaRecursos = Path.Combine(RutaDatos, "recursos");
    }

    public string RutaDatos { get; }

    public string RutaRecursos { get; }

    private string RutaBloqueo => Path.Combine(RutaDatos, ".bloqueo");

    /// <summary>
    /// Crea las carpetas, toma el bloqueo y sondea escritura, en ese orden: si otra instancia tiene
    /// el bloqueo, se devuelve <see cref="EstadoCarpeta.OtraInstancia"/> sin haber escrito nada.
    /// </summary>
    public EstadoCarpeta Abrir()
    {
        if (_bloqueo is not null)
            throw new InvalidOperationException("La carpeta de datos ya está abierta.");

        try
        {
            Directory.CreateDirectory(RutaDatos);
            Directory.CreateDirectory(RutaRecursos);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return EstadoCarpeta.SinEscritura;
        }

        try
        {
            _bloqueo = new FileStream(RutaBloqueo, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException ex) when (EsBloqueoDeOtroProceso(ex))
        {
            return EstadoCarpeta.OtraInstancia;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return EstadoCarpeta.SinEscritura;
        }

        if (!SePuedeEscribir())
        {
            Soltar();
            return EstadoCarpeta.SinEscritura;
        }

        return EstadoCarpeta.Abierta;
    }

    public void Dispose() => Soltar();

    /// <summary>Escribe y borra un archivo de prueba en <c>datos/</c>.</summary>
    private bool SePuedeEscribir()
    {
        var sondeo = Path.Combine(RutaDatos, $".sondeo-{Guid.NewGuid():N}");
        try
        {
            using (var archivo = new FileStream(sondeo, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                archivo.WriteByte(0);
                archivo.Flush(flushToDisk: true);
            }

            File.Delete(sondeo);
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return false;
        }
    }

    private static bool EsBloqueoDeOtroProceso(IOException ex)
    {
        var codigo = ex.HResult & 0xFFFF;
        return codigo is ErrorSharingViolation or ErrorLockViolation;
    }

    private void Soltar()
    {
        _bloqueo?.Dispose();
        _bloqueo = null;
    }
}

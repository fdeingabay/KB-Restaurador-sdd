using System.IO;
using Microsoft.Data.Sqlite;

namespace KbRestaurador.Tests.Soporte;

/// <summary>
/// Carpeta única por test, bajo la carpeta de salida de los tests. Se borra al final,
/// después de soltar las conexiones SQLite que el pool deja abiertas sobre sus archivos.
/// </summary>
public sealed class CarpetaTemporal : IDisposable
{
    public CarpetaTemporal()
    {
        Ruta = Path.Combine(AppContext.BaseDirectory, "temporales", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Ruta);
    }

    public string Ruta { get; }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();

        if (!Directory.Exists(Ruta))
            return;

        // Un test puede dejar archivos de solo lectura (p. ej. al simular una carpeta sin escritura).
        foreach (var archivo in Directory.EnumerateFiles(Ruta, "*", SearchOption.AllDirectories))
            File.SetAttributes(archivo, FileAttributes.Normal);

        Directory.Delete(Ruta, recursive: true);
    }
}

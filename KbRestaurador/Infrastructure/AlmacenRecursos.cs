using System.IO;
using System.Security.Cryptography;
using KbRestaurador.Dominio;

namespace KbRestaurador.Infrastructure;

/// <summary>Hash y tamaño de un recurso guardado.</summary>
public sealed record RecursoGuardado(string Sha256, long Tamano);

/// <summary>
/// Recursos crudos en <c>recursos/&lt;sha256&gt;.json</c>; el nombre sale solo del hash, nunca de la
/// URL (research R-05; FR-004).
/// </summary>
public sealed class AlmacenRecursos
{
    private const string ExtensionRecurso = ".json";
    private const string ExtensionTemporal = ".tmp";

    private const string MensajeFallaGuardado =
        "No se pudo guardar el recurso en la carpeta de datos. " +
        "Revisá que haya espacio libre en el disco y volvé a intentarlo.";

    private readonly string _ruta;

    public AlmacenRecursos(string rutaRecursos)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rutaRecursos);
        _ruta = rutaRecursos;
    }

    /// <summary>
    /// Escribe <c>&lt;sha256&gt;.json.tmp</c> forzado a disco, lo relee y verifica el hash, y lo mueve a
    /// <c>&lt;sha256&gt;.json</c>. Si el contenido ya estaba guardado, el archivo se comparte.
    /// </summary>
    public Resultado<RecursoGuardado> Guardar(byte[] contenido)
    {
        ArgumentNullException.ThrowIfNull(contenido);

        var hash = Sha256(contenido);
        var final = Path.Combine(_ruta, hash + ExtensionRecurso);
        var temporal = final + ExtensionTemporal;

        try
        {
            using (var archivo = new FileStream(temporal, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                archivo.Write(contenido);
                archivo.Flush(flushToDisk: true);
            }

            var releido = Sha256(File.ReadAllBytes(temporal));
            if (releido != hash)
            {
                BorrarSiExiste(temporal);
                return Resultado<RecursoGuardado>.Falla(
                    $"{MensajeFallaGuardado} (el hash releído {releido} no coincide con {hash})");
            }

            File.Move(temporal, final, overwrite: true);
            return Resultado<RecursoGuardado>.Exito(new RecursoGuardado(hash, contenido.LongLength));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            BorrarSiExiste(temporal);
            return Resultado<RecursoGuardado>.Falla($"{MensajeFallaGuardado} ({ex.Message})");
        }
    }

    /// <summary>
    /// Lee <c>&lt;sha256&gt;.json</c> y verifica que su hash sea el del nombre (al reanudar, FR-006).
    /// </summary>
    /// <returns>Los bytes, o Falla en español si falta, no se puede leer o su hash no coincide.</returns>
    public Resultado<byte[]> Leer(string sha256)
    {
        ArgumentNullException.ThrowIfNull(sha256);
        if (sha256.Length != 64 || !sha256.All(char.IsAsciiHexDigitLower))
            return Resultado<byte[]>.Falla($"la huella del recurso guardado no es válida ({sha256}).");

        var ruta = Path.Combine(_ruta, sha256 + ExtensionRecurso);
        byte[] contenido;
        try
        {
            contenido = File.ReadAllBytes(ruta);
        }
        catch (FileNotFoundException)
        {
            return Resultado<byte[]>.Falla($"falta el archivo de un recurso ya descargado ({sha256}{ExtensionRecurso}).");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Resultado<byte[]>.Falla($"no se pudo leer un recurso ya descargado ({sha256}{ExtensionRecurso}: {ex.Message}).");
        }

        return Sha256(contenido) == sha256
            ? Resultado<byte[]>.Exito(contenido)
            : Resultado<byte[]>.Falla($"un recurso ya descargado cambió en el disco: su huella no coincide ({sha256}{ExtensionRecurso}).");
    }

    /// <summary>Borra los <c>*.tmp</c> y los recursos cuyo hash no tiene fila (al reanudar).</summary>
    public void Limpiar(IEnumerable<string> hashesConFila)
    {
        ArgumentNullException.ThrowIfNull(hashesConFila);
        var conservar = hashesConFila.ToHashSet(StringComparer.Ordinal);

        foreach (var archivo in Directory.EnumerateFiles(_ruta))
        {
            var nombre = Path.GetFileName(archivo);
            if (nombre.EndsWith(ExtensionTemporal, StringComparison.Ordinal))
                File.Delete(archivo);
            else if (nombre.EndsWith(ExtensionRecurso, StringComparison.Ordinal)
                     && !conservar.Contains(Path.GetFileNameWithoutExtension(nombre)))
                File.Delete(archivo);
        }
    }

    /// <summary>Vacía <c>recursos/</c> (ingesta interrumpida, FR-007).</summary>
    public void BorrarTodo()
    {
        foreach (var archivo in Directory.EnumerateFiles(_ruta))
            File.Delete(archivo);
    }

    private static string Sha256(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    private static void BorrarSiExiste(string ruta)
    {
        try
        {
            File.Delete(ruta);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Queda un .tmp que no cuenta: Limpiar lo borra al reanudar.
        }
    }
}

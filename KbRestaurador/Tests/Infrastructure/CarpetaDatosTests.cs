using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using KbRestaurador.Infrastructure;
using KbRestaurador.Tests.Soporte;

namespace KbRestaurador.Tests.Infrastructure;

/// <summary>
/// Carpeta de datos: creación, sondeo de escritura y una sola instancia por carpeta
/// (contracts/carpeta-datos.md, research R-08, R-09; FR-035, FR-037).
/// </summary>
public sealed class CarpetaDatosTests : IDisposable
{
    private readonly CarpetaTemporal _temporal = new();
    private readonly string _base;

    public CarpetaDatosTests()
    {
        _base = Path.Combine(_temporal.Ruta, "app");
        Directory.CreateDirectory(_base);
    }

    public void Dispose() => _temporal.Dispose();

    private string RutaDatos => Path.Combine(_base, "datos");
    private string RutaRecursos => Path.Combine(RutaDatos, "recursos");
    private string RutaBloqueo => Path.Combine(RutaDatos, ".bloqueo");

    [Fact]
    public void Abrir_crea_datos_y_recursos()
    {
        using var carpeta = new CarpetaDatos(_base);

        var estado = carpeta.Abrir();

        Assert.Equal(EstadoCarpeta.Abierta, estado);
        Assert.True(Directory.Exists(RutaDatos));
        Assert.True(Directory.Exists(RutaRecursos));
    }

    [Fact]
    public void Abrir_expone_las_rutas_de_datos_y_recursos()
    {
        using var carpeta = new CarpetaDatos(_base);

        carpeta.Abrir();

        Assert.Equal(RutaDatos, carpeta.RutaDatos);
        Assert.Equal(RutaRecursos, carpeta.RutaRecursos);
    }

    [Fact]
    public void El_sondeo_de_escritura_no_deja_archivos()
    {
        using var carpeta = new CarpetaDatos(_base);

        carpeta.Abrir();

        var entradas = Directory.EnumerateFileSystemEntries(RutaDatos).Select(Path.GetFileName).Order();
        Assert.Equal([".bloqueo", "recursos"], entradas);
        Assert.Empty(Directory.EnumerateFileSystemEntries(RutaRecursos));
    }

    [Fact]
    public void Abierta_mantiene_el_bloqueo_tomado_en_exclusiva()
    {
        using var carpeta = new CarpetaDatos(_base);

        carpeta.Abrir();

        Assert.True(File.Exists(RutaBloqueo));
        Assert.Throws<IOException>(() =>
            new FileStream(RutaBloqueo, FileMode.Open, FileAccess.Read, FileShare.ReadWrite).Dispose());
    }

    [Fact]
    public void Una_segunda_apertura_sobre_la_misma_carpeta_falla_con_OtraInstancia_sin_modificar_nada()
    {
        using var primera = new CarpetaDatos(_base);
        Assert.Equal(EstadoCarpeta.Abierta, primera.Abrir());
        var antes = Foto(_base);

        using var segunda = new CarpetaDatos(_base);
        var estado = segunda.Abrir();

        Assert.Equal(EstadoCarpeta.OtraInstancia, estado);
        Assert.Equal(antes, Foto(_base));
    }

    [Fact]
    public void Al_liberar_se_suelta_el_bloqueo()
    {
        var primera = new CarpetaDatos(_base);
        Assert.Equal(EstadoCarpeta.Abierta, primera.Abrir());

        primera.Dispose();

        new FileStream(RutaBloqueo, FileMode.Open, FileAccess.Read, FileShare.None).Dispose();
        using var segunda = new CarpetaDatos(_base);
        Assert.Equal(EstadoCarpeta.Abierta, segunda.Abrir());
    }

    [Fact]
    public void Con_la_carpeta_base_sin_escritura_falla_con_SinEscritura_y_no_crea_nada()
    {
        var fueraAntes = Foto(_temporal.Ruta);

        EstadoCarpeta estado;
        using (NegarEscritura(_base))
        {
            using var carpeta = new CarpetaDatos(_base);
            estado = carpeta.Abrir();
        }

        Assert.Equal(EstadoCarpeta.SinEscritura, estado);
        Assert.Empty(Directory.EnumerateFileSystemEntries(_base));
        Assert.Equal(fueraAntes, Foto(_temporal.Ruta));
    }

    [Fact]
    public void Con_datos_existente_sin_escritura_falla_con_SinEscritura()
    {
        Directory.CreateDirectory(RutaRecursos);

        EstadoCarpeta estado;
        using (NegarEscritura(RutaDatos))
        {
            using var carpeta = new CarpetaDatos(_base);
            estado = carpeta.Abrir();
        }

        Assert.Equal(EstadoCarpeta.SinEscritura, estado);
        Assert.False(File.Exists(RutaBloqueo));
    }

    /// <summary>Rutas relativas, tamaños y fechas de modificación de todo lo que hay bajo <paramref name="raiz"/>.</summary>
    private static string[] Foto(string raiz) =>
        Directory.EnumerateFileSystemEntries(raiz, "*", SearchOption.AllDirectories)
            .Append(raiz)
            .Select(ruta =>
            {
                var info = File.Exists(ruta) ? (FileSystemInfo)new FileInfo(ruta) : new DirectoryInfo(ruta);
                var tamano = info is FileInfo archivo ? archivo.Length : -1;
                return $"{Path.GetRelativePath(raiz, ruta)}|{tamano}|{info.LastWriteTimeUtc:O}";
            })
            .Order()
            .ToArray();

    /// <summary>
    /// Niega la escritura al usuario actual sobre la carpeta (y lo que herede) hasta liberar.
    /// En Windows el atributo de solo lectura de una carpeta no impide crear archivos dentro.
    /// </summary>
    private static IDisposable NegarEscritura(string carpeta)
    {
        var directorio = new DirectoryInfo(carpeta);
        var usuario = WindowsIdentity.GetCurrent().User!;
        var regla = new FileSystemAccessRule(
            usuario,
            FileSystemRights.Write | FileSystemRights.Delete | FileSystemRights.DeleteSubdirectoriesAndFiles,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
            PropagationFlags.None,
            AccessControlType.Deny);

        var seguridad = directorio.GetAccessControl();
        seguridad.AddAccessRule(regla);
        directorio.SetAccessControl(seguridad);

        return new Restaurar(() =>
        {
            var actual = directorio.GetAccessControl();
            actual.RemoveAccessRule(regla);
            directorio.SetAccessControl(actual);
        });
    }

    private sealed class Restaurar(Action accion) : IDisposable
    {
        public void Dispose() => accion();
    }
}

using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Curaduria;

/// <summary>Una sección con sus procesos, en el orden del catálogo.</summary>
public sealed record SeccionDeLista(int Id, string Nombre, IReadOnlyList<ProcesoDeLista> Procesos);

/// <summary>Un proceso de la lista.</summary>
public sealed record ProcesoDeLista(int Id, string Nombre);

/// <summary>Lista de procesos agrupada por sección, en el orden del catálogo (FR-024).</summary>
public sealed class ListarProcesos
{
    private readonly BaseDeDatos _base;

    public ListarProcesos(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    /// <summary>Sin instantánea completa, la lista está vacía.</summary>
    public IReadOnlyList<SeccionDeLista> Ejecutar(string textoBusqueda, bool soloAcervo) =>
        throw new NotImplementedException();
}

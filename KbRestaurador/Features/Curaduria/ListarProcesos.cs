using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Curaduria;

/// <summary>Una sección con sus procesos, en el orden del catálogo.</summary>
public sealed record SeccionDeLista(int Id, string Nombre, IReadOnlyList<ProcesoDeLista> Procesos);

/// <summary>Un proceso de la lista, con su marca de acervo (FR-022).</summary>
public sealed record ProcesoDeLista(int Id, string Nombre, bool EnAcervo);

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
    /// <remarks>Por ahora solo con <c>("", false)</c>: la búsqueda y el filtro de acervo llegan con US4.</remarks>
    public IReadOnlyList<SeccionDeLista> Ejecutar(string textoBusqueda, bool soloAcervo) => _base.Leer(c =>
    {
        using var comando = c.CreateCommand();
        comando.CommandText = """
            SELECT s.id, s.nombre, p.id, p.nombre
            FROM proceso p
            JOIN tipo t ON t.id = p.tipo_id
            JOIN seccion s ON s.id = t.seccion_id
            WHERE EXISTS (SELECT 1 FROM instantanea WHERE estado = 'completa')
            ORDER BY s.orden, t.orden, p.orden
            """;
        using var lector = comando.ExecuteReader();

        var secciones = new List<(int Id, string Nombre, List<ProcesoDeLista> Procesos)>();
        while (lector.Read())
        {
            var idSeccion = lector.GetInt32(0);
            if (secciones.Count == 0 || secciones[^1].Id != idSeccion)
                secciones.Add((idSeccion, lector.GetString(1), []));
            secciones[^1].Procesos.Add(new ProcesoDeLista(lector.GetInt32(2), lector.GetString(3), false));
        }

        return (IReadOnlyList<SeccionDeLista>)secciones.Select(s => new SeccionDeLista(s.Id, s.Nombre, s.Procesos)).ToList();
    });
}

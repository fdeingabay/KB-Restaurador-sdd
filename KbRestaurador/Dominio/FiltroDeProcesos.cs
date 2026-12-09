namespace KbRestaurador.Dominio;

/// <summary>
/// Búsqueda por fragmento de nombre sin distinguir mayúsculas y filtro de acervo, combinados
/// (FR-023, FR-024). Conserva el orden de entrada.
/// </summary>
public static class FiltroDeProcesos
{
    /// <param name="texto">Fragmento a buscar; vacío o nulo = sin búsqueda.</param>
    /// <param name="soloAcervo">Si es verdadero, solo los procesos marcados.</param>
    public static IReadOnlyList<T> Filtrar<T>(
        IEnumerable<T> procesos, Func<T, string> nombre, Func<T, bool> enAcervo, string? texto, bool soloAcervo)
    {
        ArgumentNullException.ThrowIfNull(procesos);
        ArgumentNullException.ThrowIfNull(nombre);
        ArgumentNullException.ThrowIfNull(enAcervo);
        return procesos
            .Where(p => !soloAcervo || enAcervo(p))
            .Where(p => string.IsNullOrEmpty(texto) || nombre(p).Contains(texto, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}

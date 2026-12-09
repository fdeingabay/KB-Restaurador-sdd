namespace KbRestaurador.Dominio;

/// <summary>Término en español de un valor (FR-012, research R-13).</summary>
public static class TerminoEspanol
{
    /// <summary><c>null</c> (quitar el término) si está vacío o solo tiene espacios; si no, tal como se escribió.</summary>
    public static string? Normalizar(string? termino) => string.IsNullOrWhiteSpace(termino) ? null : termino;
}

namespace KbRestaurador.Dominio;

/// <summary>Reglas de una afirmación (FR-011, FR-017, FR-020): valor del vocabulario, clasificación y fuente.</summary>
public static class ValidacionAfirmacion
{
    private const string Unknown = "Unknown";

    /// <summary>Todo valor es del vocabulario salvo el que se llama exactamente <c>Unknown</c> (FR-011).</summary>
    public static bool EsVocabulario(string nombre) => !string.Equals(nombre, Unknown, StringComparison.Ordinal);

    /// <param name="nombreValor">Nombre del valor en la instantánea; <c>null</c> si no existe.</param>
    public static Resultado Validar(string? nombreValor, Clasificacion clasificacion, Fuente? fuente)
    {
        if (nombreValor is null)
            return Resultado.Falla("El valor no está en los datos del Atlas.");
        if (!EsVocabulario(nombreValor))
            return Resultado.Falla("«Unknown» no se puede clasificar: no es parte del vocabulario.");
        if (!Enum.IsDefined(clasificacion))
            return Resultado.Falla("La clasificación tiene que ser típico, posible o excluyente.");
        if (fuente is null)
            return Resultado.Falla("Falta la fuente: elegí Atlas o criterio del restaurador.");
        return Resultado.Exito();
    }
}

namespace KbRestaurador.Dominio;

/// <summary>Reglas de una afirmación (FR-011, FR-017, FR-020): valor del vocabulario, clasificación y fuente.</summary>
public static class ValidacionAfirmacion
{
    /// <summary>Todo valor es del vocabulario salvo el que se llama exactamente <c>Unknown</c> (FR-011).</summary>
    public static bool EsVocabulario(string nombre) => throw new NotImplementedException();

    /// <param name="nombreValor">Nombre del valor en la instantánea; <c>null</c> si no existe.</param>
    public static Resultado Validar(string? nombreValor, Clasificacion clasificacion, Fuente? fuente) =>
        throw new NotImplementedException();
}

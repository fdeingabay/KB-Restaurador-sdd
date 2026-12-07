namespace KbRestaurador.Externos.Atlas;

/// <summary>El recurso no tiene la forma esperada: dónde (ruta JSON) y qué se esperaba.</summary>
public sealed record FormaNoReconocida(string Url, string RutaJson, string Esperado);

/// <summary>Resultado de leer un recurso: el modelo crudo o la forma no reconocida.</summary>
public sealed class LecturaAtlas<T>
{
    public bool EsValida => throw new NotImplementedException();

    public T? Valor => throw new NotImplementedException();

    public FormaNoReconocida? Falla => throw new NotImplementedException();
}

/// <summary>
/// Lectura de los tres recursos del Atlas (research R-01): estricta en lo que se usa, indiferente
/// al resto.
/// </summary>
public static class LectorAtlas
{
    public static LecturaAtlas<IReadOnlyList<FacetaAtlas>> LeerFilters(string url, byte[] json) =>
        throw new NotImplementedException();

    public static LecturaAtlas<IReadOnlyList<SeccionAtlas>> LeerCatalogo(string url, byte[] json) =>
        throw new NotImplementedException();

    public static LecturaAtlas<IReadOnlyList<SeccionAtlas>> LeerBusqueda(string url, byte[] json) =>
        throw new NotImplementedException();
}

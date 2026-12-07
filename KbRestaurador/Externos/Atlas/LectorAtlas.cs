using System.Text.Json;

namespace KbRestaurador.Externos.Atlas;

/// <summary>El recurso no tiene la forma esperada: dónde (ruta JSON) y qué se esperaba.</summary>
public sealed record FormaNoReconocida(string Url, string RutaJson, string Esperado);

/// <summary>Resultado de leer un recurso: el modelo crudo o la forma no reconocida.</summary>
public sealed class LecturaAtlas<T>
{
    private LecturaAtlas(T? valor, FormaNoReconocida? falla)
    {
        Valor = valor;
        Falla = falla;
    }

    public bool EsValida => Falla is null;

    public T? Valor { get; }

    public FormaNoReconocida? Falla { get; }

    internal static LecturaAtlas<T> Valida(T valor) => new(valor, null);

    internal static LecturaAtlas<T> Invalida(FormaNoReconocida falla) => new(default, falla);
}

/// <summary>
/// Lectura de los tres recursos del Atlas (research R-01): exige solo los campos de
/// contracts/atlas.md con su tipo, ignora los demás y conserva el orden de los arreglos.
/// </summary>
public static class LectorAtlas
{
    private const string Entero = "entero";
    private const string Texto = "texto";
    private const string Arreglo = "arreglo";
    private const string Objeto = "objeto";

    /// <summary><c>[ { "types": [ { id, name, "items": [ { id, name } ] } ] } ]</c></summary>
    public static LecturaAtlas<IReadOnlyList<FacetaAtlas>> LeerFilters(string url, byte[] json) =>
        Leer<IReadOnlyList<FacetaAtlas>>(url, json, raiz =>
        {
            var facetas = new List<FacetaAtlas>();
            foreach (var (seccion, rutaSeccion) in ElementosDeObjetos(raiz, "$"))
            foreach (var (tipo, rutaTipo) in ElementosDeObjetos(Campo(seccion, rutaSeccion, "types"), $"{rutaSeccion}.types"))
            {
                var id = LeerEntero(tipo, rutaTipo, "id");
                var nombre = LeerTexto(tipo, rutaTipo, "name");
                var valores = ElementosDeObjetos(Campo(tipo, rutaTipo, "items"), $"{rutaTipo}.items")
                    .Select(i => new ValorAtlas(LeerEntero(i.Elemento, i.Ruta, "id"), LeerTexto(i.Elemento, i.Ruta, "name")))
                    .ToList();
                facetas.Add(new FacetaAtlas(id, nombre, valores));
            }

            return facetas;
        });

    /// <summary>Árbol sección → tipo → proceso → espécimen de <c>sections/with-relations</c>.</summary>
    public static LecturaAtlas<IReadOnlyList<SeccionAtlas>> LeerCatalogo(string url, byte[] json) =>
        Leer(url, json, LeerArbol);

    /// <summary>Mismo árbol que el catálogo, filtrado a los especímenes que tienen el valor.</summary>
    public static LecturaAtlas<IReadOnlyList<SeccionAtlas>> LeerBusqueda(string url, byte[] json) =>
        Leer(url, json, LeerArbol);

    private static IReadOnlyList<SeccionAtlas> LeerArbol(JsonElement raiz) =>
        ElementosDeObjetos(raiz, "$").Select(s => new SeccionAtlas(
            LeerEntero(s.Elemento, s.Ruta, "id"),
            LeerTexto(s.Elemento, s.Ruta, "name"),
            ElementosDeObjetos(Campo(s.Elemento, s.Ruta, "image_types"), $"{s.Ruta}.image_types").Select(t => new TipoAtlas(
                LeerEntero(t.Elemento, t.Ruta, "id"),
                LeerTexto(t.Elemento, t.Ruta, "name"),
                ElementosDeObjetos(Campo(t.Elemento, t.Ruta, "images"), $"{t.Ruta}.images").Select(p => new ProcesoAtlas(
                    LeerEntero(p.Elemento, p.Ruta, "id"),
                    LeerTexto(p.Elemento, p.Ruta, "name"),
                    ElementosDeObjetos(Campo(p.Elemento, p.Ruta, "subtypes"), $"{p.Ruta}.subtypes").Select(e => new EspecimenAtlas(
                        LeerEntero(e.Elemento, e.Ruta, "id"),
                        LeerTexto(e.Elemento, e.Ruta, "name"))).ToList())).ToList())).ToList())).ToList();

    private static LecturaAtlas<T> Leer<T>(string url, byte[] json, Func<JsonElement, T> lectura)
    {
        JsonDocument documento;
        try
        {
            documento = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            return LecturaAtlas<T>.Invalida(new FormaNoReconocida(url, "$", "JSON válido"));
        }

        using (documento)
        {
            try
            {
                return LecturaAtlas<T>.Valida(lectura(documento.RootElement));
            }
            catch (FormaException ex)
            {
                return LecturaAtlas<T>.Invalida(new FormaNoReconocida(url, ex.Ruta, ex.Esperado));
            }
        }
    }

    /// <summary>Los elementos de un arreglo de objetos, cada uno con su ruta, en orden.</summary>
    private static List<(JsonElement Elemento, string Ruta)> ElementosDeObjetos(JsonElement arreglo, string ruta)
    {
        if (arreglo.ValueKind != JsonValueKind.Array)
            throw new FormaException(ruta, Arreglo);

        var elementos = new List<(JsonElement, string)>();
        var i = 0;
        foreach (var elemento in arreglo.EnumerateArray())
        {
            var rutaElemento = $"{ruta}[{i++}]";
            if (elemento.ValueKind != JsonValueKind.Object)
                throw new FormaException(rutaElemento, Objeto);
            elementos.Add((elemento, rutaElemento));
        }

        return elementos;
    }

    /// <summary>Un campo que debe ser un arreglo (si falta, se informa que se esperaba un arreglo).</summary>
    private static JsonElement Campo(JsonElement objeto, string ruta, string nombre) =>
        objeto.TryGetProperty(nombre, out var valor) ? valor : throw new FormaException($"{ruta}.{nombre}", Arreglo);

    private static int LeerEntero(JsonElement objeto, string ruta, string nombre) =>
        objeto.TryGetProperty(nombre, out var valor)
        && valor.ValueKind == JsonValueKind.Number
        && valor.TryGetInt32(out var entero)
            ? entero
            : throw new FormaException($"{ruta}.{nombre}", Entero);

    private static string LeerTexto(JsonElement objeto, string ruta, string nombre) =>
        objeto.TryGetProperty(nombre, out var valor) && valor.ValueKind == JsonValueKind.String
            ? valor.GetString()!
            : throw new FormaException($"{ruta}.{nombre}", Texto);

    private sealed class FormaException(string ruta, string esperado) : Exception
    {
        public string Ruta { get; } = ruta;

        public string Esperado { get; } = esperado;
    }
}

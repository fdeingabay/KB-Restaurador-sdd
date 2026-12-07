using KbRestaurador.Dominio;
using KbRestaurador.Externos.Atlas;

namespace KbRestaurador.Features.Ingesta;

/// <summary>
/// Consistencia de los recursos del Atlas (FR-007, FR-007a; research R-03): devuelve <c>null</c> si
/// cierra, o el detalle del dato que no cierra, en español. Una faceta sin valores, un proceso sin
/// especímenes o un nombre vacío no interrumpen.
/// </summary>
internal static class ValidacionConsistencia
{
    /// <summary>Lugar de cada espécimen del catálogo: su proceso y los nombres.</summary>
    internal sealed record UbicacionEspecimen(int IdProceso, string NombreProceso, string NombreEspecimen);

    public static string? ValidarFilters(IReadOnlyList<FacetaAtlas> facetas)
    {
        var tabla = TablaDeFacetas.Facetas.ToDictionary(f => f.IdFaceta);
        var vistas = new HashSet<int>();
        foreach (var faceta in facetas)
        {
            if (!tabla.ContainsKey(faceta.Id))
                return $"el Atlas trae una faceta que esta versión no conoce: id {faceta.Id}, «{faceta.Nombre}».";
            if (!vistas.Add(faceta.Id))
                return $"el Atlas trae dos facetas con el mismo id: {faceta.Id}.";
        }

        var faltante = TablaDeFacetas.Facetas.FirstOrDefault(f => !vistas.Contains(f.IdFaceta));
        if (faltante is not null)
            return $"al Atlas le falta una faceta que esta versión necesita: id {faltante.IdFaceta}, «{faltante.NombreAtlasEsperado}».";

        var valores = new Dictionary<int, string>();
        foreach (var valor in facetas.SelectMany(f => f.Valores))
        {
            if (valores.TryGetValue(valor.Id, out var otro))
                return $"el Atlas trae dos valores con el mismo id: {valor.Id} («{otro}» y «{valor.Nombre}»).";
            valores[valor.Id] = valor.Nombre;
        }

        return null;
    }

    public static string? ValidarCatalogo(IReadOnlyList<SeccionAtlas> secciones)
    {
        var tipos = secciones.SelectMany(s => s.Tipos).ToList();
        var procesos = tipos.SelectMany(t => t.Procesos).ToList();

        return Repetido(secciones.Select(s => s.Id), "dos secciones")
            ?? Repetido(tipos.Select(t => t.Id), "dos tipos")
            ?? Repetido(procesos.Select(p => p.Id), "dos procesos")
            ?? ValidarEspecimenes(procesos);

        static string? Repetido(IEnumerable<int> ids, string que)
        {
            var vistos = new HashSet<int>();
            foreach (var id in ids)
                if (!vistos.Add(id))
                    return $"el catálogo del Atlas trae {que} con el mismo id: {id}.";
            return null;
        }
    }

    /// <summary>Espécimen → proceso del catálogo, para validar las búsquedas (el catálogo ya validado).</summary>
    public static IReadOnlyDictionary<int, UbicacionEspecimen> Indexar(IReadOnlyList<SeccionAtlas> catalogo) =>
        catalogo.SelectMany(s => s.Tipos).SelectMany(t => t.Procesos)
            .SelectMany(p => p.Especimenes.Select(e => (e.Id, Ubicacion: new UbicacionEspecimen(p.Id, p.Nombre, e.Nombre))))
            .ToDictionary(x => x.Id, x => x.Ubicacion);

    public static string? ValidarBusqueda(
        int idValor, IReadOnlyList<SeccionAtlas> busqueda, IReadOnlyDictionary<int, UbicacionEspecimen> catalogo)
    {
        var vistos = new HashSet<int>();
        foreach (var proceso in busqueda.SelectMany(s => s.Tipos).SelectMany(t => t.Procesos))
        foreach (var especimen in proceso.Especimenes)
        {
            if (!catalogo.TryGetValue(especimen.Id, out var ubicacion))
                return $"la búsqueda del valor {idValor} trae un espécimen que no está en el catálogo: " +
                       $"id {especimen.Id}, «{especimen.Nombre}».";
            if (ubicacion.IdProceso != proceso.Id)
                return $"el espécimen {especimen.Id} («{ubicacion.NombreEspecimen}») figura en más de un proceso: " +
                       $"{ubicacion.IdProceso} («{ubicacion.NombreProceso}») en el catálogo y " +
                       $"{proceso.Id} («{proceso.Nombre}») en la búsqueda del valor {idValor}.";
            if (!vistos.Add(especimen.Id))
                return $"la búsqueda del valor {idValor} repite el espécimen {especimen.Id} («{especimen.Nombre}»).";
        }

        return null;
    }

    private static string? ValidarEspecimenes(List<ProcesoAtlas> procesos)
    {
        var procesoDe = new Dictionary<int, ProcesoAtlas>();
        foreach (var proceso in procesos)
        foreach (var especimen in proceso.Especimenes)
        {
            if (!procesoDe.TryGetValue(especimen.Id, out var otro))
            {
                procesoDe[especimen.Id] = proceso;
                continue;
            }

            return otro.Id == proceso.Id
                ? $"el catálogo del Atlas trae dos especímenes con el mismo id en el proceso «{proceso.Nombre}»: {especimen.Id}."
                : $"el espécimen {especimen.Id} («{especimen.Nombre}») figura en más de un proceso del catálogo: " +
                  $"{otro.Id} («{otro.Nombre}») y {proceso.Id} («{proceso.Nombre}»).";
        }

        return null;
    }
}

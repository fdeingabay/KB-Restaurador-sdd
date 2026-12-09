using KbRestaurador.Dominio;
using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Validacion;

/// <summary>Procesos del catálogo y vocabulario sin Unknown para el formulario de obra (FR-026, AC-51).</summary>
public sealed class LeerFormularioDeObra
{
    private readonly BaseDeDatos _base;

    public LeerFormularioDeObra(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    public OpcionesDeObra Ejecutar() => _base.Leer(c =>
    {
        var procesos = Lecturas.Filas(c, """
            SELECT p.id, p.nombre, s.nombre
            FROM proceso p JOIN tipo t ON t.id = p.tipo_id JOIN seccion s ON s.id = t.seccion_id
            ORDER BY s.orden, t.orden, p.orden
            """, l => new ProcesoDeObra(l.GetInt32(0), l.GetString(1), l.GetString(2)));
        var nombresDeFaceta = Lecturas.Filas(c, "SELECT id, nombre FROM faceta", l => (l.GetInt32(0), l.GetString(1)))
            .ToDictionary(f => f.Item1, f => f.Item2);
        var terminos = Lecturas.Filas(c, "SELECT valor_id, termino FROM termino_espanol", l => (l.GetInt32(0), l.GetString(1)))
            .ToDictionary(t => t.Item1, t => t.Item2);
        var valoresPorFaceta = Lecturas.Valores(c)
            .Where(v => ValidacionAfirmacion.EsVocabulario(v.Nombre))
            .ToLookup(v => v.IdFaceta, v => new ValorDeObra(v.Id, v.Nombre, terminos.GetValueOrDefault(v.Id)));

        var vistas = TablaDeFacetas.Facetas
            .GroupBy(f => f.Vista)
            .OrderBy(g => g.Key)
            .Select(g => new VistaDeObra(g.Key, g.Select(f => new FacetaDeObra(
                f.IdFaceta,
                f.NombreEspanol,
                nombresDeFaceta.GetValueOrDefault(f.IdFaceta, f.NombreAtlasEsperado),
                valoresPorFaceta[f.IdFaceta].ToList())).ToList()))
            .ToList();

        return new OpcionesDeObra(procesos, vistas);
    });
}

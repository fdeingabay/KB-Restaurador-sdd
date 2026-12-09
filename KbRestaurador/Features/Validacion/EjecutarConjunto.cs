using KbRestaurador.Dominio;
using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Validacion;

/// <summary>
/// Ejecuta el conjunto de control (FR-030 a FR-033): lee procesos, afirmaciones y obras con solo
/// lecturas y delega en <see cref="ReglaDeDecision.Evaluar"/> y <see cref="Resumen.Calcular"/>.
/// No escribe nada: el resultado vive solo en memoria.
/// </summary>
public sealed class EjecutarConjunto
{
    public const string SinObras = "Hace falta al menos una obra";

    private readonly BaseDeDatos _base;

    public EjecutarConjunto(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    public Resultado<Ejecucion> Ejecutar()
    {
        var (procesos, afirmaciones, obras) = _base.Leer(c =>
        {
            var nombres = Lecturas.Valores(c).ToDictionary(v => v.Id, v => v.Nombre);
            var observaciones = Lecturas.Observaciones(c);
            return (
                Lecturas.Filas(c, "SELECT id, nombre FROM proceso", l => new ProcesoDeRegla(l.GetInt32(0), l.GetString(1))),
                Lecturas.Filas(c, "SELECT proceso_id, valor_id, clasificacion, fuente, justificacion FROM afirmacion",
                    l => new AfirmacionDeRegla(
                        l.GetInt32(0),
                        l.GetInt32(1),
                        CodigoDeClasificacion(l.GetString(2)),
                        l.GetString(3) == "atlas" ? new Fuente.Atlas() : new Fuente.Criterio(l.IsDBNull(4) ? null : l.GetString(4)))),
                Lecturas.Filas(c, "SELECT id, identificador, proceso_id FROM obra ORDER BY identificador",
                    l => new ObraAEvaluar(
                        l.GetString(1),
                        l.GetInt32(2),
                        (observaciones.GetValueOrDefault(l.GetInt32(0)) ?? [])
                            .Select(v => new ValorObservado(v, nombres[v])).ToList())));
        });

        if (obras.Count == 0)
            return Resultado<Ejecucion>.Falla(SinObras);

        var resultados = obras.Select(o => ReglaDeDecision.Evaluar(procesos, afirmaciones, o)).ToList();
        return Resultado<Ejecucion>.Exito(new Ejecucion(resultados, Resumen.Calcular(resultados.Select(r => r.Resultado).ToList())));
    }

    private static Clasificacion CodigoDeClasificacion(string codigo) => codigo switch
    {
        "tipico" => Clasificacion.Tipico,
        "posible" => Clasificacion.Posible,
        "excluyente" => Clasificacion.Excluyente,
        _ => throw new InvalidOperationException($"Clasificación desconocida en la base: {codigo}"),
    };
}

using KbRestaurador.Dominio;
using KbRestaurador.Infrastructure;
using Microsoft.Data.Sqlite;

namespace KbRestaurador.Features.Curaduria;

/// <summary>Arma la ficha de un proceso y guarda que fue la última abierta (FR-025, FR-038).</summary>
public sealed class AbrirFicha
{
    private readonly BaseDeDatos _base;

    public AbrirFicha(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    /// <remarks>
    /// Si no se puede guardar el último proceso (disco lleno), la ficha se abre igual: solo se pierde
    /// que al reiniciar se vuelva a esta ficha.
    /// </remarks>
    /// <exception cref="ArgumentException">El proceso no está en la instantánea.</exception>
    public FichaDeProceso Ejecutar(int idProceso)
    {
        var ficha = _base.Leer(c => Leer(c, idProceso))
            ?? throw new ArgumentException($"El proceso {idProceso} no está en la instantánea.", nameof(idProceso));

        _base.Guardar((c, t) =>
        {
            using var comando = c.CreateCommand();
            comando.Transaction = t;
            comando.CommandText = """
                INSERT INTO sesion (clave, valor) VALUES ('ultimo_proceso', $valor)
                ON CONFLICT (clave) DO UPDATE SET valor = excluded.valor
                """;
            comando.Parameters.AddWithValue("$valor", idProceso.ToString(System.Globalization.CultureInfo.InvariantCulture));
            comando.ExecuteNonQuery();
        });

        return ficha;
    }

    private static FichaDeProceso? Leer(SqliteConnection c, int idProceso)
    {
        string nombre, seccion, tipo;
        using (var comando = Comando(c, """
                   SELECT p.nombre, t.nombre, s.nombre
                   FROM proceso p JOIN tipo t ON t.id = p.tipo_id JOIN seccion s ON s.id = t.seccion_id
                   WHERE p.id = $proceso
                   """, idProceso))
        using (var lector = comando.ExecuteReader())
        {
            if (!lector.Read())
                return null;
            (nombre, tipo, seccion) = (lector.GetString(0), lector.GetString(1), lector.GetString(2));
        }

        var nombresDeFaceta = Filas(c, "SELECT id, nombre FROM faceta", idProceso, l => (Id: l.GetInt32(0), Nombre: l.GetString(1)))
            .ToDictionary(f => f.Id, f => f.Nombre);
        var valores = Filas(c, "SELECT id, faceta_id, nombre FROM valor ORDER BY faceta_id, orden", idProceso,
            l => new ValorImportado(l.GetInt32(0), l.GetInt32(1), l.GetString(2)));
        var especimenes = Filas(c, "SELECT id FROM especimen WHERE proceso_id = $proceso", idProceso, l => l.GetInt32(0));
        var matriz = Filas(c, """
            SELECT m.valor_id, m.especimen_id
            FROM matriz m JOIN especimen e ON e.id = m.especimen_id
            WHERE e.proceso_id = $proceso
            """, idProceso, l => new EntradaMatriz(l.GetInt32(0), l.GetInt32(1)));
        var terminos = Filas(c, "SELECT valor_id, termino FROM termino_espanol", idProceso,
                l => (Valor: l.GetInt32(0), Termino: l.GetString(1)))
            .ToDictionary(t => t.Valor, t => t.Termino);
        var afirmaciones = Filas(c,
                "SELECT valor_id, clasificacion, fuente, justificacion FROM afirmacion WHERE proceso_id = $proceso", idProceso,
                l => (Valor: l.GetInt32(0), Afirmacion: new AfirmacionVigente(
                    CodigosAfirmacion.LeerClasificacion(l.GetString(1)),
                    CodigosAfirmacion.LeerFuente(l.GetString(2), l.IsDBNull(3) ? null : l.GetString(3)))))
            .ToDictionary(a => a.Valor, a => a.Afirmacion);

        var borrador = Borrador.Calcular(especimenes, valores, matriz);
        var valoresPorFaceta = valores.Where(v => borrador.NPorValor.ContainsKey(v.Id)).ToLookup(v => v.IdFaceta);

        var vistas = TablaDeFacetas.Facetas
            .GroupBy(f => f.Vista)
            .OrderBy(g => g.Key)
            .Select(g => new VistaDeFicha(g.Key, g.Select(f => new FacetaDeFicha(
                f.IdFaceta,
                f.NombreEspanol,
                nombresDeFaceta[f.IdFaceta],
                valoresPorFaceta[f.IdFaceta].Select(v => new FilaDeFicha(
                    v.Id,
                    v.Nombre,
                    terminos.GetValueOrDefault(v.Id),
                    borrador.NPorValor[v.Id],
                    borrador.NDeM(v.Id),
                    afirmaciones.GetValueOrDefault(v.Id))).ToList())).ToList()))
            .ToList();

        var facetaDe = valores.ToDictionary(v => v.Id, v => v.IdFaceta);
        var cobertura = Cobertura.Calcular(borrador.M, afirmaciones.Keys.Select(v => facetaDe[v]).ToList());
        var enAcervo = Filas(c, "SELECT 1 FROM marca_acervo WHERE proceso_id = $proceso", idProceso, l => true).Count > 0;

        return new FichaDeProceso(idProceso, nombre, seccion, tipo, borrador.M, vistas, cobertura, enAcervo);
    }

    private static SqliteCommand Comando(SqliteConnection c, string sql, int idProceso)
    {
        var comando = c.CreateCommand();
        comando.CommandText = sql;
        comando.Parameters.AddWithValue("$proceso", idProceso);
        return comando;
    }

    private static List<T> Filas<T>(SqliteConnection c, string sql, int idProceso, Func<SqliteDataReader, T> leer)
    {
        using var comando = Comando(c, sql, idProceso);
        using var lector = comando.ExecuteReader();
        var filas = new List<T>();
        while (lector.Read())
            filas.Add(leer(lector));
        return filas;
    }
}

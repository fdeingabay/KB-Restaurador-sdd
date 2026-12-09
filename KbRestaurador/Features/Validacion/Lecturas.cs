using KbRestaurador.Dominio;
using Microsoft.Data.Sqlite;

namespace KbRestaurador.Features.Validacion;

/// <summary>Lecturas compartidas por los casos de uso del conjunto de control.</summary>
internal static class Lecturas
{
    /// <summary>Posición de cada faceta en la ficha (vista y orden de FR-014).</summary>
    private static readonly Dictionary<int, int> PosicionDeFaceta =
        TablaDeFacetas.Facetas.Select((f, i) => (f.IdFaceta, i)).ToDictionary(x => x.IdFaceta, x => x.i);

    /// <summary>Valores importados con su faceta, ordenados como en la ficha: faceta y orden de <c>filters</c>.</summary>
    public static List<(int Id, int IdFaceta, string Nombre)> Valores(SqliteConnection c) =>
        Filas(c, "SELECT id, faceta_id, nombre, orden FROM valor",
                l => (Id: l.GetInt32(0), IdFaceta: l.GetInt32(1), Nombre: l.GetString(2), Orden: l.GetInt32(3)))
            .OrderBy(v => PosicionDeFaceta.GetValueOrDefault(v.IdFaceta, int.MaxValue))
            .ThenBy(v => v.Orden)
            .Select(v => (v.Id, v.IdFaceta, v.Nombre))
            .ToList();

    /// <summary>Observaciones de cada obra, en el orden de la ficha.</summary>
    public static Dictionary<int, List<int>> Observaciones(SqliteConnection c)
    {
        var posicion = Valores(c).Select((v, i) => (v.Id, i)).ToDictionary(x => x.Id, x => x.i);
        return Filas(c, "SELECT obra_id, valor_id FROM observacion", l => (Obra: l.GetInt32(0), Valor: l.GetInt32(1)))
            .GroupBy(o => o.Obra)
            .ToDictionary(g => g.Key, g => g.Select(o => o.Valor).OrderBy(v => posicion.GetValueOrDefault(v, int.MaxValue)).ToList());
    }

    public static List<T> Filas<T>(SqliteConnection c, string sql, Func<SqliteDataReader, T> leer, params (string Nombre, object Valor)[] parametros)
    {
        using var comando = c.CreateCommand();
        comando.CommandText = sql;
        foreach (var (nombre, valor) in parametros)
            comando.Parameters.AddWithValue(nombre, valor);
        using var lector = comando.ExecuteReader();
        var filas = new List<T>();
        while (lector.Read())
            filas.Add(leer(lector));
        return filas;
    }
}

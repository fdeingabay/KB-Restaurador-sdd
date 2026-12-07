using KbRestaurador.Dominio;
using KbRestaurador.Externos.Atlas;
using KbRestaurador.Infrastructure;
using Microsoft.Data.Sqlite;

namespace KbRestaurador.Features.Ingesta;

/// <summary>Lo descargado y validado, con la fila de <c>recurso</c> de la que sale cada parte.</summary>
internal sealed record DescargaCompleta(
    IReadOnlyList<FacetaAtlas> Facetas,
    long RecursoFilters,
    IReadOnlyList<SeccionAtlas> Catalogo,
    long RecursoCatalogo,
    IReadOnlyList<BusquedaDescargada> Busquedas);

/// <summary>Especímenes que tienen un valor, según su búsqueda.</summary>
internal sealed record BusquedaDescargada(int IdValor, long Recurso, IReadOnlyList<int> Especimenes);

/// <summary>
/// Carga de la instantánea (research R-06): en una sola transacción inserta facetas, valores,
/// secciones, tipos, procesos, especímenes y matriz, cada fila con <c>instantanea_id</c> y
/// <c>recurso_id</c>, con los nombres tal como llegaron, y marca la instantánea como completa
/// (FR-005, FR-010).
/// </summary>
internal static class CargaInstantanea
{
    private const int IdInstantanea = 1;

    public static Resultado Cargar(BaseDeDatos baseDeDatos, DescargaCompleta descarga, DateTimeOffset completadaEn) =>
        baseDeDatos.Guardar((conexion, transaccion) =>
        {
            var faceta = Preparar(conexion, transaccion,
                "INSERT INTO faceta (id, instantanea_id, recurso_id, nombre, orden) VALUES ($id, $inst, $rec, $nombre, $orden)");
            var valor = Preparar(conexion, transaccion,
                "INSERT INTO valor (id, faceta_id, instantanea_id, recurso_id, nombre, orden) VALUES ($id, $padre, $inst, $rec, $nombre, $orden)");
            var seccion = Preparar(conexion, transaccion,
                "INSERT INTO seccion (id, instantanea_id, recurso_id, nombre, orden) VALUES ($id, $inst, $rec, $nombre, $orden)");
            var tipo = Preparar(conexion, transaccion,
                "INSERT INTO tipo (id, seccion_id, instantanea_id, recurso_id, nombre, orden) VALUES ($id, $padre, $inst, $rec, $nombre, $orden)");
            var proceso = Preparar(conexion, transaccion,
                "INSERT INTO proceso (id, tipo_id, instantanea_id, recurso_id, nombre, orden) VALUES ($id, $padre, $inst, $rec, $nombre, $orden)");
            var especimen = Preparar(conexion, transaccion,
                "INSERT INTO especimen (id, proceso_id, instantanea_id, recurso_id, nombre, orden) VALUES ($id, $padre, $inst, $rec, $nombre, $orden)");
            using var matriz = Preparar(conexion, transaccion,
                "INSERT INTO matriz (valor_id, especimen_id, instantanea_id, recurso_id) VALUES ($padre, $id, $inst, $rec)");
            using var completar = Preparar(conexion, transaccion,
                "UPDATE instantanea SET estado = 'completa', completada_en = $nombre WHERE id = $inst");

            using (faceta)
            using (valor)
            {
                for (var i = 0; i < descarga.Facetas.Count; i++)
                {
                    var f = descarga.Facetas[i];
                    Insertar(faceta, f.Id, null, descarga.RecursoFilters, f.Nombre, i);
                    for (var j = 0; j < f.Valores.Count; j++)
                        Insertar(valor, f.Valores[j].Id, f.Id, descarga.RecursoFilters, f.Valores[j].Nombre, j);
                }
            }

            using (seccion)
            using (tipo)
            using (proceso)
            using (especimen)
            {
                var catalogo = descarga.RecursoCatalogo;
                for (var a = 0; a < descarga.Catalogo.Count; a++)
                {
                    var s = descarga.Catalogo[a];
                    Insertar(seccion, s.Id, null, catalogo, s.Nombre, a);
                    for (var b = 0; b < s.Tipos.Count; b++)
                    {
                        var t = s.Tipos[b];
                        Insertar(tipo, t.Id, s.Id, catalogo, t.Nombre, b);
                        for (var c = 0; c < t.Procesos.Count; c++)
                        {
                            var p = t.Procesos[c];
                            Insertar(proceso, p.Id, t.Id, catalogo, p.Nombre, c);
                            for (var d = 0; d < p.Especimenes.Count; d++)
                                Insertar(especimen, p.Especimenes[d].Id, p.Id, catalogo, p.Especimenes[d].Nombre, d);
                        }
                    }
                }
            }

            foreach (var busqueda in descarga.Busquedas)
            foreach (var idEspecimen in busqueda.Especimenes)
                Insertar(matriz, idEspecimen, busqueda.IdValor, busqueda.Recurso, null, null);

            Insertar(completar, null, null, null, completadaEn.ToString("O"), null);
        });

    private static SqliteCommand Preparar(SqliteConnection conexion, SqliteTransaction transaccion, string sql)
    {
        var comando = conexion.CreateCommand();
        comando.Transaction = transaccion;
        comando.CommandText = sql;
        foreach (var nombre in new[] { "$id", "$padre", "$inst", "$rec", "$nombre", "$orden" })
            if (sql.Contains(nombre, StringComparison.Ordinal))
                comando.Parameters.Add(new SqliteParameter(nombre, null));
        comando.Prepare();
        return comando;
    }

    private static void Insertar(SqliteCommand comando, int? id, int? padre, long? recurso, string? nombre, int? orden)
    {
        Asignar(comando, "$id", id);
        Asignar(comando, "$padre", padre);
        Asignar(comando, "$inst", IdInstantanea);
        Asignar(comando, "$rec", recurso);
        Asignar(comando, "$nombre", nombre);
        Asignar(comando, "$orden", orden);
        comando.ExecuteNonQuery();
    }

    private static void Asignar(SqliteCommand comando, string nombre, object? valor)
    {
        if (comando.Parameters.Contains(nombre))
            comando.Parameters[nombre].Value = valor ?? DBNull.Value;
    }
}

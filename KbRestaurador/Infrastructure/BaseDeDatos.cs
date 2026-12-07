using KbRestaurador.Dominio;
using Microsoft.Data.Sqlite;

namespace KbRestaurador.Infrastructure;

/// <summary>
/// Base <c>kb.sqlite</c> en WAL con <c>synchronous=FULL</c>; una transacción por guardado
/// (research R-07; FR-037, FR-038).
/// </summary>
public sealed class BaseDeDatos : IDisposable
{
    public BaseDeDatos(string rutaDatos)
    {
        _ = rutaDatos;
        throw new NotImplementedException();
    }

    public T Leer<T>(Func<SqliteConnection, T> consulta) => throw new NotImplementedException();

    public Resultado Guardar(Action<SqliteConnection, SqliteTransaction> escritura) => throw new NotImplementedException();

    public void Dispose() => throw new NotImplementedException();
}

using KbRestaurador.Dominio;

namespace KbRestaurador.Infrastructure;

/// <summary>Hash y tamaño de un recurso guardado.</summary>
public sealed record RecursoGuardado(string Sha256, long Tamano);

/// <summary>Recursos crudos en <c>recursos/&lt;sha256&gt;.json</c> (research R-05; FR-004).</summary>
public sealed class AlmacenRecursos
{
    public AlmacenRecursos(string rutaRecursos)
    {
        _ = rutaRecursos;
    }

    public Resultado<RecursoGuardado> Guardar(byte[] contenido) => throw new NotImplementedException();

    public void Limpiar(IEnumerable<string> hashesConFila) => throw new NotImplementedException();

    public void BorrarTodo() => throw new NotImplementedException();
}

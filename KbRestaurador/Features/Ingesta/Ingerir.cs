using KbRestaurador.Externos.Atlas;
using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Ingesta;

/// <summary>
/// Descarga los recursos del Atlas, los guarda con su hash y carga la instantánea (FR-001 a FR-010).
/// </summary>
public sealed class Ingerir
{
    public Ingerir(BaseDeDatos baseDeDatos, AlmacenRecursos almacen, ClienteAtlas cliente, TimeProvider reloj)
    {
        _ = (baseDeDatos, almacen, cliente, reloj);
    }

    public Task<FinDeIngesta> Ejecutar(IProgress<ProgresoIngesta>? progreso, CancellationToken ct) =>
        throw new NotImplementedException();
}

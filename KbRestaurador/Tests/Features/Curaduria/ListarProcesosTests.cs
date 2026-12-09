using KbRestaurador.Features.Curaduria;
using KbRestaurador.Infrastructure;
using KbRestaurador.Tests.Soporte;

namespace KbRestaurador.Tests.Features.Curaduria;

/// <summary>Lista de procesos agrupada por sección, en el orden del catálogo (FR-024, FR-025).</summary>
public sealed class ListarProcesosTests : IDisposable
{
    private readonly ConstructorDeBase _constructor = new();

    public void Dispose() => _constructor.Dispose();

    [Fact]
    public void Sin_busqueda_ni_filtro_devuelve_todos_los_procesos_por_seccion_en_el_orden_del_catalogo()
    {
        // El orden de las llamadas es el del catálogo; ni el id ni el nombre lo determinan.
        _constructor
            .ConProceso(40, "Zeta", "Photographic", "Prints")
            .ConProceso(41, "Alfa", "Pre-Photographic", "Drawings")
            .ConProceso(42, "Beta", "Photographic", "Prints")
            .ConProceso(43, "Gamma", "Pre-Photographic", "Engravings")
            .ConProceso(44, "Delta", "Photographic", "Negatives")
            .Construir();

        var lista = new ListarProcesos(_constructor.Base).Ejecutar("", soloAcervo: false);

        Assert.Equal(
        [
            ("Photographic", new[] { (40, "Zeta"), (42, "Beta"), (44, "Delta") }),
            ("Pre-Photographic", new[] { (41, "Alfa"), (43, "Gamma") }),
        ], lista.Select(s => (s.Nombre, s.Procesos.Select(p => (p.Id, p.Nombre)).ToArray())));
    }

    [Fact]
    public void Incluye_los_procesos_sin_especimenes()
    {
        _constructor.ConEjemplo().Construir();

        var lista = new ListarProcesos(_constructor.Base).Ejecutar("", soloAcervo: false);

        Assert.Equal(
            [ConstructorDeBase.Ejemplo.Albumina, ConstructorDeBase.Ejemplo.Platino, ConstructorDeBase.Ejemplo.ProcesoSinEspecimenes],
            lista.SelectMany(s => s.Procesos).Select(p => p.Id));
    }

    [Fact]
    public void Sin_instantanea_devuelve_la_lista_vacia()
    {
        Assert.Empty(new ListarProcesos(_constructor.Base).Ejecutar("", soloAcervo: false));
    }

    [Fact]
    public void Con_la_instantanea_en_curso_devuelve_la_lista_vacia()
    {
        _constructor.ConEjemplo().Construir();
        Assert.True(_constructor.Base.Guardar((c, t) =>
        {
            using var comando = c.CreateCommand();
            comando.Transaction = t;
            comando.CommandText = "UPDATE instantanea SET estado = 'en_curso', completada_en = NULL";
            comando.ExecuteNonQuery();
        }).EsExito);

        Assert.Empty(new ListarProcesos(_constructor.Base).Ejecutar("", soloAcervo: false));
    }
}

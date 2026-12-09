using System.IO;
using KbRestaurador.Dominio;
using KbRestaurador.Features.Curaduria;
using KbRestaurador.Features.Validacion;
using KbRestaurador.Features.Vocabulario;
using KbRestaurador.Infrastructure;
using KbRestaurador.Tests.Soporte;
using Ejemplo = KbRestaurador.Tests.Soporte.ConstructorDeBase.Ejemplo;

namespace KbRestaurador.Tests.Infrastructure;

/// <summary>
/// Cada dato guardado sobrevive a un corte de energía (AC-46, FR-038): se copia la base con la
/// conexión abierta, como la deja un corte, y la copia los tiene todos.
/// </summary>
public sealed class DurabilidadTests : IDisposable
{
    private static readonly int SoporteA = Ejemplo.Valor(31, 1);
    private static readonly int BrilloA = Ejemplo.Valor(7, 1);

    private readonly ConstructorDeBase _constructor = new();
    private readonly CarpetaTemporal _copia = new();

    public DurabilidadTests()
    {
        _constructor.ConEjemplo().Construir();
    }

    public void Dispose()
    {
        _constructor.Dispose();
        _copia.Dispose();
    }

    [Fact]
    [Trait("AC", "AC-46")]
    public void Tras_un_corte_se_conservan_afirmacion_termino_marca_obra_y_ultimo_proceso()
    {
        var baseDeDatos = _constructor.Base;
        Assert.True(new GuardarAfirmacion(baseDeDatos)
            .Ejecutar(Ejemplo.Platino, SoporteA, Clasificacion.Excluyente, new Fuente.Criterio("Nunca sobre papel")).EsExito);
        Assert.True(new GuardarTermino(baseDeDatos).Ejecutar(SoporteA, "Papel").EsExito);
        Assert.True(new MarcarAcervo(baseDeDatos).Ejecutar(Ejemplo.Platino, presente: true).EsExito);
        var obra = new GuardarObra(baseDeDatos).Ejecutar(new ObraEditada(null, "INV-001", Ejemplo.Albumina, [SoporteA, BrilloA]));
        Assert.True(obra.EsExito);
        new AbrirFicha(baseDeDatos).Ejecutar(Ejemplo.Platino);

        // Corte: la conexión sigue abierta; se copia lo que está en el disco.
        foreach (var archivo in new[] { "kb.sqlite", "kb.sqlite-wal", "kb.sqlite-shm" })
            CopiarAbierto(Path.Combine(_constructor.RutaDatos, archivo), Path.Combine(_copia.Ruta, archivo));

        using var copia = new BaseDeDatos(_copia.Ruta);
        Assert.Equal(new PantallaDeInicio.Ficha(Ejemplo.Platino), new PantallaInicial(copia).Ejecutar());
        var ficha = new AbrirFicha(copia).Ejecutar(Ejemplo.Platino);
        var fila = ficha.Vistas.SelectMany(v => v.Facetas).SelectMany(f => f.Filas).Single(f => f.IdValor == SoporteA);
        Assert.Equal(new AfirmacionVigente(Clasificacion.Excluyente, new Fuente.Criterio("Nunca sobre papel")), fila.Afirmacion);
        Assert.Equal("Papel", fila.TerminoEspanol);
        Assert.True(ficha.EnAcervo);
        var leida = new LeerObra(copia).Ejecutar(obra.Valor);
        Assert.Equal(("INV-001", Ejemplo.Albumina), (leida.Identificador, leida.IdProceso));
        Assert.Equal([SoporteA, BrilloA], leida.Valores);
    }

    private static void CopiarAbierto(string origen, string destino)
    {
        if (!File.Exists(origen))
            return;

        using var lectura = new FileStream(origen, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var escritura = new FileStream(destino, FileMode.CreateNew, FileAccess.Write);
        lectura.CopyTo(escritura);
    }
}

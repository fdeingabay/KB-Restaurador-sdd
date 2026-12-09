using System.IO;
using KbRestaurador.Features.Curaduria;
using KbRestaurador.Infrastructure;
using KbRestaurador.Tests.Soporte;
using Ejemplo = KbRestaurador.Tests.Soporte.ConstructorDeBase.Ejemplo;

namespace KbRestaurador.Tests.Features.Curaduria;

/// <summary>Qué se abre al iniciar: la última ficha o la pantalla principal (FR-025).</summary>
public sealed class PantallaInicialTests : IDisposable
{
    private readonly ConstructorDeBase _constructor = new();

    public void Dispose() => _constructor.Dispose();

    [Fact]
    [Trait("AC", "AC-32")]
    public void Si_nunca_se_abrio_una_ficha_es_la_principal()
    {
        _constructor.ConEjemplo().Construir();

        Assert.Equal(new PantallaDeInicio.Principal(), new PantallaInicial(_constructor.Reabrir()).Ejecutar());
    }

    [Fact]
    [Trait("AC", "AC-31")]
    public void Tras_abrir_una_ficha_y_cerrar_normalmente_es_esa_ficha()
    {
        _constructor.ConEjemplo().Construir();
        new AbrirFicha(_constructor.Base).Ejecutar(Ejemplo.Platino);
        new AbrirFicha(_constructor.Base).Ejecutar(Ejemplo.Albumina);

        Assert.Equal(new PantallaDeInicio.Ficha(Ejemplo.Albumina), new PantallaInicial(_constructor.Reabrir()).Ejecutar());
    }

    [Fact]
    [Trait("AC", "AC-31")]
    public void Tras_abrir_una_ficha_y_un_corte_es_esa_ficha()
    {
        _constructor.ConEjemplo().Construir();
        new AbrirFicha(_constructor.Base).Ejecutar(Ejemplo.Albumina);

        // Copia de los archivos con la conexión abierta: lo que quedaría tras un corte de luz.
        using var copia = new CarpetaTemporal();
        foreach (var archivo in new[] { "kb.sqlite", "kb.sqlite-wal", "kb.sqlite-shm" })
            Copiar(Path.Combine(_constructor.RutaDatos, archivo), Path.Combine(copia.Ruta, archivo));

        using var baseCopiada = new BaseDeDatos(copia.Ruta);
        Assert.Equal(new PantallaDeInicio.Ficha(Ejemplo.Albumina), new PantallaInicial(baseCopiada).Ejecutar());
    }

    [Fact]
    public void Sin_instantanea_es_la_principal()
    {
        Assert.Equal(new PantallaDeInicio.Principal(), new PantallaInicial(_constructor.Base).Ejecutar());
    }

    [Fact]
    public void Con_la_instantanea_en_curso_es_la_principal_aunque_haya_un_ultimo_proceso()
    {
        _constructor.ConEjemplo().Construir();
        new AbrirFicha(_constructor.Base).Ejecutar(Ejemplo.Albumina);
        Assert.True(_constructor.Base.Guardar((c, t) =>
        {
            using var comando = c.CreateCommand();
            comando.Transaction = t;
            comando.CommandText = "UPDATE instantanea SET estado = 'en_curso', completada_en = NULL";
            comando.ExecuteNonQuery();
        }).EsExito);

        Assert.Equal(new PantallaDeInicio.Principal(), new PantallaInicial(_constructor.Base).Ejecutar());
    }

    private static void Copiar(string origen, string destino)
    {
        if (!File.Exists(origen))
            return;

        using var lectura = new FileStream(origen, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var escritura = new FileStream(destino, FileMode.CreateNew, FileAccess.Write);
        lectura.CopyTo(escritura);
    }
}

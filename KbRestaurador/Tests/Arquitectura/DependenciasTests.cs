using System.Reflection;
using NetArchTest.Rules;

namespace KbRestaurador.Tests.Arquitectura;

/// <summary>
/// Reglas de dependencia de AGENTS.md (constitución VIII), una por fila de la tabla,
/// más la red mínima (research R-14) y la prohibición del registro (constitución X).
/// </summary>
public class DependenciasTests
{
    private const string Raiz = "KbRestaurador";
    private const string UI = Raiz + ".UI";
    private const string Features = Raiz + ".Features";
    private const string Dominio = Raiz + ".Dominio";
    private const string Infrastructure = Raiz + ".Infrastructure";
    private const string Externos = Raiz + ".Externos";
    private const string ExternosAtlas = Externos + ".Atlas";

    private static readonly string[] Slices = ["Ingesta", "Vocabulario", "Curaduria", "Validacion", "Atribucion"];

    private static readonly Assembly App = typeof(KbRestaurador.App).Assembly;

    [Fact]
    public void UI_no_depende_de_Infrastructure_ni_de_Externos()
    {
        var resultado = Types.InAssembly(App)
            .That().ResideInNamespace(UI)
            .ShouldNot().HaveDependencyOnAny(Infrastructure, Externos)
            .GetResult();

        AfirmarCumple(resultado);
    }

    [Fact]
    public void Features_no_depende_de_UI()
    {
        var resultado = Types.InAssembly(App)
            .That().ResideInNamespace(Features)
            .ShouldNot().HaveDependencyOn(UI)
            .GetResult();

        AfirmarCumple(resultado);
    }

    public static TheoryData<string> SlicesDeFeatures() => new(Slices);

    [Theory]
    [MemberData(nameof(SlicesDeFeatures))]
    public void Una_feature_no_depende_de_otra(string slice)
    {
        var otras = Slices.Where(s => s != slice).Select(s => $"{Features}.{s}").ToArray();

        var resultado = Types.InAssembly(App)
            .That().ResideInNamespace($"{Features}.{slice}")
            .ShouldNot().HaveDependencyOnAny(otras)
            .GetResult();

        AfirmarCumple(resultado);
    }

    [Fact]
    public void Dominio_no_depende_de_otros_namespaces_de_la_app()
    {
        var resultado = Types.InAssembly(App)
            .That().ResideInNamespace(Dominio)
            .ShouldNot().HaveDependencyOnAny(UI, Features, Infrastructure, Externos)
            .GetResult();

        AfirmarCumple(resultado);
    }

    [Fact]
    public void Dominio_no_usa_SQLite_HTTP_disco_ni_WPF()
    {
        var resultado = Types.InAssembly(App)
            .That().ResideInNamespace(Dominio)
            .ShouldNot().HaveDependencyOnAny("Microsoft.Data.Sqlite", "System.Net.Http", "System.IO", "System.Windows")
            .GetResult();

        AfirmarCumple(resultado);
    }

    [Theory]
    [InlineData(Infrastructure)]
    [InlineData(Externos)]
    public void Infrastructure_y_Externos_no_dependen_de_UI_ni_de_Features(string capa)
    {
        var resultado = Types.InAssembly(App)
            .That().ResideInNamespace(capa)
            .ShouldNot().HaveDependencyOnAny(UI, Features)
            .GetResult();

        AfirmarCumple(resultado);
    }

    [Fact]
    public void Solo_Externos_Atlas_usa_System_Net_Http()
    {
        var resultado = Types.InAssembly(App)
            .That().DoNotResideInNamespace(ExternosAtlas)
            .ShouldNot().HaveDependencyOn("System.Net.Http")
            .GetResult();

        AfirmarCumple(resultado);
    }

    [Fact]
    public void Ningun_namespace_usa_Microsoft_Win32()
    {
        var resultado = Types.InAssembly(App)
            .ShouldNot().HaveDependencyOn("Microsoft.Win32")
            .GetResult();

        AfirmarCumple(resultado);
    }

    private static void AfirmarCumple(NetArchTest.Rules.TestResult resultado) =>
        Assert.True(
            resultado.IsSuccessful,
            "Tipos que violan la regla: " + string.Join(", ", resultado.FailingTypeNames ?? []));
}

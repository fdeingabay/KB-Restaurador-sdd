using KbRestaurador.Dominio;
using KbRestaurador.Tests.Soporte;

namespace KbRestaurador.Tests.Fixtures.Validacion;

/// <summary>
/// Conjunto de control de AC-37 armado a mano: siete procesos, sus afirmaciones (con fuente Atlas y
/// criterio) y siete obras, con el resultado, los candidatos con puesto y los descartes esperados
/// escritos al lado de cada obra.
/// </summary>
/// <remarks>
/// <para>Cobertura (AC-37, AC-38): descarte por un excluyente en Objeto (A-001, Ambrotype por Paper),
/// en Superficie (A-001, Salted Paper por Glossy) y en Magnificación (A-002, Albumen por Resin);
/// varios valores en una faceta (A-002 y C-001: Fibers y Resin); facetas no observadas (todas las
/// obras); valor sin datos (A-002: Resin para Salted Paper); desempate por posibles (B-010: Platinum
/// 2-1 antes que Salted Paper 2-0); empate en el primer lugar con puestos 1, 1, 3 y nombres de la A
/// a la Z (B-011); obra sin candidatos (C-001); proceso descartado por dos observaciones (A-002
/// Ambrotype, C-001 Albumen, C-002 Salted Paper); candidatos con 0 y 0 (Collotype, Cyanotype); un
/// proceso fuera del acervo que gana (Cyanotype en B-010 y D-001).</para>
/// <para>Un proceso sin ninguna afirmación nunca se descarta, así que no puede convivir con una obra
/// sin candidatos: ese caso está en <c>ReglaDeDecisionTests</c>.</para>
/// <para>Valores (faceta): Paper, Glass, Metal (31 Soporte); Brown, Blue (35 Color); Matte, Glossy
/// (7 Brillo); Fibers, Resin (15 Estructura). Las obras listan sus valores en el orden de la ficha.</para>
/// </remarks>
public static class ConjuntoAc37
{
    public const int Paper = 3101;
    public const int Glass = 3102;
    public const int Metal = 3103;
    public const int Brown = 3501;
    public const int Blue = 3502;
    public const int Matte = 701;
    public const int Glossy = 702;
    public const int Fibers = 1501;
    public const int Resin = 1502;

    public const int Albumen = 101;
    public const int SaltedPaper = 102;
    public const int Platinum = 103;
    public const int Ambrotype = 104;
    public const int Tintype = 105;
    public const int Collotype = 106;
    public const int Cyanotype = 107;

    private const Clasificacion T = Clasificacion.Tipico;
    private const Clasificacion P = Clasificacion.Posible;
    private const Clasificacion X = Clasificacion.Excluyente;

    private static readonly Fuente Atlas = new Fuente.Atlas();

    /// <summary>Valores importados, en el orden de <c>filters</c> dentro de cada faceta.</summary>
    public static readonly IReadOnlyList<(int Faceta, ValorObservado Valor)> Valores =
    [
        (31, new(Paper, "Paper")),
        (31, new(Glass, "Glass")),
        (31, new(Metal, "Metal")),
        (35, new(Brown, "Brown")),
        (35, new(Blue, "Blue")),
        (7, new(Matte, "Matte")),
        (7, new(Glossy, "Glossy")),
        (15, new(Fibers, "Fibers")),
        (15, new(Resin, "Resin")),
    ];

    /// <summary>Procesos con su sección y tipo, en el orden del catálogo.</summary>
    public static readonly IReadOnlyList<(ProcesoDeRegla Proceso, string Seccion, string Tipo)> ProcesosDelCatalogo =
    [
        (new(Albumen, "Albumen"), "Photographic", "Prints"),
        (new(SaltedPaper, "Salted Paper"), "Photographic", "Prints"),
        (new(Platinum, "Platinum"), "Photographic", "Prints"),
        (new(Cyanotype, "Cyanotype"), "Photographic", "Prints"),
        (new(Ambrotype, "Ambrotype"), "Photographic", "Cased"),
        (new(Tintype, "Tintype"), "Photographic", "Cased"),
        (new(Collotype, "Collotype"), "Photomechanical", "Prints"),
    ];

    public static IReadOnlyList<ProcesoDeRegla> Procesos => ProcesosDelCatalogo.Select(p => p.Proceso).ToList();

    /// <summary>Marcados en el acervo. Cyanotype no lo está y gana dos obras: la marca no interviene.</summary>
    public static readonly IReadOnlyList<int> EnAcervo = [Albumen, SaltedPaper, Platinum];

    public static readonly IReadOnlyList<AfirmacionDeRegla> Afirmaciones =
    [
        new(Albumen, Paper, T, Atlas),
        new(Albumen, Brown, T, new Fuente.Criterio("Tono cálido")),
        new(Albumen, Matte, P, new Fuente.Criterio(null)),
        new(Albumen, Glossy, P, Atlas),
        new(Albumen, Glass, X, new Fuente.Criterio("Nunca sobre vidrio")),
        new(Albumen, Resin, X, Atlas),

        new(SaltedPaper, Paper, T, Atlas),
        new(SaltedPaper, Brown, P, new Fuente.Criterio(null)),
        new(SaltedPaper, Matte, T, new Fuente.Criterio("Mate siempre")),
        new(SaltedPaper, Fibers, T, Atlas),
        new(SaltedPaper, Glossy, X, new Fuente.Criterio("Sin brillo")),
        new(SaltedPaper, Glass, X, Atlas),

        new(Platinum, Paper, T, Atlas),
        new(Platinum, Matte, T, new Fuente.Criterio(null)),
        new(Platinum, Blue, P, Atlas),
        new(Platinum, Metal, T, Atlas),
        new(Platinum, Glossy, T, new Fuente.Criterio(null)),
        new(Platinum, Glass, X, new Fuente.Criterio("No sobre vidrio")),

        new(Ambrotype, Glass, T, Atlas),
        new(Ambrotype, Glossy, P, new Fuente.Criterio(null)),
        new(Ambrotype, Paper, X, new Fuente.Criterio("Es sobre vidrio")),
        new(Ambrotype, Fibers, X, Atlas),

        new(Tintype, Metal, T, Atlas),
        new(Tintype, Glossy, T, new Fuente.Criterio(null)),
        new(Tintype, Paper, X, Atlas),
        new(Tintype, Glass, X, new Fuente.Criterio("Es sobre metal")),

        new(Collotype, Metal, X, Atlas),
        new(Collotype, Fibers, P, new Fuente.Criterio(null)),

        new(Cyanotype, Paper, T, Atlas),
        new(Cyanotype, Blue, T, new Fuente.Criterio("Azul de Prusia")),
        new(Cyanotype, Matte, T, new Fuente.Criterio(null)),
        new(Cyanotype, Resin, X, new Fuente.Criterio("Nunca RC")),
    ];

    /// <summary>Obras en el orden de la lista (por identificador).</summary>
    public static readonly IReadOnlyList<ObraAEvaluar> Obras =
    [
        Obra("A-001", Albumen, Paper, Brown, Glossy),
        Obra("A-002", SaltedPaper, Paper, Matte, Fibers, Resin),
        Obra("B-010", Platinum, Paper, Blue, Matte),
        Obra("B-011", Tintype, Metal, Glossy),
        Obra("C-001", Ambrotype, Glass, Metal, Fibers, Resin),
        Obra("C-002", Albumen, Glass, Glossy),
        Obra("D-001", Cyanotype, Blue),
    ];

    /// <summary>
    /// Lo calculado a mano. Candidato: "puesto nombre T[típicos] P[posibles]". Descartado: "nombre:
    /// valor excluyente (fuente)" por cada observación que lo descarta. Los descartados van de la A a la Z.
    /// </summary>
    public static readonly IReadOnlyList<ResultadoEsperado> Esperados =
    [
        // Albumen 2-1 queda primero solo. Salted Paper cae por Glossy (Superficie); Ambrotype y
        // Tintype por Paper (Objeto). Soporte tiene un valor; Estructura no se observó.
        new("A-001", Albumen, TipoDeResultado.MismoProceso,
            [
                "1 Albumen T[Paper, Brown] P[Glossy]",
                "2 Platinum T[Paper, Glossy] P[]",
                "3 Cyanotype T[Paper] P[]",
                "4 Collotype T[] P[]",
            ],
            [
                "Ambrotype: Paper excluyente (criterio: Es sobre vidrio)",
                "Salted Paper: Glossy excluyente (criterio: Sin brillo)",
                "Tintype: Paper excluyente (Atlas)",
            ]),

        // Dos valores en Estructura. Albumen y Cyanotype caen por Resin (Magnificación); Ambrotype
        // por dos observaciones. Resin no tiene afirmación para Salted Paper: sin datos, no suma.
        new("A-002", SaltedPaper, TipoDeResultado.MismoProceso,
            [
                "1 Salted Paper T[Paper, Matte, Fibers] P[]",
                "2 Platinum T[Paper, Matte] P[]",
                "3 Collotype T[] P[Fibers]",
            ],
            [
                "Albumen: Resin excluyente (Atlas)",
                "Ambrotype: Paper excluyente (criterio: Es sobre vidrio); Fibers excluyente (Atlas)",
                "Cyanotype: Resin excluyente (criterio: Nunca RC)",
                "Tintype: Paper excluyente (Atlas)",
            ]),

        // Cyanotype (fuera del acervo) gana; Platinum 2-1 desempata por posibles a Salted Paper 2-0.
        new("B-010", Platinum, TipoDeResultado.CandidatosQueLoContienen,
            [
                "1 Cyanotype T[Paper, Blue, Matte] P[]",
                "2 Platinum T[Paper, Matte] P[Blue]",
                "3 Salted Paper T[Paper, Matte] P[]",
                "4 Albumen T[Paper] P[Matte]",
                "5 Collotype T[] P[]",
            ],
            [
                "Ambrotype: Paper excluyente (criterio: Es sobre vidrio)",
                "Tintype: Paper excluyente (Atlas)",
            ]),

        // Empate 2-0 en el primer lugar: puestos 1, 1, 3, 3, 5, con nombres de la A a la Z.
        new("B-011", Tintype, TipoDeResultado.CandidatosQueLoContienen,
            [
                "1 Platinum T[Metal, Glossy] P[]",
                "1 Tintype T[Metal, Glossy] P[]",
                "3 Albumen T[] P[Glossy]",
                "3 Ambrotype T[] P[Glossy]",
                "5 Cyanotype T[] P[]",
            ],
            [
                "Collotype: Metal excluyente (Atlas)",
                "Salted Paper: Glossy excluyente (criterio: Sin brillo)",
            ]),

        // Ningún candidato: todos descartados, Albumen por dos observaciones.
        new("C-001", Ambrotype, TipoDeResultado.Incompatible,
            [],
            [
                "Albumen: Glass excluyente (criterio: Nunca sobre vidrio); Resin excluyente (Atlas)",
                "Ambrotype: Fibers excluyente (Atlas)",
                "Collotype: Metal excluyente (Atlas)",
                "Cyanotype: Resin excluyente (criterio: Nunca RC)",
                "Platinum: Glass excluyente (criterio: No sobre vidrio)",
                "Salted Paper: Glass excluyente (Atlas)",
                "Tintype: Glass excluyente (criterio: Es sobre metal)",
            ]),

        // El dictaminado cae; quedan candidatos. Salted Paper cae por dos observaciones.
        new("C-002", Albumen, TipoDeResultado.Incompatible,
            [
                "1 Ambrotype T[Glass] P[Glossy]",
                "2 Collotype T[] P[]",
                "2 Cyanotype T[] P[]",
            ],
            [
                "Albumen: Glass excluyente (criterio: Nunca sobre vidrio)",
                "Platinum: Glass excluyente (criterio: No sobre vidrio)",
                "Salted Paper: Glass excluyente (Atlas); Glossy excluyente (criterio: Sin brillo)",
                "Tintype: Glass excluyente (criterio: Es sobre metal)",
            ]),

        // Una sola observación: cinco procesos empatan con 0 y 0 en el 3.º puesto.
        new("D-001", Cyanotype, TipoDeResultado.MismoProceso,
            [
                "1 Cyanotype T[Blue] P[]",
                "2 Platinum T[] P[Blue]",
                "3 Albumen T[] P[]",
                "3 Ambrotype T[] P[]",
                "3 Collotype T[] P[]",
                "3 Salted Paper T[] P[]",
                "3 Tintype T[] P[]",
            ],
            []),
    ];

    /// <summary>Mismo proceso 3 (42,9 %), candidatos 2 (28,6 %), incompatible 2 (28,6 %).</summary>
    public static readonly IReadOnlyList<CifraDeResultado> ResumenEsperado =
    [
        new(TipoDeResultado.MismoProceso, 3, 42.9m),
        new(TipoDeResultado.CandidatosQueLoContienen, 2, 28.6m),
        new(TipoDeResultado.Incompatible, 2, 28.6m),
    ];

    /// <summary>
    /// Carga todo en una base de <see cref="ConstructorDeBase"/>: valores, procesos (con un espécimen
    /// cada uno), afirmaciones, marcas de acervo y obras con sus observaciones.
    /// </summary>
    public static ConstructorDeBase Cargar(ConstructorDeBase constructor)
    {
        foreach (var (faceta, valor) in Valores)
            constructor.ConValor(faceta, valor.Id, valor.Nombre);
        foreach (var (proceso, seccion, tipo) in ProcesosDelCatalogo)
            constructor.ConProceso(proceso.Id, proceso.Nombre, seccion, tipo)
                .ConEspecimen(proceso.Id * 10, proceso.Id, $"{proceso.Nombre} 1");
        constructor.Construir();

        var resultado = constructor.Base.Guardar((c, t) =>
        {
            foreach (var a in Afirmaciones)
            {
                var atlas = a.Fuente is Fuente.Atlas;
                Ejecutar(c, t,
                    "INSERT INTO afirmacion (proceso_id, valor_id, clasificacion, fuente, justificacion, instantanea_id, recurso_id) " +
                    "VALUES ($p, $v, $c, $f, $j, $i, $r)",
                    ("$p", a.IdProceso), ("$v", a.IdValor), ("$c", Codigo(a.Clasificacion)),
                    ("$f", atlas ? "atlas" : "criterio"),
                    ("$j", (a.Fuente as Fuente.Criterio)?.Justificacion),
                    ("$i", atlas ? ConstructorDeBase.IdInstantanea : null),
                    ("$r", atlas ? constructor.RecursoDeBusqueda(a.IdValor) : null));
            }

            foreach (var proceso in EnAcervo)
                Ejecutar(c, t, "INSERT INTO marca_acervo (proceso_id) VALUES ($p)", ("$p", proceso));

            foreach (var obra in Obras)
            {
                Ejecutar(c, t, "INSERT INTO obra (identificador, proceso_id) VALUES ($i, $p)",
                    ("$i", obra.Identificador), ("$p", obra.IdProcesoDictaminado));
                foreach (var valor in obra.Valores)
                    Ejecutar(c, t,
                        "INSERT INTO observacion (obra_id, valor_id) " +
                        "VALUES ((SELECT id FROM obra WHERE identificador = $i), $v)",
                        ("$i", obra.Identificador), ("$v", valor.Id));
            }
        });

        if (!resultado.EsExito)
            throw new InvalidOperationException($"No se pudo cargar el conjunto de AC-37: {resultado.Mensaje}");
        return constructor;
    }

    /// <summary>Candidatos de un resultado en el formato de <see cref="Esperados"/>.</summary>
    public static string[] DescribirCandidatos(ResultadoObra resultado) =>
        resultado.Candidatos
            .Select(c => $"{c.Puesto} {c.Proceso.Nombre} T[{Nombres(c.Tipicos)}] P[{Nombres(c.Posibles)}]")
            .ToArray();

    /// <summary>Descartados de un resultado en el formato de <see cref="Esperados"/>.</summary>
    public static string[] DescribirDescartados(ResultadoObra resultado) =>
        resultado.Descartados
            .Select(d => $"{d.Proceso.Nombre}: " + string.Join("; ", d.Motivos.Select(m =>
                $"{m.Valor.Nombre} {Texto(m.Clasificacion)} ({Texto(m.Fuente)})")))
            .ToArray();

    private static ObraAEvaluar Obra(string identificador, int proceso, params int[] valores) =>
        new(identificador, proceso, valores.Select(v => Valores.Single(x => x.Valor.Id == v).Valor).ToList());

    private static string Nombres(IEnumerable<ValorObservado> valores) => string.Join(", ", valores.Select(v => v.Nombre));

    private static string Texto(Clasificacion clasificacion) => clasificacion switch
    {
        Clasificacion.Tipico => "típico",
        Clasificacion.Posible => "posible",
        _ => "excluyente",
    };

    private static string Texto(Fuente fuente) => fuente switch
    {
        Fuente.Atlas => "Atlas",
        Fuente.Criterio { Justificacion: null } => "criterio",
        Fuente.Criterio c => $"criterio: {c.Justificacion}",
        _ => throw new ArgumentOutOfRangeException(nameof(fuente)),
    };

    private static string Codigo(Clasificacion clasificacion) => clasificacion switch
    {
        Clasificacion.Tipico => "tipico",
        Clasificacion.Posible => "posible",
        _ => "excluyente",
    };

    private static void Ejecutar(
        Microsoft.Data.Sqlite.SqliteConnection conexion,
        Microsoft.Data.Sqlite.SqliteTransaction transaccion,
        string sql,
        params (string Nombre, object? Valor)[] parametros)
    {
        using var comando = conexion.CreateCommand();
        comando.Transaction = transaccion;
        comando.CommandText = sql;
        foreach (var (nombre, valor) in parametros)
            comando.Parameters.AddWithValue(nombre, valor ?? DBNull.Value);
        comando.ExecuteNonQuery();
    }
}

/// <summary>Resultado de una obra calculado a mano.</summary>
public sealed record ResultadoEsperado(
    string Identificador, int ProcesoDictaminado, TipoDeResultado Resultado, string[] Candidatos, string[] Descartados);

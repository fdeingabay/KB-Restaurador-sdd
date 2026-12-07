# Implementation Plan: Armador de Base de Conocimiento (MVP)

**Branch**: `001-armador-base-conocimiento` | **Date**: 2026-12-06 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/001-armador-base-conocimiento/spec.md` (deriva de
`docs/PRD.md`, PRD-002). Stack: el de `AGENTS.md`.

## Summary

Aplicación de escritorio WPF (.NET 10), portable y offline, con la que el restaurador descarga una
vez el Graphics Atlas a una instantánea propia (37 recursos crudos con su hash), clasifica los 1260
pares proceso-valor como típico, posible, excluyente o sin datos, siempre con fuente, y mide con un
conjunto de control si la base reproduce sus dictámenes. Todo se guarda en SQLite (WAL,
`synchronous=FULL`, una transacción por dato) dentro de una carpeta junto al `.exe`. La ingesta se
descarga recurso por recurso (reanudable) y se importa en una sola transacción al final; la regla
de decisión, la cobertura y las validaciones son funciones puras en `Dominio`.

## Technical Context

**Language/Version**: C# sobre .NET 10 (LTS); nullable habilitado, warnings como errores.

**Primary Dependencies**: WPF; `Microsoft.Data.Sqlite` (único paquete de la app). BCL: `HttpClient`,
`System.Text.Json`, `SHA256`, `TimeProvider`. Tests: `xunit.v3`, `xunit.runner.visualstudio`,
`Microsoft.NET.Test.Sdk`, `NetArchTest.Rules`, `Microsoft.Extensions.TimeProvider.Testing`
(versiones exactas fijadas al crear los proyectos).

**Storage**: SQLite en `datos/kb.sqlite` (junto al `.exe`) + recursos crudos en
`datos/recursos/<sha256>.json`. Ver [data-model.md](data-model.md) y
[contracts/carpeta-datos.md](contracts/carpeta-datos.md).

**Testing**: xUnit. Unitarios sobre `Dominio`; integración contra SQLite real en archivo y fixtures
del Atlas (reales del 2026-11-15 + sintéticos); test de arquitectura con `NetArchTest.Rules`;
guarda de rendimiento. Sin red. Escenarios manuales en [quickstart.md](quickstart.md).

**Target Platform**: Windows 11 x64, sin .NET instalado ni permisos de administrador; publicado
self-contained, single-file, ReadyToRun, con las DLL nativas junto al `.exe`.

**Project Type**: aplicación de escritorio (un proyecto WPF + un proyecto de tests).

**Performance Goals**: buscar proceso, abrir ficha y guardar afirmación < 500 ms p95 (AC-49);
pantalla inicial completa y respondiendo < 5 s desde el doble clic (AC-41). Ambos se miden en
la máquina del restaurador o, si no está disponible, en una de características iguales o menores;
la máquina usada se registra en la tabla de M-7 de [quickstart.md](quickstart.md) (T107).

**Constraints**: offline salvo la ingesta; durante la ingesta, solo los tres recursos del Atlas, de
a uno, ≥ 1 s entre pedidos, 30 s de tiempo de espera, ≤ 32 MiB por recurso; 0 conexiones fuera de
la ingesta; todo en una carpeta; ningún dato confirmado se pierde en un corte; interfaz en español.

**Scale/Scope**: 1 usuario; 9 facetas, 30 valores de vocabulario (+5 `Unknown`), 42 procesos, 232
especímenes, 1260 pares, ≥ 20 obras de control; 5 pantallas.

Sin NEEDS CLARIFICATION abiertos: todo quedó resuelto en [research.md](research.md). Las dos
decisiones de R-03 están confirmadas e incorporadas al PRD y a la spec: faceta de la tabla ausente
de `filters` → interrumpir (RF-34, AC-52); redirección o rechazo del pedido → corte (RF-06, AC-54).

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principio | Cómo lo cumple el diseño | Estado |
|---|---|---|
| I. Jerarquía de autoridad | Todo RF/AC trazado a la spec; nada fuera del PRD. El límite de tamaño y la clasificación de fallas los fija el plan porque el PRD lo delega. | ✅ |
| II. Nunca inventa ni especula | Nombres guardados tal como llegan; `Unknown` por comparación exacta; sin datos = ausencia de fila; ingesta que no cierra se interrumpe (R-03, R-06). | ✅ |
| III. Nada entra sin acción explícita | La ingesta nunca escribe en `afirmacion`; la ficha solo propone "N de M"; sin diálogos de confirmación extra. | ✅ |
| IV. Base viva, sin versionado | Afirmaciones y obras se editan y borran; sin historial; ejecución en memoria (FR-033); WAL + `synchronous=FULL`. | ✅ |
| V. Al servicio del restaurador | Mensajes en español sin jerga; cerrar en cualquier momento (la ingesta se retoma); ningún error pierde lo guardado. | ✅ |
| VI. Origen verificable | `fuente` obligatoria con `CHECK`; fuente Atlas apunta a instantánea y recurso; crudos con SHA-256; explicación de cada resultado. | ✅ |
| VII. Test primero, contra lo real | TDD; SQLite real en archivo; fixtures reales del Atlas; reloj y handler HTTP falsos (no dobles de persistencia); cada AC con test; los que solo admiten escenario manual, justificados en Complexity Tracking. | ✅ |
| VIII. Slices, dependencias hacia adentro | Layout de `AGENTS.md`; casos de uso llamados directo; reglas puras en `Dominio`; test de arquitectura. Raíz de composición en `App.xaml.cs` fuera de `UI`. | ✅ |
| IX. Código simple y explícito | Nombres de dominio en español; ADO.NET directo; MVVM a mano; errores visibles; nullable y warnings como errores. | ✅ |
| X. Seguridad proporcional | HTTPS a un solo host, sin redirecciones; validación de estructura, tipos y tamaño; SQL parametrizado; archivos nombrados por hash; nada fuera de `datos/`; un paquete en la app. | ✅ |

**Re-check post-diseño (Fase 1)**: sin violaciones. Puntos a vigilar en la implementación:

- Los slices leen las tablas de otros (p. ej. `Curaduria` lee `termino_espanol`): el esquema es de
  `Infrastructure` y es compartido; lo que se prohíbe es usar *clases* internas de otra feature.
- `TimeProvider` (BCL) se inyecta en la ingesta solo para el ritmo; no es una abstracción nueva.
- La constante `MEDICION` (quickstart M-7) no debe agregar ninguna función a la entrega.

## Project Structure

### Documentation (this feature)

```text
specs/001-armador-base-conocimiento/
├── spec.md
├── plan.md              # este archivo
├── research.md          # Fase 0
├── data-model.md        # Fase 1
├── quickstart.md        # Fase 1
├── contracts/           # Fase 1
│   ├── atlas.md         # entrada: los tres recursos del Atlas
│   ├── carpeta-datos.md # respaldo y portabilidad
│   ├── casos-de-uso.md  # lo que cada slice expone a la UI
│   └── pantallas.md     # contrato de la interfaz
├── checklists/
└── tasks.md             # Fase 2 (/speckit-tasks)
```

### Source Code (repository root)

```text
KbRestaurador/
├── KbRestaurador.slnx
├── Directory.Build.props           # Nullable, TreatWarningsAsErrors, LangVersion
├── KbRestaurador.csproj            # WinExe, net10.0-windows, UseWPF; <Compile Remove="Tests/**"> (y Page/None/Resource)
├── App.xaml / App.xaml.cs          # raíz de composición: bloqueo, carpeta, base, casos de uso
├── UI/
│   ├── Comun/                      # ObservableBase, ComandoRelevo, convertidores
│   ├── Principal/                  # MainWindow, lista de procesos, pantalla principal, error de arranque
│   ├── Curaduria/                  # ficha de proceso
│   └── Validacion/                 # conjunto de control, formulario de obra, reporte
├── Features/
│   ├── Ingesta/                    # EstadoIngesta, Ingerir, validación de consistencia, carga final
│   ├── Vocabulario/                # GuardarTermino
│   ├── Curaduria/                  # ListarProcesos, AbrirFicha, GuardarAfirmacion, RetirarAfirmacion, MarcarAcervo, PantallaInicial
│   ├── Validacion/                 # ListarObras, LeerObra, GuardarObra, BorrarObra, EjecutarConjunto
│   └── Atribucion/                 # LeerAtribucion
├── Dominio/                        # TablaDeFacetas, Clasificacion, Fuente, ReglaDeDecision, Resumen,
│                                   # Cobertura, Borrador, ValidacionObra, ValidacionAfirmacion, Resultado
├── Infrastructure/                 # CarpetaDatos (bloqueo, sondeo), BaseDeDatos (conexión, pragmas,
│                                   # transacción), Migraciones, AlmacenRecursos (hash, .tmp → final)
├── Externos/
│   └── Atlas/                      # ClienteAtlas (HttpClient), modelos crudos, lector JSON estricto
└── Tests/
    ├── KbRestaurador.Tests.csproj  # net10.0-windows; referencia a ../KbRestaurador.csproj
    ├── Dominio/
    ├── Features/                   # Ingesta/ Vocabulario/ Curaduria/ Validacion/ Atribucion/
    ├── Infrastructure/             # durabilidad, portabilidad, bloqueo, carpeta sin escritura
    ├── Arquitectura/
    ├── Rendimiento/
    ├── Soporte/                    # carpeta temporal, handler HTTP falso, constructores de bases de prueba
    └── Fixtures/
        ├── Atlas/Reales/           # copiados de KB-Restaurador-V2 con manifiesto.tsv
        ├── Atlas/Sinteticos/       # AC-01, AC-02, AC-52, AC-53, AC-55, AC-56
        └── Validacion/             # conjunto de AC-37 con resultados esperados
```

**Structure Decision**: un solo proyecto de app con subcarpetas por alcance y un proyecto de tests
anidado, tal como fija `AGENTS.md` (constitución VIII). Los namespaces siguen a las carpetas
(`KbRestaurador.Features.Ingesta`, etc.), que es lo que verifica el test de arquitectura.

## Orden de construcción

Sigue la Prioridad de Entrega del PRD; los RNF valen desde la tanda 1.

1. **Base** (sin RF propio): soluciones y proyectos, `Directory.Build.props`, test de arquitectura,
   `CarpetaDatos`, `BaseDeDatos`, migraciones, bloqueo y sondeo (FR-035, FR-037, FR-038).
2. **Tanda 1 — base cargable**: ingesta sin reanudación ni progreso visible (tras un corte, el siguiente intento empieza de cero
   hasta la tanda 3) (FR-001 a FR-005,
   FR-007, FR-007a, FR-009 a FR-011); vocabulario (FR-012, FR-013); curaduría sin cobertura, acervo
   ni búsqueda (FR-014 a FR-020, FR-025); atribución (FR-034); UI mínima.
3. **Tanda 2 — medición**: conjunto de control y ejecución (FR-026 a FR-033).
4. **Tanda 3 — apoyo a la carga**: reanudación y progreso (FR-006, FR-008), cobertura, acervo y
   búsqueda (FR-021 a FR-024), rendimiento (AC-49).
5. **Entrega**: publicación, `dotnet list package --vulnerable`, escenarios manuales M-1 a M-7.

Nota: el diseño de descarga en dos fases (R-06) ya deja los recursos con fila desde la tanda 1;
la tanda 3 agrega la reanudación sobre esa base sin rehacerla.

## Complexity Tracking

| Desvío | Por qué hace falta | Alternativa más simple descartada |
|---|---|---|
| Constitución VII ("cada AC tiene al menos un test"): AC-15 (interfaz), AC-41, AC-42, AC-43, AC-47 y FR-039 se verifican solo con los escenarios manuales M-3, M-4, M-5 y M-7 de [quickstart.md](quickstart.md), que T107 ejecuta y registra. | Dependen de la interfaz real, del `.exe` publicado, de una máquina limpia o de la red física. La UI no tiene tests porque es delgada (VII). Lo que sí se automatiza queda cubierto: los datos de AC-15 (T045), la guarda de rendimiento de AC-49 (T085) y que solo `Externos.Atlas` use HTTP (T007). | Tests de UI automatizados (por ejemplo, FlaUI): agregan una dependencia y ceremonia (VIII, X) para verificar textos y tiempos que un escenario manual cubre igual. |

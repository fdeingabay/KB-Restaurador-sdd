---

description: "Lista de tareas del Armador de Base de Conocimiento (MVP)"
---

# Tasks: Armador de Base de Conocimiento (MVP)

**Input**: documentos de diseño en `specs/001-armador-base-conocimiento/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md)

**Tests**: obligatorios. `AGENTS.md` y la constitución (VII) piden TDD estricto: cada historia
empieza por sus tests, se corren para verlos fallar y recién después se implementa, **sin modificar
los tests**. Si para compilar hace falta, se agrega solo la firma de la API con cuerpos que lanzan
`NotImplementedException`. Si un test parece estar mal, se avisa antes de tocarlo.

**Organization**: por historia de usuario de la spec (US1 a US5), en el orden de la Prioridad de
Entrega del PRD (tanda 1 → 2 → 3).

## Format: `[ID] [P?] [Story] Description`

- **[P]**: se puede hacer en paralelo (otro archivo, sin depender de tareas incompletas).
- **[Story]**: historia a la que pertenece (US1 … US5).
- Todas las rutas son relativas a la raíz del repositorio.

## Convenciones para todas las tareas

- Los comandos `dotnet` se corren en **PowerShell nativo de Windows**, no en WSL (WPF solo corre en
  Windows), desde la raíz del repositorio: `dotnet test KbRestaurador/KbRestaurador.slnx`.
- Namespaces = carpetas: `KbRestaurador.Dominio`, `KbRestaurador.Infrastructure`,
  `KbRestaurador.Externos.Atlas`, `KbRestaurador.Features.<Slice>`, `KbRestaurador.UI.<Feature>`;
  los tests, `KbRestaurador.Tests.<Carpeta>`.
- Nombres de dominio en español, como en el PRD (constitución IX). Nombres del Atlas, tal como
  llegan.
- SQL siempre parametrizado; una transacción por dato guardado (FR-038); nada se escribe fuera de
  `datos/` (FR-037).
- Mensajes al restaurador en español, sin jerga; el detalle técnico (código HTTP, ruta JSON) va
  entre paréntesis al final (contracts/pantallas.md).
- Los tests de integración usan SQLite real en archivo dentro de una carpeta temporal por test
  (`Tests/Soporte/CarpetaTemporal.cs`), nunca dobles de persistencia, y ninguno usa red.
- Una tarea "Ver fallar" significa: agregar las firmas mínimas (cuerpos con
  `NotImplementedException`) para que compile, correr `dotnet test` y comprobar que los tests
  nuevos fallan por la razón esperada (no por compilación).

---

## Phase 1: Setup (infraestructura compartida)

**Purpose**: solución, proyectos y fixtures, según el layout de `AGENTS.md` y el plan.

- [X] T001 Crear `KbRestaurador/KbRestaurador.slnx` y `KbRestaurador/KbRestaurador.csproj` (`OutputType=WinExe`, `TargetFramework=net10.0-windows`, `UseWPF=true`, `RootNamespace=KbRestaurador`, paquete `Microsoft.Data.Sqlite` con versión exacta fijada) con `<Compile Remove="Tests/**" />`, `<Page Remove="Tests/**" />`, `<None Remove="Tests/**" />` y `<Resource Remove="Tests/**" />`; propiedades de publicación de research R-10: `PublishReadyToRun=true`, `IncludeNativeLibrariesForSelfExtract=false`, `DebugType=embedded` en Release, sin trimming; y `App.xaml` / `App.xaml.cs` mínimos (namespace `KbRestaurador`) para que compile
- [X] T002 [P] Crear `KbRestaurador/Directory.Build.props` con `Nullable=enable`, `TreatWarningsAsErrors=true`, `LangVersion=latest` e `ImplicitUsings=enable`
- [X] T003 Crear `KbRestaurador/Tests/KbRestaurador.Tests.csproj` (`net10.0-windows`, `UseWPF=true`, `ProjectReference` a `../KbRestaurador.csproj`) con paquetes de versión exacta fijada: `xunit.v3`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `NetArchTest.Rules`, `Microsoft.Extensions.TimeProvider.Testing`; incluir `Fixtures/**` con `CopyToOutputDirectory=PreserveNewest`; agregarlo a `KbRestaurador/KbRestaurador.slnx`
- [X] T004 [P] Copiar los 37 recursos reales y `manifiesto.tsv` (columnas `url`, `archivo`, `sha256`, `tamano`, `descargado_en`) desde `../KB-Restaurador-V2/tests/KbRestaurador.Core.Tests/Fixtures/Reales/` a `KbRestaurador/Tests/Fixtures/Atlas/Reales/`, sin modificarlos (no hacer ningún pedido al Atlas: D-07)
- [X] T005 Verificar en PowerShell que `dotnet restore KbRestaurador/KbRestaurador.slnx`, `dotnet build` y `dotnet test KbRestaurador/KbRestaurador.slnx` terminan sin errores ni warnings (0 tests) y que el `.exe` de Debug no incluye ensamblados de xUnit

---

## Phase 2: Foundational (prerrequisitos bloqueantes)

**Purpose**: carpeta de datos, base SQLite con su esquema completo, almacén de recursos, tabla de
facetas, test de arquitectura y arranque de la app (FR-035, FR-037, FR-038).

**⚠️ CRITICAL**: ninguna historia empieza antes de cerrar esta fase.

### Tests (primero, verlos fallar)

- [X] T006 [P] Crear `KbRestaurador/Tests/Soporte/CarpetaTemporal.cs`: `IDisposable` que crea una carpeta única bajo la carpeta de salida de los tests, expone su ruta y la borra al final (cerrando antes `SqliteConnection.ClearAllPools()`)
- [X] T007 [P] Escribir `KbRestaurador/Tests/Arquitectura/DependenciasTests.cs` con `NetArchTest.Rules` sobre el ensamblado `KbRestaurador`, uno por fila de la tabla de `AGENTS.md`: `UI` no depende de `Infrastructure` ni `Externos`; `Features` no depende de `UI`; cada `Features.<X>` no depende de otro `Features.<Y>` (Ingesta, Vocabulario, Curaduria, Validacion, Atribucion); `Dominio` no depende de ningún otro namespace de la app ni de `Microsoft.Data.Sqlite`, `System.Net.Http`, `System.IO` ni `System.Windows`; `Infrastructure` y `Externos` no dependen de `UI` ni `Features`; solo `KbRestaurador.Externos.Atlas` usa `System.Net.Http` (research R-14); ningún namespace usa `Microsoft.Win32` (registro, constitución X)
- [X] T008 [P] Escribir `KbRestaurador/Tests/Infrastructure/CarpetaDatosTests.cs`: dada una ruta base, `CarpetaDatos.Abrir` crea `datos/` y `datos/recursos/`, sondea escritura (escribe y borra un archivo de prueba) y abre `datos/.bloqueo` con `FileShare.None`; una segunda apertura sobre la misma carpeta falla con `OtraInstancia` sin modificar nada; con la carpeta base de solo lectura falla con `SinEscritura` y no crea nada fuera de ella; al liberar, el bloqueo se suelta (contracts/carpeta-datos.md, research R-08, R-09)
- [X] T009 [P] Escribir `KbRestaurador/Tests/Infrastructure/BaseDeDatosTests.cs`: al abrir `datos/kb.sqlite` quedan `journal_mode=wal`, `synchronous=2` (FULL) y `foreign_keys=1`; las migraciones dejan `PRAGMA user_version` en la última versión y reabrir no las reaplica; existen las 15 tablas del data-model; la base rechaza: `instantanea` con `id <> 1`, `afirmacion` con `clasificacion` fuera de `('tipico','posible','excluyente')`, con `fuente` nula o fuera de `('atlas','criterio')`, con `fuente='atlas'` sin `recurso_id`/`instantanea_id` o con `justificacion`, con `fuente='criterio'` y `recurso_id`; `obra` con `identificador` repetido; borrar una `obra` borra sus `observacion` (`ON DELETE CASCADE`); una transacción que falla a mitad no deja nada (FR-037)
- [X] T010 [P] Escribir `KbRestaurador/Tests/Infrastructure/AlmacenRecursosTests.cs`: `Guardar(bytes)` deja `datos/recursos/<sha256>.json` con el SHA-256 en 64 hex minúsculas, sin `.tmp` remanente, y devuelve hash y tamaño; dos contenidos idénticos comparten archivo; `Limpiar(hashesConFila)` borra todos los `*.tmp` y los `.json` cuyo hash no está en la lista; `BorrarTodo()` vacía `recursos/` (research R-05)
- [X] T011 [P] Escribir `KbRestaurador/Tests/Dominio/TablaDeFacetasTests.cs`: la tabla tiene exactamente las 9 filas de FR-014 en este orden (Vista, Id, Atlas, Español): Objeto 31 "Primary Support" "Soporte"; Objeto 35 "Image Color/Tone" "Color/tono de la imagen"; Objeto 39 "Image Deterioration" "Deterioro de la imagen"; Superficie 7 "Surface Sheen" "Brillo de superficie"; Superficie 11 "Surface Defects" "Defectos de superficie"; Magnificación 15 "Image Structure" "Estructura de la imagen"; Magnificación 19 "Magnification Indicators" "Indicadores bajo magnificación"; Magnificación 23 "Layer Structure" "Estructura de capas"; Magnificación 27 "Layer Structure – Textured" "Estructura de capas – texturada"; las vistas van en el orden Objeto, Superficie, Magnificacion
- [X] T012 Ver fallar T007 a T011 (agregar firmas mínimas de `CarpetaDatos`, `BaseDeDatos`, `AlmacenRecursos`, `TablaDeFacetas`)

### Implementación

- [X] T013 [P] Implementar `KbRestaurador/Dominio/Resultado.cs`: `Resultado` (éxito o `Falla(string Mensaje)` en español) y `Resultado<T>`
- [X] T014 [P] Implementar `KbRestaurador/Dominio/TablaDeFacetas.cs`: enum `Vista { Objeto, Superficie, Magnificacion }` y `FacetaDeTabla(Vista Vista, int IdFaceta, string NombreAtlasEsperado, string NombreEspanol)` con las 9 filas de FR-014 como constante; `NombreAtlasEsperado` es solo documental (se muestra el nombre que llegó)
- [X] T015 [P] Implementar `KbRestaurador/Infrastructure/CarpetaDatos.cs`: recibe la ruta base por constructor (la app pasa `AppContext.BaseDirectory`, nunca `Assembly.Location` ni `Environment.SpecialFolder`), crea `datos/` y `datos/recursos/`, sondea escritura, toma `datos/.bloqueo` con `FileShare.None` durante toda la vida y devuelve `Abierta`, `OtraInstancia` o `SinEscritura`
- [X] T016 Implementar `KbRestaurador/Infrastructure/Migraciones.cs` con el esquema v1 de data-model.md como SQL embebido, versionado con `PRAGMA user_version`: `instantanea` (`id INTEGER PK CHECK (id = 1)`, `estado` `'en_curso'` o `'completa'`, `iniciada_en`, `completada_en` NULL "no nulo sii `completa`"); `recurso` (`url TEXT UNIQUE`, `sha256`, `tamano`, `descargado_en`, `orden`, FK a `instantanea`); `faceta`, `valor`, `seccion`, `tipo`, `proceso`, `especimen` (ids del Atlas como PK, `nombre`, `orden`, `instantanea_id` y `recurso_id` FK); `matriz` (PK (`valor_id`, `especimen_id`), FKs); `termino_espanol` (`valor_id` PK FK, `termino` TEXT); `afirmacion` (PK (`proceso_id`, `valor_id`), `clasificacion TEXT CHECK IN ('tipico','posible','excluyente')`, `fuente TEXT CHECK IN ('atlas','criterio')`, `justificacion` NULL, `instantanea_id` y `recurso_id` NULL FK, y `CHECK ((fuente='atlas' AND recurso_id IS NOT NULL AND instantanea_id IS NOT NULL AND justificacion IS NULL) OR (fuente='criterio' AND recurso_id IS NULL AND instantanea_id IS NULL))`); `marca_acervo` (`proceso_id` PK FK); `obra` (`id INTEGER PK AUTOINCREMENT`, `identificador TEXT UNIQUE` NOT NULL, `proceso_id` FK NOT NULL); `observacion` (`obra_id` FK `ON DELETE CASCADE`, `valor_id` FK, PK (`obra_id`, `valor_id`)); `sesion` (`clave TEXT PK`, `valor TEXT`)
- [X] T017 Implementar `KbRestaurador/Infrastructure/BaseDeDatos.cs`: abre `datos/kb.sqlite` con `Microsoft.Data.Sqlite`, aplica `PRAGMA journal_mode=WAL`, `synchronous=FULL`, `foreign_keys=ON`, corre `Migraciones`; expone `Leer<T>(Func<SqliteConnection,T>)` y `Guardar(Action<SqliteConnection,SqliteTransaction>) : Resultado` (una transacción; ante `SqliteException`/`IOException` revierte y devuelve `Falla` en español, FR-037); al cerrar hace `PRAGMA wal_checkpoint(TRUNCATE)` (research R-07)
- [X] T018 [P] Implementar `KbRestaurador/Infrastructure/AlmacenRecursos.cs`: SHA-256 de los bytes → escribe `<sha256>.json.tmp` con `Flush(true)` → relee y recomputa el hash (si no coincide, falla de guardado) → `File.Move` a `<sha256>.json`; `Limpiar` y `BorrarTodo` según T010; nombres de archivo derivados solo del hash (research R-05)
- [X] T019 Crear `KbRestaurador/Tests/Soporte/ConstructorDeBase.cs`: constructor fluido que, sobre una `BaseDeDatos` real en `CarpetaTemporal`, inserta por SQL una instantánea `completa` con sus recursos (`filters`, catálogo y una búsqueda por valor), las 9 facetas de `TablaDeFacetas`, valores por faceta (incluido opcionalmente `Unknown`), secciones, tipos, procesos (incluido uno con M = 0), especímenes y entradas de la matriz, con `orden` explícito; lo usan US2 a US4 para no depender de la ingesta; también `FallarGuardadosEn(tabla)`, que instala un trigger `BEFORE INSERT/UPDATE/DELETE` con `RAISE(ABORT, 'falla simulada')` para simular un guardado que falla (disco lleno) sobre SQLite real (FR-037)
- [X] T020 [P] Implementar `KbRestaurador/UI/Comun/ObservableBase.cs` (`INotifyPropertyChanged` con `Asignar(ref campo, valor)`) y `KbRestaurador/UI/Comun/ComandoRelevo.cs` (`ICommand` con `Action` y `Func<bool>`, `Reevaluar()`) (research R-12)
- [X] T021 Implementar el arranque: `KbRestaurador/App.xaml.cs` como raíz de composición (cultura `es-AR`; `CarpetaDatos` sobre `AppContext.BaseDirectory`; `BaseDeDatos`; cierre ordenado con checkpoint) y `KbRestaurador/UI/Principal/MainWindow.xaml(.cs)` (barra `[Inicio] [Conjunto de control]`, panel izquierdo para la lista y `ContentControl` con `DataTemplate` por viewmodel) y `KbRestaurador/UI/Principal/ErrorDeArranqueWindow.xaml(.cs)` con los textos literales: "La aplicación ya está abierta." (y se cierra) y "No se puede guardar en la carpeta de la aplicación. Copiala a una carpeta donde tengas permiso de escritura (por ejemplo, Documentos) y abrila desde ahí." (sin funciones) (FR-035, FR-037, contracts/pantallas.md)
- [X] T022 Correr `dotnet test KbRestaurador/KbRestaurador.slnx`: T007 a T011 en verde sin haberlos modificado

**Checkpoint**: base lista; las historias pueden empezar.

---

## Phase 3: User Story 1 - Traer el Atlas a una instantánea propia (Priority: P1) 🎯 MVP

**Goal**: con una sola acción, descargar `filters`, `sections/with-relations` y una búsqueda por
valor, guardar cada recurso crudo con su hash y cargar la instantánea en una sola transacción;
interrumpir y descartar todo si el contenido no cierra; detenerse conservando lo descargado ante
un corte (FR-001 a FR-005, FR-007, FR-007a, FR-009 a FR-011). Sin reanudación ni progreso visible
(eso es US5).

**Independent Test**: se ingestan los fixtures reales con el handler falso y se compara lo
registrado con los recursos: 0 faltantes, 0 sobrantes y cada dato remite a la instantánea.

### Tests for User Story 1 ⚠️

> Escribirlos primero y verlos fallar antes de implementar.

- [X] T023 [P] [US1] Crear `KbRestaurador/Tests/Soporte/HandlerAtlasFalso.cs`: `HttpMessageHandler` que sirve archivos por URL desde una carpeta de fixtures (mapa URL → archivo, leído de `manifiesto.tsv` o armado a mano), registra cada pedido con su hora de `FakeTimeProvider` y su URL, detecta pedidos simultáneos, y permite configurar por URL: código HTTP (404, 410, 403, 429, 500, 302 con `Location`), excepción de red, demora mayor al tiempo de espera y cuerpo de más de 32 MiB servido como flujo
- [X] T024 [P] [US1] Crear fixtures sintéticos en `KbRestaurador/Tests/Fixtures/Atlas/Sinteticos/`: un Atlas mínimo válido (`filters` con las 9 facetas de FR-014, 2 o 3 valores cada una y un `Unknown` en al menos una; catálogo con 2 secciones, 3 procesos —uno con `subtypes: []`— y sus especímenes; una búsqueda por valor, una de ellas `[]`) y variantes, cada una con un `LEEME.md` de una línea que nombra el AC: `ac01-valor-nuevo` (valor id 9001 inexistente en el Atlas), `ac02-proceso-nuevo`, `ac52-faceta-desconocida` (faceta id 43 «Mount Type»), `ac52-faceta-faltante` (sin la faceta 27), `ac53-especimen-desconocido`, `ac55-json-invalido`, `ac55-campo-faltante`, `ac55-tipo-incorrecto` (`id` como string), `ac55-id-valor-repetido`, `ac55-id-especimen-repetido`, `ac55-especimen-en-dos-procesos` (catálogo) y `ac55-especimen-bajo-otro-proceso` (búsqueda), `ac56-nombres-irregulares` (mayúsculas irregulares, espacios de más, typos y un nombre `""`)
- [X] T025 [P] [US1] Escribir `KbRestaurador/Tests/Externos/Atlas/LectorAtlasTests.cs`: lee `filters`, catálogo y búsqueda reales y sintéticos según contracts/atlas.md; exige solo los campos listados con su tipo (`int` = entero JSON, `string` = string JSON, `""` válido, `null` no); ignora campos extra; conserva el orden del arreglo (no `position`); devuelve `FormaNoReconocida(url, rutaJson, esperado)` ante JSON inválido, campo faltante o de otro tipo; nombres idénticos carácter por carácter (AC-56)
- [X] T026 [P] [US1] Escribir `KbRestaurador/Tests/Externos/Atlas/ClienteAtlasTests.cs` con `HandlerAtlasFalso`: solo pide `https://www.rit.edu/ipi/graphicsatlas/api/images/filters`, `.../sections/with-relations` y `.../process-search?items={idValor}`; devuelve los bytes tal como llegaron; 3xx → `Corte` sin pedir el `Location`; 404 y 410 → `Inexistente`; 400, 401, 403, 429 y 5xx → `Corte` con el código; excepción de red → `Corte`; más de 30 s → `Corte`; cuerpo de más de 32 MiB → `DemasiadoGrande` sin leerlo entero; cancelación → `Corte` (research R-02, R-03, R-14)
- [X] T027 [P] [US1] Escribir `KbRestaurador/Tests/Features/Ingesta/IngerirTests.cs` con fixtures reales, `HandlerAtlasFalso` y `FakeTimeProvider`: termina en `Completa` sin otra intervención con 37 pedidos y 37 filas de `recurso` cuyo `sha256` coincide con el de su archivo en `datos/recursos/` y con `manifiesto.tsv` (AC-04); quedan 9 facetas, 35 valores (incluidos los 5 `Unknown` 143, 167, 71, 103, 123), 4 secciones, 38 tipos, 42 procesos, 232 especímenes; para cada valor, los especímenes de `matriz` son exactamente los de su búsqueda (AC-03), incluido `Unknown` (AC-51, registro); todo dato importado tiene `instantanea_id` y `recurso_id` de una instantánea registrada (AC-05); el 100 % de los pedidos va a las tres rutas (AC-48); nunca hay dos pedidos simultáneos ni a menos de 1 s, empezando con 1 s de espera antes del primero (AC-50); la ingesta no escribe en `afirmacion` (SC-003); con fixtures sintéticos: AC-01 (el valor 9001 queda en su faceta y cada faceta tiene tantos valores como el recurso), AC-02 (el proceso nuevo con sección, tipo y especímenes, 0 faltantes o sobrantes), AC-56 (nombres idénticos, incluido `""`), proceso con M = 0 registrado; con instantánea `Completa`, `Ingerir` no está disponible y el handler registra 0 pedidos (AC-57)
- [X] T028 [P] [US1] Escribir `KbRestaurador/Tests/Features/Ingesta/IngestaInterrumpidaTests.cs` con fixtures sintéticos, uno por caso: faceta desconocida y faceta faltante (AC-52), espécimen desconocido (AC-53), recurso 404 y 410, JSON inválido, campo faltante, tipo incorrecto, más de 32 MiB, id de valor repetido, id de espécimen repetido, espécimen en dos procesos y bajo otro proceso (AC-55): termina en `Interrumpida` con un mensaje en español que nombra el dato (p. ej. "id 43, «Mount Type»"), sin fila en `instantanea`, 0 filas en `recurso` y `datos/recursos/` vacío; el siguiente intento empieza de cero (FR-007)
- [X] T029 [P] [US1] Escribir `KbRestaurador/Tests/Features/Ingesta/IngestaCortadaTests.cs`: ante 500, 429, 403, 302, excepción de red, tiempo agotado, cancelación o falla al escribir en la carpeta (FR-037), termina en `Cortada` con un mensaje que dice que se puede volver a iniciar, no reintenta el pedido, la instantánea queda `en_curso` y se conservan las filas y archivos de los recursos ya guardados (FR-007a). Tras un corte, volver a llamar a `Ingerir` termina en `Completa` con una instantánea fiel a los fixtures (mismas comprobaciones de AC-03 y AC-05 que T027) y una sola fila en `instantanea`; este test no exige cuántos pedidos se hacen, para que siga valiendo cuando US5 agregue la reanudación
- [X] T030 [US1] Ver fallar T025 a T029 (firmas mínimas en `Externos/Atlas` y `Features/Ingesta` según contracts/casos-de-uso.md)

### Implementation for User Story 1

- [X] T031 [P] [US1] Implementar `KbRestaurador/Externos/Atlas/ModelosAtlas.cs`: records crudos `FacetaAtlas(int Id, string Nombre, IReadOnlyList<ValorAtlas>)`, `ValorAtlas(int Id, string Nombre)`, `SeccionAtlas`, `TipoAtlas`, `ProcesoAtlas`, `EspecimenAtlas` según contracts/atlas.md
- [X] T032 [US1] Implementar `KbRestaurador/Externos/Atlas/LectorAtlas.cs` con `JsonDocument`: lectura estricta de lo que se usa, indiferente al resto, con `FormaNoReconocida(url, rutaJson, esperado)` (research R-01)
- [X] T033 [P] [US1] Implementar `KbRestaurador/Externos/Atlas/ClienteAtlas.cs` y `KbRestaurador/Externos/Atlas/RespuestaAtlas.cs`: único `HttpClient` con `SocketsHttpHandler { AllowAutoRedirect = false }` (constructor que acepta un `HttpMessageHandler` para tests), base fija, timeout 30 s, solo `Filters`, `SectionsWithRelations` y `ProcessSearch(int idValor)`; lee el cuerpo como flujo y corta al pasar 32 MiB; clasifica en `Bytes`, `Corte(motivo)`, `Inexistente(url)`, `DemasiadoGrande(url)` (research R-02, R-03, R-14)
- [X] T034 [P] [US1] Implementar `KbRestaurador/Features/Ingesta/TiposIngesta.cs`: `EstadoDeIngesta` (`SinInstantanea`, `EnCurso(int Descargados, int? Total)`, `Completa(DateTimeOffset Fecha)`), `ProgresoIngesta(int Descargados, int? Total)`, `FinDeIngesta` (`Completa`, `Cortada(string Mensaje)`, `Interrumpida(string Mensaje)`)
- [X] T035 [US1] Implementar `KbRestaurador/Features/Ingesta/EstadoIngesta.cs`: lee `instantanea` y `recurso` y devuelve `SinInstantanea`, `EnCurso` o `Completa` con `completada_en`
- [X] T036 [US1] Implementar `KbRestaurador/Features/Ingesta/ValidacionConsistencia.cs`: cada faceta de `filters` está en `TablaDeFacetas` y las 9 aparecen; ids únicos de faceta, de valor (entre todas las facetas), de sección, tipo, proceso y espécimen; un espécimen no figura en más de un proceso; cada espécimen de una búsqueda existe en el catálogo, bajo el mismo proceso, sin repetidos; mensajes que nombran el dato; una faceta sin valores, un proceso sin especímenes o un nombre vacío no interrumpen (FR-007, FR-007a, research R-03)
- [X] T037 [US1] Implementar `KbRestaurador/Features/Ingesta/CargaInstantanea.cs`: en una sola transacción inserta facetas, valores (con `orden` dentro de su faceta), secciones, tipos, procesos, especímenes (con `orden` del arreglo) y la matriz (solo pares (idValor, idEspécimen) de cada búsqueda), todos con `instantanea_id` y `recurso_id`, y marca la instantánea `completa` con `completada_en`; nombres tal como llegaron (FR-005, FR-010, research R-06)
- [X] T038 [US1] Implementar `KbRestaurador/Features/Ingesta/Ingerir.cs`: si hay una instantánea `en_curso` (de un corte), la descarta como en una interrupción (filas de `recurso`, instantánea y `AlmacenRecursos.BorrarTodo`) y empieza de cero —en US5, T099 reemplaza esto por la reanudación—; crea la instantánea `en_curso`; bucle secuencial `filters` → catálogo → una búsqueda por valor en el orden de `filters` (incluido `Unknown`) con espera de 1 s con `TimeProvider` antes de cada pedido; por cada respuesta: valida forma y consistencia, guarda con `AlmacenRecursos` y en una transacción la fila de `recurso` (`url`, `sha256`, `tamano`, `descargado_en`, `orden`); al tener los 37, llama a `CargaInstantanea`; `Corte` o falla de escritura → `Cortada` conservando lo guardado; contenido que no cierra → borra filas de `recurso`, la instantánea y los archivos (`AlmacenRecursos.BorrarTodo`) y devuelve `Interrumpida`; con instantánea `Completa` no hace pedidos (FR-009, FR-010, AC-57)
- [X] T039 [US1] Implementar `KbRestaurador/UI/Principal/PantallaPrincipalViewModel.cs` y `KbRestaurador/UI/Principal/PantallaPrincipalView.xaml`: sin instantánea completa (ninguna o en curso), botón "Descargar datos del Atlas" que corre `Ingerir` en segundo plano; completa, muestra la fecha de la instantánea y el botón no existe (AC-57); mensajes "Se cortó la descarga: … Podés volver a iniciarla cuando quieras." y "La descarga se interrumpió: <dato>. Se descartó lo descargado."
- [X] T040 [US1] Conectar en `KbRestaurador/App.xaml.cs` `ClienteAtlas`, `TimeProvider.System`, `EstadoIngesta` e `Ingerir` con un `CancellationToken` que se cancela al cerrar la ventana (el cierre termina como `Cortada`)
- [X] T041 [US1] Correr `dotnet test KbRestaurador/KbRestaurador.slnx`: T025 a T029 en verde sin modificarlos, y la arquitectura sigue en verde

**Checkpoint**: US1 funciona sola: la base tiene una instantánea fiel al Atlas.

---

## Phase 4: User Story 2 - Volcar el criterio propio en la ficha de cada proceso (Priority: P1)

**Goal**: ficha con las 9 facetas en tres vistas, "N de M", clasificación con fuente obligatoria,
términos en español, retomar la última ficha y atribución en la principal (FR-011 a FR-020,
FR-025, FR-034). Sin cobertura, acervo ni búsqueda (eso es US4).

**Independent Test**: con una base de `ConstructorDeBase`, se clasifica parte de los pares de un
proceso con distintas fuentes, se cierra y se reabre la base: se conserva lo clasificado, el resto
figura como sin datos y no hay excluyentes que no se hayan cargado.

### Tests for User Story 2 ⚠️

- [X] T042 [P] [US2] Escribir `KbRestaurador/Tests/Dominio/BorradorTests.cs`: dado el conjunto de especímenes de un proceso (M) y la matriz, N de cada valor del vocabulario = especímenes del proceso con ese valor; los valores con N > 0 son exactamente la unión de los valores de sus especímenes (AC-18); `Unknown` no aparece; un espécimen que en una faceta solo tiene `Unknown` o ningún valor cuenta en M pero en ningún N de esa faceta; M = 0 da "0 de 0" sin error (FR-015, FR-016)
- [X] T043 [P] [US2] Escribir `KbRestaurador/Tests/Dominio/ValidacionAfirmacionTests.cs` y `KbRestaurador/Tests/Dominio/TerminoEspanolTests.cs`: la afirmación exige valor del vocabulario (existe y su nombre no es, con comparación ordinal exacta, `"Unknown"`; `"unknown"` sí entra) y clasificación ∈ {típico, posible, excluyente}; `Fuente` es `Atlas` (sin justificación) o `Criterio(string? justificacion)`; un término vacío o solo espacios se normaliza a "quitar" y cualquier otro se conserva tal como se escribió (FR-012, FR-020, research R-13)
- [X] T044 [P] [US2] Escribir `KbRestaurador/Tests/Features/Vocabulario/GuardarTerminoTests.cs`: guardar, modificar y releer desde una `BaseDeDatos` nueva muestra el término nuevo; guardar `""` o `"   "` borra la fila y el valor vuelve a mostrarse solo con su término del Atlas (AC-16); un valor `Unknown` o inexistente devuelve `Falla` sin tocar la base; cada guardado es una transacción (FR-038); con `FallarGuardadosEn("termino_espanol")`, devuelve `Falla` con un mensaje en español y, al reabrir la base, el valor anterior sigue igual (FR-037)
- [X] T045 [P] [US2] Escribir `KbRestaurador/Tests/Features/Curaduria/AbrirFichaTests.cs`: devuelve nombre, sección, tipo y M; tres vistas en orden Objeto, Superficie, Magnificación con cada una de las 9 facetas una vez, con su nombre en español y el del Atlas tal como llegó (AC-17); en cada faceta, todos los valores del vocabulario en el orden de `filters`, con N y M (AC-18) y sin `Unknown` (AC-51); con un término cargado lo muestra y sin término el español es nulo (AC-15, datos; FR-013); recién ingestada, 0 afirmaciones y 0 excluyentes, incluidos los valores con N = 0 (AC-20); cada fila trae la afirmación vigente con clasificación, fuente y justificación, para precargar el formulario (FR-018); guarda `sesion.ultimo_proceso` en la misma llamada (FR-038)
- [X] T046 [P] [US2] Escribir `KbRestaurador/Tests/Features/Curaduria/GuardarAfirmacionTests.cs` (incluye `RetirarAfirmacion`): un valor con "0 de M" se clasifica excluyente con fuente y se conserva al reabrir (AC-22); típico → posible conservando la fuente → sin datos, con la ficha mostrando cada estado y al final sin fila (AC-23, sin la cobertura, que es US4); clasificar parte de los pares y reabrir conserva esos y el resto es sin datos (AC-24); un `INSERT` directo sin fuente falla y la base tiene 0 afirmaciones sin fuente (AC-25); fuente Atlas registra `instantanea_id` y el `recurso_id` de la búsqueda de ese valor, y criterio sin justificación queda con `justificacion` nula (AC-26); `Unknown` o valor inexistente → `Falla` sin tocar la base; con `FallarGuardadosEn("afirmacion")`, guardar y retirar devuelven `Falla` con un mensaje en español y, al reabrir la base, el valor anterior sigue igual (FR-037)
- [X] T047 [P] [US2] Escribir `KbRestaurador/Tests/Features/Curaduria/ListarProcesosTests.cs`: con `textoBusqueda = ""` y `soloAcervo = false` devuelve todos los procesos agrupados por sección y, dentro, en el orden del catálogo (FR-024); sin instantánea completa devuelve la lista vacía
- [X] T048 [P] [US2] Escribir `KbRestaurador/Tests/Features/Curaduria/PantallaInicialTests.cs`: sin ninguna ficha abierta → `Principal` (AC-32); tras `AbrirFicha(id)` y reabrir la base (también copiando `.sqlite`, `-wal` y `-shm` sin cerrar la conexión, como un corte) → `Ficha(id)` (AC-31, datos); sin instantánea completa → `Principal` (FR-025)
- [X] T049 [P] [US2] Escribir `KbRestaurador/Tests/Features/Atribucion/LeerAtribucionTests.cs`: devuelve exactamente `Graphics Atlas — Image Permanence Institute (IPI)`, `Copyright © Rochester Institute of Technology. All Rights Reserved.` y `https://www.rit.edu/ipi/graphicsatlas/` (AC-40, FR-034)
- [X] T050 [US2] Ver fallar T042 a T049

### Implementation for User Story 2

- [X] T051 [P] [US2] Implementar `KbRestaurador/Dominio/Clasificacion.cs` (`Tipico`, `Posible`, `Excluyente`; "sin datos" es la ausencia) y `KbRestaurador/Dominio/Fuente.cs` (`Atlas` | `Criterio(string? Justificacion)`), de modo que una afirmación sin fuente no compile
- [ ] T052 [P] [US2] Implementar `KbRestaurador/Dominio/Borrador.cs` (N de M por valor, función pura)
- [ ] T053 [P] [US2] Implementar `KbRestaurador/Dominio/ValidacionAfirmacion.cs` y `KbRestaurador/Dominio/TerminoEspanol.cs` (`EsVocabulario(nombre)` con `string.Equals(nombre, "Unknown", StringComparison.Ordinal)`; normalización de término)
- [ ] T054 [US2] Implementar `KbRestaurador/Features/Vocabulario/GuardarTermino.cs`: `Resultado Ejecutar(int idValor, string? termino)`; vacío o espacios borra la fila; si no, `INSERT … ON CONFLICT DO UPDATE` con el texto tal como se escribió
- [ ] T055 [US2] Implementar `KbRestaurador/Features/Curaduria/FichaDeProceso.cs` (tipos) y `KbRestaurador/Features/Curaduria/AbrirFicha.cs`: lee proceso, facetas según `TablaDeFacetas`, valores del vocabulario por `orden`, términos, N con `Borrador` y afirmaciones; en la misma llamada guarda `sesion('ultimo_proceso', id)` en su propia transacción
- [ ] T056 [US2] Implementar `KbRestaurador/Features/Curaduria/GuardarAfirmacion.cs` y `KbRestaurador/Features/Curaduria/RetirarAfirmacion.cs`: valida con `ValidacionAfirmacion`; con `Atlas` busca el `recurso` de `process-search?items=<idValor>` de la instantánea; upsert de la fila en una transacción; retirar borra la fila
- [ ] T057 [P] [US2] Implementar `KbRestaurador/Features/Curaduria/ListarProcesos.cs`: `IReadOnlyList<SeccionDeLista> Ejecutar(string textoBusqueda, bool soloAcervo)` agrupado por sección en orden de catálogo; en esta historia solo se cubre `("", false)` (el filtrado lo agrega T091)
- [ ] T058 [P] [US2] Implementar `KbRestaurador/Features/Curaduria/PantallaInicial.cs`: `PantallaDeInicio Ejecutar()` → `Ficha(idProceso)` o `Principal`
- [ ] T059 [P] [US2] Implementar `KbRestaurador/Features/Atribucion/LeerAtribucion.cs` con las tres constantes de FR-034
- [ ] T060 [US2] Implementar `KbRestaurador/UI/Principal/ListaProcesosViewModel.cs` y su vista en `MainWindow.xaml`: lista agrupada por sección; sin instantánea completa, la lista, la ficha y "Conjunto de control" deshabilitados con el aviso "Primero hay que completar la ingesta" (FR-025)
- [ ] T061 [US2] Implementar `KbRestaurador/UI/Curaduria/FichaViewModel.cs` y `KbRestaurador/UI/Curaduria/FichaView.xaml`: encabezado (nombre, sección, tipo); tres grupos Objeto, Superficie, Magnificación; por faceta, grilla Valor (Atlas / español editable) · Especímenes ("N de M") · Clasificación · Fuente; elegir típico/posible/excluyente abre el panel de fuente precargado con la vigente, "Guardar" deshabilitado sin fuente (FR-020); "Sin datos" retira en el acto; el término se guarda al salir del campo o con Enter; sin diálogos de confirmación (contracts/pantallas.md); si el guardado devuelve `Falla`, muestra el mensaje y el control vuelve a mostrar lo guardado (FR-037)
- [ ] T062 [US2] Completar `KbRestaurador/UI/Principal/PantallaPrincipalView.xaml` con la atribución siempre visible como texto (sin abrir el navegador, FR-036) y `KbRestaurador/App.xaml.cs` para abrir al iniciar lo que diga `PantallaInicial` (FR-025)
- [ ] T063 [US2] Correr `dotnet test KbRestaurador/KbRestaurador.slnx` (T042 a T049 en verde sin modificarlos) y `dotnet run --project KbRestaurador/KbRestaurador.csproj` para recorrer a mano la ficha con una base de fixtures

**Checkpoint**: tanda 1 completa: la base es cargable (US1 + US2).

---

## Phase 5: User Story 3 - Medir si la base reproduce sus dictámenes (Priority: P2)

**Goal**: conjunto de control con alta, edición y borrado de obras; ejecución con la regla de
decisión, explicación y resumen, sin escribir nada (FR-026 a FR-033).

**Independent Test**: con una base y el conjunto de AC-37 calculado a mano, la ejecución da
exactamente esos resultados, órdenes, explicaciones y resumen.

### Tests for User Story 3 ⚠️

- [ ] T064 [P] [US3] Crear `KbRestaurador/Tests/Fixtures/Validacion/ConjuntoAc37.cs`: procesos, afirmaciones (con fuentes de los dos tipos) y obras armados a mano, con el resultado, el orden de candidatos con puestos y los descartes esperados escritos al lado; cubre descarte por un excluyente en cada una de las tres vistas, varios valores en una faceta, faceta no observada, valor sin datos, desempate por posibles, empate en el primer lugar (puestos 1, 1, 3 y nombres de la A a la Z), obra sin candidatos, proceso descartado por dos observaciones, proceso sin afirmaciones (candidato con 0 y 0) y proceso fuera del acervo que gana
- [ ] T065 [P] [US3] Escribir `KbRestaurador/Tests/Dominio/ValidacionObraTests.cs`: rechaza, cada uno con su mensaje en español, identificador vacío o solo espacios, identificador ya usado por otra obra (comparación exacta; `"A1"` y `"a1"` son distintos), sin proceso, sin ningún valor observado, y un valor fuera del vocabulario (`Unknown` o inexistente) (AC-34, FR-027); en edición, el identificador propio no cuenta como repetido (FR-028)
- [ ] T066 [P] [US3] Escribir `KbRestaurador/Tests/Dominio/ReglaDeDecisionTests.cs` con `ConjuntoAc37` y casos chicos: descarte si algún valor observado es excluyente, en cualquier vista; una faceta no observada no interviene; cada valor observado suma por separado (dos típicos en una faceta aportan 2); orden por típicos y luego posibles, sin pesos por faceta ni vista; ranking de competencia con empate compartido y desempate por nombre (`InvariantCulture` sin distinguir mayúsculas y, a igualdad, ordinal); resultado `MismoProceso` solo si el dictaminado queda primero sin empate, `CandidatosQueLoContienen` si no fue descartado, `Incompatible` si fue descartado o no hay candidatos (AC-37, FR-030); la explicación cita, por cada descartado, cada observación con su afirmación excluyente, clasificación, fuente y justificación, y por cada candidato sus típicos y posibles coincidentes, incluidos los de 0 y 0 (AC-38, FR-031)
- [ ] T067 [P] [US3] Escribir `KbRestaurador/Tests/Dominio/ResumenTests.cs`: cantidad por resultado igual a la del reporte obra por obra y porcentaje sobre el total con un decimal y mitades hacia arriba (`Math.Round(100m * cantidad / total, 1, MidpointRounding.AwayFromZero)` sobre `decimal`): 2 de 3 → 66,7; 1 de 8 → 12,5; 1 de 80 → 1,3 (mitad exacta); 1 de 3 tres veces → 33,3 cada uno (suma 99,9 sin ajustar) (AC-39, FR-032)
- [ ] T068 [P] [US3] Escribir `KbRestaurador/Tests/Features/Validacion/ObrasTests.cs` (`GuardarObra`, `LeerObra`, `ListarObras`, `BorrarObra`): alta con valores en algunas facetas (más de uno en una) y reapertura conserva valores y proceso (AC-33); los cinco rechazos de AC-34 dejan la base igual; editar proceso, identificador y un valor reemplaza las observaciones en una transacción y se conserva al reabrir (AC-35); borrar la quita de la lista y de `observacion` (AC-36); la lista va por `identificador`; con `FallarGuardadosEn("observacion")`, editar una obra devuelve `Falla` con un mensaje en español y, al reabrir la base, la obra sigue igual que antes, sin observaciones a medio reemplazar (FR-037)
- [ ] T069 [P] [US3] Escribir `KbRestaurador/Tests/Features/Validacion/EjecutarConjuntoTests.cs` con `ConjuntoAc37` cargado en SQLite: cada obra obtiene exactamente el resultado, orden y explicación esperados (AC-37, AC-38) y el resumen esperado (AC-39); intervienen todos los procesos, marcados o no en el acervo; una obra borrada no aparece (AC-36); con el conjunto vacío devuelve `Falla("Hace falta al menos una obra")`; tras ejecutar, el contenido de todas las tablas (afirmaciones, términos, marcas, obras, observaciones, sesión) es idéntico al de antes y la cantidad de excluyentes no cambia (AC-21, AC-58); al reabrir no queda ningún resultado guardado (FR-033)
- [ ] T070 [US3] Ver fallar T065 a T069

### Implementation for User Story 3

- [ ] T071 [P] [US3] Implementar `KbRestaurador/Dominio/ValidacionObra.cs` (identificador "obligatorio; no vacío ni solo espacios; comparación exacta", único; proceso obligatorio; ≥ 1 valor; valores del vocabulario)
- [ ] T072 [P] [US3] Implementar `KbRestaurador/Dominio/Ejecucion.cs`: `Ejecucion(IReadOnlyList<ResultadoObra> Obras, Resumen Resumen)`; `ResultadoObra` (identificador, proceso dictaminado, `TipoDeResultado { MismoProceso, CandidatosQueLoContienen, Incompatible }`, descartados con motivos, candidatos con puesto, típicos y posibles) según data-model.md
- [ ] T073 [US3] Implementar `KbRestaurador/Dominio/ReglaDeDecision.cs`: `Evaluar(procesos, afirmaciones, obra)` pura, con descarte, orden, puestos, resultado y explicación (FR-030, FR-031)
- [ ] T074 [P] [US3] Implementar `KbRestaurador/Dominio/Resumen.cs`: `Calcular(resultados)` con cantidad y porcentaje (`decimal`) por resultado
- [ ] T075 [US3] Implementar `KbRestaurador/Features/Validacion/ListarObras.cs`, `LeerObra.cs`, `GuardarObra.cs` (`Resultado<int> Ejecutar(ObraEditada)`: alta si `Id` es nulo, edición si no; obra y observaciones en una transacción) y `BorrarObra.cs`
- [ ] T076 [US3] Implementar `KbRestaurador/Features/Validacion/EjecutarConjunto.cs`: lee procesos, afirmaciones y obras con solo lecturas y delega en `ReglaDeDecision.Evaluar` y `Resumen.Calcular`; sin obras devuelve `Falla`
- [ ] T077 [US3] Implementar `KbRestaurador/UI/Validacion/ConjuntoViewModel.cs` y `ConjuntoView.xaml`: lista por identificador con proceso dictaminado; "Nueva obra", "Editar", "Borrar", "Ejecutar"; "Ejecutar" deshabilitado con el conjunto vacío y aviso "Hace falta al menos una obra"
- [ ] T078 [US3] Implementar `KbRestaurador/UI/Validacion/ObraViewModel.cs` y `ObraView.xaml`: identificador, proceso (lista del catálogo), y por vista → faceta casillas de los valores del vocabulario (sin `Unknown`, en orden de `filters`, con término español si lo hay); "Guardar" muestra los errores de FR-027 en español y no guarda; si el guardado devuelve `Falla`, muestra el mensaje y el formulario conserva lo escrito sin cerrarse (FR-037)
- [ ] T079 [US3] Implementar `KbRestaurador/UI/Validacion/ReporteViewModel.cs` y `ReporteView.xaml`: resumen arriba en `es-AR` ("Mismo proceso: 15 (75,0 %) · …"); por obra, identificador, proceso, resultado y explicación desplegable con puestos "1.º", típicos y posibles (incluidos 0 y 0) y descartados con cada observación, afirmación excluyente y fuente; nada se guarda
- [ ] T080 [US3] Correr `dotnet test KbRestaurador/KbRestaurador.slnx` (T065 a T069 en verde sin modificarlos) y recorrer a mano el conjunto en la app

**Checkpoint**: tanda 2 completa: la base es medible.

---

## Phase 6: User Story 4 - Saber dónde poner el esfuerzo (Priority: P3)

**Goal**: cobertura por proceso, marca de acervo, filtro y búsqueda, con la guarda de rendimiento
(FR-021 a FR-024, AC-49).

**Independent Test**: con una base de prueba, se marcan procesos, se filtra, se busca y se compara
la cobertura con conteos hechos a mano.

### Tests for User Story 4 ⚠️

- [ ] T081 [P] [US4] Escribir `KbRestaurador/Tests/Dominio/CoberturaTests.cs`: E = M; A = afirmaciones del proceso (típico, posible o excluyente); facetas sin datos = 9 − facetas con ≥ 1 afirmación; con 0 afirmaciones, 9 (AC-27, FR-021)
- [ ] T082 [P] [US4] Escribir `KbRestaurador/Tests/Dominio/FiltroDeProcesosTests.cs`: texto vacío → todos; fragmento con `Contains(…, StringComparison.OrdinalIgnoreCase)` (AC-30); solo acervo → solo marcados (AC-28); combinados → intersección; se conserva sección y orden de catálogo; sin coincidencias → lista vacía sin error (FR-024)
- [ ] T083 [P] [US4] Escribir `KbRestaurador/Tests/Features/Curaduria/AcervoYBusquedaTests.cs`: marcar N procesos con `MarcarAcervo` y listar con `soloAcervo = true` muestra exactamente esos N (AC-28); desmarcar uno muestra N − 1 sin él (AC-29); buscar un fragmento muestra exactamente los procesos que lo contienen sin distinguir mayúsculas (AC-30); la marca sobrevive a reabrir la base; con `FallarGuardadosEn("marca_acervo")`, marcar y desmarcar devuelven `Falla` con un mensaje en español y, al reabrir la base, la marca sigue igual (FR-037)
- [ ] T084 [P] [US4] Escribir `KbRestaurador/Tests/Features/Curaduria/CoberturaEnFichaTests.cs`: `AbrirFicha` devuelve la cobertura de conteos hechos a mano y la marca de acervo; tras pasar un par de típico a posible y a sin datos la cobertura refleja cada estado (AC-23, AC-27)
- [ ] T085 [P] [US4] Escribir `KbRestaurador/Tests/Rendimiento/RendimientoTests.cs`: base completa armada con `Ingerir` sobre los fixtures reales (`HandlerAtlasFalso`), los 1260 pares clasificados con `GuardarAfirmacion` y 20 obras con `GuardarObra`; 100 repeticiones de `ListarProcesos` con texto, `AbrirFicha` y `GuardarAfirmacion` sobre procesos distintos; falla si el p95 de alguna operación es ≥ 500 ms (research R-11)
- [ ] T086 [US4] Ver fallar T081 a T085

### Implementation for User Story 4

- [ ] T087 [P] [US4] Implementar `KbRestaurador/Dominio/Cobertura.cs` (función pura)
- [ ] T088 [P] [US4] Implementar `KbRestaurador/Dominio/FiltroDeProcesos.cs` (función pura de filtrado que conserva orden)
- [ ] T089 [US4] Implementar `KbRestaurador/Features/Curaduria/MarcarAcervo.cs`: `Resultado Ejecutar(int idProceso, bool presente)`; insertar o borrar la fila de `marca_acervo` en una transacción
- [ ] T090 [US4] Agregar a `KbRestaurador/Features/Curaduria/AbrirFicha.cs` y `FichaDeProceso.cs` la cobertura (con `Cobertura`) y la marca de acervo
- [ ] T091 [US4] Completar `KbRestaurador/Features/Curaduria/ListarProcesos.cs` para que respete `textoBusqueda` y `soloAcervo` con `FiltroDeProcesos`, incluyendo la marca en cada elemento
- [ ] T092 [US4] Actualizar la UI: campo "Buscar", casilla "Solo del acervo" y casilla de acervo por proceso en `KbRestaurador/UI/Principal/ListaProcesosViewModel.cs` y `MainWindow.xaml`; cobertura "M especímenes · A afirmaciones · S facetas sin datos" y casilla de acervo en el encabezado de `KbRestaurador/UI/Curaduria/FichaView.xaml`, recalculada tras cada guardado; si marcar o desmarcar devuelve `Falla`, muestra el mensaje y la casilla vuelve a mostrar lo guardado (FR-037)
- [ ] T093 [US4] Correr `dotnet test KbRestaurador/KbRestaurador.slnx`: T081 a T085 en verde sin modificarlos

**Checkpoint**: la carga tiene cobertura, acervo y búsqueda, y el núcleo cumple 500 ms.

---

## Phase 7: User Story 5 - Retomar una ingesta cortada y ver su avance (Priority: P3)

**Goal**: reanudar sin repedir lo descargado y mostrar el progreso tras cada pedido (FR-006,
FR-008, AC-06, AC-07, AC-54). Extiende `Ingerir` de US1.

**Independent Test**: se corta una ingesta de prueba tras N recursos, se reinicia y se verifica que
arranca en N, que no repide ninguno y que el total final coincide.

### Tests for User Story 5 ⚠️

- [ ] T094 [P] [US5] Escribir `KbRestaurador/Tests/Features/Ingesta/ReanudacionTests.cs`: cortar tras N recursos (falla configurada en el pedido N + 1) y reiniciar: el primer progreso informado es N, ninguna URL ya guardada se vuelve a pedir, el contador sube de a 1 y termina en 37 (AC-06); al reanudar se borran los `*.tmp` y los archivos sin fila, y los recursos guardados se revalidan desde disco (un archivo guardado que no cierra interrumpe como FR-007); el primer pedido del nuevo intento espera 1 s, también tras un corte inmediato (AC-50); reabrir con una `BaseDeDatos` nueva entre intentos da el mismo resultado
- [ ] T095 [P] [US5] Escribir `KbRestaurador/Tests/Features/Ingesta/ProgresoIngestaTests.cs`: antes de guardar `filters` el total es nulo; desde que se guarda, total = 2 + cantidad de valores de `filters` incluidos los `Unknown` (37 con los reales); se informa tras cada pedido y al terminar descargados = total (AC-07, FR-008); `EstadoIngesta` devuelve `EnCurso(descargados, total)` tras un corte
- [ ] T096 [P] [US5] Escribir `KbRestaurador/Tests/Features/Ingesta/CorteYReanudacionTests.cs`: por cada caso (500, 302 con `Location`, 403, sin respuesta, tiempo agotado) la ingesta se detiene, no pide el `Location` ni repite el recurso, el mensaje dice que se puede volver a iniciar y al reiniciar reanuda como en AC-06 (AC-54)
- [ ] T097 [US5] Ver fallar T094 a T096

### Implementation for User Story 5

- [ ] T098 [US5] Completar `KbRestaurador/Features/Ingesta/EstadoIngesta.cs`: `EnCurso(COUNT(recurso), total)` con total = 2 + valores de `filters` cuando ese recurso está guardado
- [ ] T099 [US5] Completar `KbRestaurador/Features/Ingesta/Ingerir.cs`: si hay instantánea `en_curso`, limpia con `AlmacenRecursos.Limpiar`, revalida desde disco los recursos con fila y pide solo los que faltan; informa `ProgresoIngesta` por `IProgress` tras cada pedido (FR-006, FR-008, research R-06)
- [ ] T100 [US5] Actualizar `KbRestaurador/UI/Principal/PantallaPrincipalViewModel.cs` y `PantallaPrincipalView.xaml`: en curso o cortada, botón "Retomar descarga" y progreso "N de T recursos" ("N recursos" mientras T no se conoce), también al reabrir la app con la ingesta sin completar (FR-008)
- [ ] T101 [US5] Correr `dotnet test KbRestaurador/KbRestaurador.slnx`: T094 a T096 y los de US1 en verde sin modificarlos

**Checkpoint**: tanda 3 completa: las cinco historias funcionan.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: durabilidad y portabilidad con todos los tipos de dato, publicación y verificación
manual.

- [ ] T102 [P] Escribir `KbRestaurador/Tests/Infrastructure/DurabilidadTests.cs`: guardar una afirmación, un término, una marca de acervo, una obra y el último proceso; sin cerrar la conexión, copiar `kb.sqlite`, `-wal` y `-shm` a otra carpeta (estado de un corte) y abrir la copia: están todos (AC-46, FR-038); correr y, si falla, corregir el código, no el test
- [ ] T103 [P] Escribir `KbRestaurador/Tests/Infrastructure/PortabilidadTests.cs`: con un dato de cada tipo, cerrar, copiar la carpeta completa a otra ruta y abrir: están la instantánea y los datos, y ninguna fila guarda rutas absolutas (AC-44); copiar `datos/` como respaldo, cambiar datos, cerrar, copiar el respaldo encima y abrir: se ven los del respaldo (AC-45)
- [ ] T104 Agregar la instrumentación de medición bajo `#if MEDICION` en `KbRestaurador/UI/Comun/Medicion.cs` (cronómetro desde el evento de la acción hasta `Dispatcher` en `DispatcherPriority.Loaded`, registrado en `datos/medicion.tsv`) y llamarla desde buscar, abrir ficha y guardar afirmación; verificar que la compilación de entrega no la incluye (quickstart M-7)
- [ ] T105 Publicar con `dotnet publish KbRestaurador/KbRestaurador.csproj -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o publish/` y verificar que `publish/` tiene `KbRestaurador.exe` con `e_sqlite3.dll` y las DLL nativas de WPF al lado, y que nada se extrae a `%TEMP%` (research R-10)
- [ ] T106 [P] Correr `dotnet list KbRestaurador/KbRestaurador.slnx package --vulnerable` y registrar el resultado (constitución X)
- [ ] T107 Ejecutar los escenarios manuales M-1 a M-7 de `specs/001-armador-base-conocimiento/quickstart.md` con `publish/KbRestaurador.exe` (M-1 paso 3 solo con D-07) y completar la tabla de la máquina de M-7 en ese archivo
- [ ] T108 Correr `dotnet test KbRestaurador/KbRestaurador.slnx` completo (sin red) y confirmar 0 warnings, 0 fallas y arquitectura en verde

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: sin dependencias.
- **Foundational (Phase 2)**: depende de Setup; bloquea todas las historias.
- **US1 (Phase 3)** y **US2 (Phase 4)**: dependen solo de Foundational (US2 usa
  `ConstructorDeBase`, no la ingesta).
- **US3 (Phase 5)**: depende de Foundational; usa `Clasificacion`/`Fuente` de US2 (T051) para las
  afirmaciones del conjunto, y la UI usa la lista de procesos de US2.
- **US4 (Phase 6)**: depende de US2 (extiende `ListarProcesos`, `AbrirFicha` y su UI). La guarda
  de rendimiento (T085) usa además `Ingerir` (US1) y `GuardarObra` (US3).
- **US5 (Phase 7)**: depende de US1 (extiende `Ingerir` y `EstadoIngesta`).
- **Polish (Phase 8)**: depende de todas las historias (AC-44 y AC-46 necesitan un dato de cada
  tipo, incluida la marca de acervo de US4).

### Within Each User Story

- Tests primero; "Ver fallar" antes de cualquier implementación; los tests no se modifican.
- `Dominio` → `Externos`/`Infrastructure` → `Features` → `UI`.
- La historia termina con `dotnet test` en verde antes de pasar a la siguiente prioridad.

### Parallel Opportunities

- Setup: T002 y T004 en paralelo con T001/T003.
- Foundational: los tests T006 a T011 entre sí; T013, T014, T015 y T018 entre sí; T020.
- US1: tests T023 a T029 entre sí; T031, T033 y T034 entre sí.
- US2: tests T042 a T049 entre sí; T051 a T053; T057 a T059.
- US3: tests T064 a T069; T071, T072 y T074.
- US4: tests T081 a T085; T087 y T088.
- US5: tests T094 a T096.
- Con dos personas, tras Foundational: una hace US1 → US5 (ingesta) y otra US2 → US4 → US3.

---

## Parallel Example: User Story 1

```text
# Tests de US1 juntos:
Task: "HandlerAtlasFalso en KbRestaurador/Tests/Soporte/HandlerAtlasFalso.cs"
Task: "Fixtures sintéticos en KbRestaurador/Tests/Fixtures/Atlas/Sinteticos/"
Task: "LectorAtlasTests en KbRestaurador/Tests/Externos/Atlas/LectorAtlasTests.cs"
Task: "ClienteAtlasTests en KbRestaurador/Tests/Externos/Atlas/ClienteAtlasTests.cs"

# Modelos y cliente juntos:
Task: "ModelosAtlas en KbRestaurador/Externos/Atlas/ModelosAtlas.cs"
Task: "ClienteAtlas en KbRestaurador/Externos/Atlas/ClienteAtlas.cs"
Task: "TiposIngesta en KbRestaurador/Features/Ingesta/TiposIngesta.cs"
```

## Parallel Example: User Story 2

```text
Task: "BorradorTests en KbRestaurador/Tests/Dominio/BorradorTests.cs"
Task: "GuardarTerminoTests en KbRestaurador/Tests/Features/Vocabulario/GuardarTerminoTests.cs"
Task: "AbrirFichaTests en KbRestaurador/Tests/Features/Curaduria/AbrirFichaTests.cs"
Task: "LeerAtribucionTests en KbRestaurador/Tests/Features/Atribucion/LeerAtribucionTests.cs"
```

## Parallel Example: User Story 3

```text
Task: "ValidacionObraTests en KbRestaurador/Tests/Dominio/ValidacionObraTests.cs"
Task: "ReglaDeDecisionTests en KbRestaurador/Tests/Dominio/ReglaDeDecisionTests.cs"
Task: "ResumenTests en KbRestaurador/Tests/Dominio/ResumenTests.cs"
```

---

## Implementation Strategy

### MVP primero (tanda 1: US1 + US2)

1. Phase 1 y Phase 2.
2. Phase 3 (US1): la instantánea existe y es fiel al Atlas. **Validar** con los fixtures reales.
3. Phase 4 (US2): la base es cargable. **Validar** con el Independent Test y el escenario M-3.
4. Ese es el MVP mínimo útil: la tanda 1 del PRD. US1 sola no le sirve al restaurador sin la ficha.

### Entrega incremental

1. Tanda 1 (US1 + US2) → demo.
2. Tanda 2 (US3) → el restaurador puede medir si el esquema alcanza (va antes que US4 y US5).
3. Tanda 3 (US4 y US5) → apoyo a la carga.
4. Polish → publicación y escenarios manuales.

### Forma de trabajo

- Un paso por vez: cada tarea (o cada "tests → ver fallar → implementar" de un archivo) se cierra
  mostrando qué cambió y cómo se verificó, antes de la siguiente.
- Commits solo cuando se piden.

---

## Notes

- [P] = otro archivo, sin dependencias incompletas.
- [Story] traza cada tarea a su historia.
- Ningún test necesita red; la ingesta real contra el Atlas requiere D-07 y no forma parte de las
  tareas automáticas.
- Evitar: tareas vagas, dos tareas sobre el mismo archivo marcadas [P], dependencias entre
  historias que rompan su independencia.

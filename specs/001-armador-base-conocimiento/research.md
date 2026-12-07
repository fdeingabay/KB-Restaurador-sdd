# Research: Armador de Base de Conocimiento (MVP)

**Fecha**: 2026-12-06 · **Plan**: [plan.md](plan.md) · **Spec**: [spec.md](spec.md)

El stack lo fijan `AGENTS.md` y el PRD (.NET 10, WPF, SQLite con `Microsoft.Data.Sqlite`, xUnit,
`HttpClient`, `System.Text.Json`, `SHA256`). Esta investigación no lo revisa: resuelve lo que la
spec deja al plan (límite de tamaño, clasificación de fallas, máquina de medición) y las decisiones
de diseño que el stack no cierra solo.

Fuente de los datos del Atlas: los recursos reales capturados el 2026-11-15 en el repositorio
hermano `KB-Restaurador-V2` (`tests/KbRestaurador.Core.Tests/Fixtures/Reales/`, con
`manifiesto.tsv` de URL, hash y tamaño). No se hizo ningún pedido nuevo al Atlas (D-07, R-07).

---

## R-01 · Forma de los tres recursos del Atlas

- **Decisión**: el contrato de entrada es el de [contracts/atlas.md](contracts/atlas.md), derivado
  de los recursos reales. Correspondencia con el PRD:

  | PRD | Recurso | Ruta JSON |
  |---|---|---|
  | Faceta (id, nombre) | `filters` | `[*].types[*]` (`id`, `name`) |
  | Valor (id, nombre) | `filters` | `[*].types[*].items[*]` (`id`, `name`) |
  | Sección | `sections/with-relations` | `[*]` (`id`, `name`) |
  | Tipo | `sections/with-relations` | `[*].image_types[*]` |
  | Proceso | `sections/with-relations` | `[*].image_types[*].images[*]` |
  | Espécimen | `sections/with-relations` | `[*].image_types[*].images[*].subtypes[*]` |
  | Entrada de la matriz | `process-search?items=<id>` | mismo árbol, filtrado: cada `subtypes[*].id` tiene el valor |

- **Cifras de la instantánea real**: 3 vistas, 9 facetas, 35 valores (5 `Unknown`: ids 143, 167,
  71, 103, 123 → 30 en el vocabulario), 4 secciones, 38 tipos, 42 procesos, 232 especímenes.
  Total de recursos de una ingesta: 1 + 1 + 35 = **37**. Pares proceso-valor: 42 × 30 = **1260**.
  El recurso más grande es `sections/with-relations` (4,6 MB, con prosa); `process-search` vacío
  llega como `[]` (2 bytes).
- **Lectura estricta en lo que se usa, indiferente a lo demás**: se exigen los campos de la tabla
  con su tipo (`id` entero, `name` string, colecciones como arreglo); los demás campos (prosa,
  fechas, `position`, imágenes) se ignoran y quedan solo en el crudo. El orden es el del arreglo,
  no `position` (FR-016, FR-024: "en el orden del recurso").
- **Rationale**: es lo mínimo que exige el PRD (RF-01 a RF-03) y deja que el Atlas agregue campos
  sin romper la ingesta, sin dejar pasar un cambio de estructura en lo que importa (RF-34).
- **Alternativas descartadas**: deserializar a clases con todos los campos (acopla a prosa que no se
  importa); usar `position` para ordenar (es string y no lo pide el PRD).

## R-02 · Límite de tamaño por recurso (FR-007a: "que fija el plan")

- **Decisión**: **32 MiB** por recurso. Se lee el cuerpo como flujo y se corta al pasar el límite,
  sin cargarlo entero: supera el límite → "contenido que no cierra" (FR-007).
- **Rationale**: 7 veces el recurso más grande observado (4,6 MB); acota memoria y disco ante una
  respuesta anómala (constitución X: entrada no confiable).
- **Alternativas**: 10 MiB (margen corto si el Atlas suma prosa); sin límite (lo prohíbe RF-34).

## R-03 · Clasificación de fallas: corte vs. contenido que no cierra (FR-007, FR-007a)

- **Decisión**:

  | Situación | Clase | Efecto |
  |---|---|---|
  | Sin respuesta, error de red, DNS, TLS | Corte | se detiene, conserva lo descargado |
  | Tiempo de espera agotado (**30 s** por pedido) | Corte | ídem |
  | HTTP 5xx, 429 (bajar el ritmo) | Corte | ídem |
  | HTTP 3xx (no se siguen redirecciones) | Corte | ídem; el mensaje dice que el Atlas respondió distinto |
  | Otros 4xx (400, 401, 403…) | Corte | ídem; el mensaje nombra el código |
  | Cierre de la aplicación durante la ingesta | Corte | ídem (cancelación) |
  | HTTP 404 o 410 | Contenido que no cierra ("recurso inexistente") | se descarta todo |
  | JSON inválido, campo faltante o de otro tipo | Contenido que no cierra | se descarta todo |
  | Más de 32 MiB | Contenido que no cierra | se descarta todo |
  | Faceta fuera de la tabla de FR-014 | Contenido que no cierra | se descarta todo |
  | Faceta de la tabla ausente de `filters` | Contenido que no cierra | se descarta todo |
  | Id repetido de faceta, valor, sección, tipo, proceso o espécimen | Contenido que no cierra | se descarta todo |
  | Espécimen de una búsqueda que no está en el catálogo | Contenido que no cierra | se descarta todo |
  | Espécimen de una búsqueda bajo otro proceso que en el catálogo | Contenido que no cierra ("espécimen en más de un proceso") | se descarta todo |
  | Error al escribir en la carpeta de datos (disco lleno, permisos) | Corte (FR-037) | se informa; lo guardado se conserva |

- **Rationale**: otros 4xx y 3xx se tratan como corte porque descartar lo descargado ante una
  falla que puede ser pasajera contradice "ningún error pierde lo que ya cargó" (constitución V).
  No seguir redirecciones garantiza que ningún pedido salga del host del Atlas (FR-036, AC-48).
  Confirmado el 2026-12-06 e incorporado al PRD (RF-06, AC-54) y a la spec (FR-007a, AC-54).
- **Faceta de la tabla ausente**: AC-17 exige las nueve facetas en la ficha; mostrar una vacía
  ocultaría un cambio del Atlas (constitución II: interrumpir antes que seguir). Confirmado el
  2026-12-06 e incorporado al PRD (RF-34, AC-52) y a la spec (FR-007, AC-52).
- **Alternativas**: reintentos automáticos (los prohíbe FR-007a); tratar todo 4xx como inexistente
  (pierde lo descargado ante un 403 pasajero).

## R-04 · Ritmo de pedidos (FR-009, AC-50)

- **Decisión**: un bucle secuencial (`await` de cada pedido antes del siguiente) y una espera de
  **1 s antes de cada pedido**, incluido el primero de cada intento, medida con `TimeProvider`
  (BCL). Así nunca hay dos pedidos a menos de 1 s, ni siquiera entre un corte y una reanudación
  inmediata. Una ingesta completa dura ≈ 37 s más el tiempo de respuesta.
- **Tests**: `FakeTimeProvider` (`Microsoft.Extensions.TimeProvider.Testing`, solo en el proyecto
  de tests) y un `HttpMessageHandler` falso que sirve fixtures y registra hora y URL de cada
  pedido. Sin red.
- **Alternativas**: medir desde el fin del pedido anterior (falla entre intentos); un rate limiter
  de `System.Threading.RateLimiting` (dependencia sin necesidad).

## R-05 · Guardado de recursos crudos con su hash (FR-004)

- **Decisión**: por cada respuesta: SHA-256 de los bytes recibidos → escribir
  `datos/recursos/<sha256>.json.tmp` con `Flush(true)` → releer y recomputar el hash; si no
  coincide, falla de guardado (corte) → `File.Move` a `<sha256>.json` → en **una transacción**,
  insertar la fila del recurso (URL, hash, tamaño, fecha, orden). El recurso cuenta como
  descargado solo si existe la fila. Al reanudar se borran los `.tmp` y los archivos sin fila.
- **Nombre de archivo**: derivado del hash, nunca de la URL (constitución X). Dos URL con contenido
  idéntico (p. ej. dos búsquedas vacías `[]`) comparten archivo; la fila por URL es la que cuenta.
- **Rationale**: "archivo y huella guardados juntos" sin estados intermedios visibles; el hash se
  verifica una sola vez, al guardar.

## R-06 · Flujo de la ingesta y carga de los datos importados

- **Decisión**: dos fases.
  1. **Descarga** (reanudable): `filters` → `sections/with-relations` → una búsqueda por cada valor
     de cada faceta, en el orden de `filters`, incluido `Unknown`. Cada recurso se valida al llegar
     (las búsquedas, contra el catálogo ya descargado); al reanudar se revalidan desde disco los ya
     guardados.
  2. **Carga**: con los 37 recursos guardados y validados, una sola transacción inserta facetas,
     valores, secciones, tipos, procesos, especímenes y matriz, y marca la instantánea como
     **completa**.
- **Rationale**: la instantánea nunca queda "a medio importar"; "no queda instantánea completa"
  (FR-007) se cumple por construcción; descartar es borrar las filas de recursos, los archivos y la
  instantánea en curso.
- **Alternativas**: importar recurso por recurso (deja tablas a medio llenar que hay que limpiar).

## R-07 · SQLite: durabilidad, esquema y acceso

- **Decisión**:
  - `PRAGMA journal_mode=WAL`, `synchronous=FULL` (con `NORMAL`, en WAL, un corte de energía puede
    perder la última transacción confirmada: no cumple RNF-05), `foreign_keys=ON`.
  - Una transacción por dato guardado (afirmación, término, marca, obra con sus observaciones,
    último proceso abierto, recurso).
  - Esquema versionado con `PRAGMA user_version` y migraciones como SQL embebido en código,
    aplicadas al abrir.
  - ADO.NET directo, SQL parametrizado. Sin ORM ni Dapper: ≈ 12 tablas y consultas simples no
    justifican otra dependencia (constitución VIII, X).
  - Restricciones en la base, además de en el dominio: `CHECK` de clasificación y fuente, `UNIQUE`
    del identificador de obra, FK con `ON DELETE CASCADE` de observaciones.
- **Respaldo (AC-45)**: copiar la carpeta con la aplicación cerrada lleva `.sqlite`, `-wal` y
  `-shm`; SQLite aplica el WAL al abrir. Al cerrar normalmente se hace checkpoint para que el
  `.sqlite` quede solo.

## R-08 · Una sola instancia por carpeta de datos (FR-035)

- **Decisión**: archivo `datos/.bloqueo` abierto con `FileShare.None` durante toda la vida de la
  aplicación. Si no se puede abrir porque otro proceso lo tiene, la segunda instancia avisa
  "La aplicación ya está abierta" y se cierra sin tocar nada. El sistema operativo libera el
  bloqueo si el proceso muere (corte).
- **Alternativas**: `Mutex` con nombre (es por máquina, no por carpeta: impediría usar dos copias en
  carpetas distintas, y no detecta la misma carpeta en un recurso de red).

## R-09 · Carpeta de datos y permisos (FR-037, RNF-04)

- **Decisión**: `Path.Combine(AppContext.BaseDirectory, "datos")`. Al iniciar: crear la carpeta,
  escribir y borrar un archivo de prueba, abrir la base. Si algo falla, pantalla de error que pide
  copiar la aplicación a una carpeta con permiso de escritura, sin habilitar ninguna función.
- `CarpetaDatos` recibe la ruta por constructor: la aplicación pasa la de `AppContext.BaseDirectory`
  y los tests una carpeta temporal propia. Nunca se usa `Environment.SpecialFolder` ni el registro.

## R-10 · Publicación portable y arranque < 5 s (FR-035, AC-41, AC-42)

- **Decisión**: `dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true`
  (comando de `AGENTS.md`), con `PublishReadyToRun=true` para acortar el arranque y
  `IncludeNativeLibrariesForSelfExtract=false`: las DLL nativas (SQLite `e_sqlite3.dll` y las de
  WPF) quedan junto al `.exe`; embebidas se extraerían a `%TEMP%`, fuera de la carpeta.
  `DebugType=embedded` en Release. Sin trimming (WPF no lo soporta).
- **Entrega**: la carpeta `publish/` completa (`.exe`, DLL nativas y `datos/` al crearse).
- **Riesgo conocido** (del intento anterior): Smart App Control puede bloquear un `.exe` sin firmar.
  Firmar no está en el PRD; el checklist de entrega pide verificarlo en la máquina del restaurador.

## R-11 · Medición de rendimiento (AC-49, AC-41)

- **Decisión**:
  - **Guarda automática**: un test de integración arma una base completa (1260 pares clasificados,
    20 obras) y mide 100 repeticiones de buscar, abrir ficha y guardar afirmación sobre procesos
    distintos en los casos de uso; falla si el p95 ≥ 500 ms. Cubre el núcleo, no el dibujado.
  - **Medición de aceptación**: en la máquina del restaurador o, si no está disponible, en una de
    características iguales o menores, con el procedimiento de [quickstart.md](quickstart.md)
    (cronómetro en la UI desde el evento de la acción hasta `Dispatcher` en
    `DispatcherPriority.Loaded`, registrado en un archivo de medición dentro de la carpeta de datos
    solo en compilaciones de medición).
  - **Máquina de referencia**: se documenta en `quickstart.md` al medir (CPU, RAM, tipo de disco,
    versión de Windows). Hoy no se conocen las características de la máquina del restaurador:
    pedirlas antes de la medición de aceptación.
- **Escala**: 42 procesos, 30 valores, 1260 pares, decenas de obras. Todo entra en memoria; las
  consultas son triviales para SQLite. El riesgo de rendimiento está en el dibujado de WPF
  (9 grillas por ficha), no en los datos: grillas sin virtualización compleja y sin bindings
  pesados.

## R-12 · Interfaz: MVVM sin framework

- **Decisión**: WPF con MVVM a mano: una clase base con `INotifyPropertyChanged` y un
  `ComandoRelevo` (`ICommand`) de pocas líneas. Una ventana principal con la lista de procesos y un
  `ContentControl` que muestra el viewmodel actual (pantalla principal, ficha, conjunto de control,
  reporte) con `DataTemplate` por tipo. La raíz de composición es `App.xaml.cs` (namespace
  `KbRestaurador`, fuera de `UI`): crea `CarpetaDatos`, `BaseDeDatos`, el cliente del Atlas y los
  casos de uso, y se los pasa a los viewmodels.
- **Rationale**: `CommunityToolkit.Mvvm` ahorraría poco código a cambio de una dependencia y un
  generador; la constitución pide dependencias mínimas.
- **Asíncrono**: la ingesta corre en segundo plano con `IProgress<ProgresoIngesta>`; el resto de los
  casos de uso es sincrónico y rápido (< 500 ms).
- **Cultura**: `es-AR` para números y porcentajes (coma decimal: "66,7 %"). Todos los textos son
  literales en español en el XAML y los viewmodels; no hay archivos de recursos porque hay un solo
  idioma (FR-039).

## R-13 · Reglas puras en `Dominio`

- **Decisión**: en `Dominio` viven, como funciones puras sin E/S: la tabla de vistas y facetas
  (FR-014), la regla de decisión (FR-030) con su explicación (FR-031), el resumen con redondeo
  (FR-032: `Math.Round(100m * cantidad / total, 1, MidpointRounding.AwayFromZero)`, con
  `decimal`), la cobertura (FR-021), el borrador
  "N de M" (FR-015, FR-016), la validación de una obra (FR-027), la validación de una afirmación
  (FR-020) y el filtrado y orden de la lista (FR-024).
- **Comparaciones de texto**:
  - Búsqueda por nombre: `Contains(texto, StringComparison.OrdinalIgnoreCase)` ("sin distinguir
    mayúsculas"; no se ignoran tildes porque el PRD no lo pide y los nombres del Atlas están en
    inglés).
  - Desempate por nombre de la A a la Z: comparador de `CultureInfo.InvariantCulture` sin
    distinguir mayúsculas y, a igualdad, ordinal (orden total y determinista).
  - `Unknown`: comparación ordinal exacta del nombre del valor (`"Unknown"`); otra grafía no se
    corrige y entra al vocabulario (AGENTS.md: no corregir en silencio).
  - Identificador de obra: único con comparación exacta; se rechaza vacío o solo espacios.
- **Puestos con empate**: ranking de competencia ("1, 1, 3").

## R-14 · Red mínima verificable (FR-036, AC-47, AC-48)

- **Decisión**: el único `HttpClient` se crea en `Externos/Atlas` con
  `SocketsHttpHandler { AllowAutoRedirect = false }`, base fija
  `https://www.rit.edu/ipi/graphicsatlas/api/images/` y solo tres métodos (`Filters`,
  `SectionsWithRelations`, `ProcessSearch(idValor)`). El test de arquitectura verifica que ningún
  otro namespace use `System.Net.Http`. La ingesta es el único caso de uso que recibe el cliente.
- **Rationale**: AC-48 queda cubierto por construcción y por test (handler que registra cada URL);
  AC-47 se verifica además a mano con el monitor de recursos de Windows (quickstart).

## R-15 · Estrategia de tests

- **Decisión**: un proyecto `Tests/KbRestaurador.Tests.csproj` (`net10.0-windows`, referencia a la
  app) con:
  - **Unitarios** sobre `Dominio` (regla de decisión, cobertura, borrador, validaciones, resumen).
  - **Integración** sobre cada slice de `Features` contra SQLite real en archivo, en una carpeta
    temporal por test, y fixtures del Atlas (reales copiados de `KB-Restaurador-V2` con su
    `manifiesto.tsv`, más sintéticos para AC-01, AC-02, AC-52, AC-53, AC-55, AC-56).
  - **Durabilidad (AC-46)**: confirmar un dato de cada tipo y, sin cerrar la conexión, copiar
    `.sqlite`, `-wal` y `-shm` a otra carpeta (el estado que deja un corte) y abrir la copia.
  - **Arquitectura**: `NetArchTest.Rules` sobre la tabla de dependencias de `AGENTS.md` y sobre el
    uso de `System.Net.Http`.
  - **Rendimiento**: R-11.
  - **Fuera de los tests automáticos**: lo que depende de la pantalla o de la máquina (AC-15 y
    FR-039 en la UI, AC-31 con corte real, AC-40, AC-41, AC-42, AC-43, AC-47, AC-49 de aceptación)
    tiene su escenario manual en `quickstart.md`.
- **Paquetes de tests** (versión exacta fijada al crear el proyecto): `xunit.v3`,
  `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `NetArchTest.Rules`,
  `Microsoft.Extensions.TimeProvider.Testing`. Ninguno entra al `.exe`.

## R-16 · Inconsistencias detectadas en `AGENTS.md` (a corregir allí, no en silencio)

1. Los comandos se corren desde la raíz del repositorio, pero la solución está en
   `KbRestaurador/`: `dotnet restore` y `dotnet test` sin argumentos no la encuentran desde la
   raíz. **Resuelto el 2026-12-06**: `AGENTS.md` ahora nombra la ruta en cada comando (la
   solución para `restore` y `test`, el `.csproj` para `run` y `publish`).
2. `dotnet new sln` en .NET 10 crea `.slnx` por defecto; `AGENTS.md` decía `.sln`. **Resuelto el
   2026-12-06**: se adopta `KbRestaurador.slnx` (formato por defecto, XML legible sin GUIDs,
   soportado por el SDK, Visual Studio y Rider); `AGENTS.md`, el plan y el quickstart lo usan.

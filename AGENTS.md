# KB Restaurador

## Propósito
Herramienta de escritorio offline para que un restaurador cargue su criterio de identificación de procesos fotográficos (típico / posible / excluyente sobre 9 facetas), partiendo de datos del Graphics Atlas de IPI.
Mide con un conjunto de control de obras ya dictaminadas si el esquema reproduce sus dictámenes. Spec completa: `docs/PRD.md` (PRD-002).

## Stack
- Windows 11. Se entrega como `.exe` portable: sin instalador ni permisos de administrador.
- .NET 10 (LTS) · C# · WPF · xUnit.
- SQLite vía `Microsoft.Data.Sqlite` (trae su propio SQLite, no depende del sistema). Modo WAL. Una transacción por cada dato guardado (RNF-05, AC-46).
- La carpeta de datos junto al `.exe` guarda la base SQLite y los recursos crudos de cada instantánea con su hash (RF-04). Se ubica con `AppContext.BaseDirectory`; no usar `Assembly.Location`, que en single-file viene vacío.
- Núcleo: `HttpClient` (HTTP), `System.Text.Json` (JSON), `SHA256` (hash de recursos).
- Layout: una sola carpeta de solución, con subcarpetas por alcance (VSA + Clean Architecture):
  ```
  KbRestaurador/
    KbRestaurador.slnx
    KbRestaurador.csproj        app WPF (net10.0-windows)
    UI/                         vistas y viewmodels, una subcarpeta por feature
    Features/                   un slice por sección del PRD; cada RF vive en su slice
      Ingesta/  Vocabulario/  Curaduria/  Validacion/  Atribucion/
    Dominio/                    tipos y reglas puras compartidas (sin SQLite, HTTP, disco ni WPF)
    Infrastructure/             SQLite, carpeta de datos, hash, transacción por guardado
    Externos/Atlas/             cliente HTTP y formato crudo del Atlas
    Tests/
      KbRestaurador.Tests.csproj  xUnit; referencia a KbRestaurador.csproj
      Fixtures/
  ```
- Los tests tienen su propio `.csproj` para que xUnit no quede dentro del `.exe`. `KbRestaurador.csproj`
  excluye `Tests/**` (`<Compile Remove>`, y lo mismo para XAML y recursos).
- Reglas de dependencia (los namespaces siguen a las carpetas):

  | Carpeta | Puede usar | No puede usar |
  |---|---|---|
  | `UI` | `Features`, `Dominio` | `Infrastructure`, `Externos` |
  | `Features/X` | `Dominio`, `Infrastructure`, `Externos` | `UI`, internos de otra feature |
  | `Dominio` | nada | todo lo demás |
  | `Infrastructure`, `Externos` | `Dominio` | `UI`, `Features` |

  Las verifica un test de arquitectura en `Tests/` (`NetArchTest.Rules`).
- Sin mediator (ni MediatR ni Wolverine), sin repositorios genéricos ni capas de mapeo: cada slice
  expone clases de caso de uso que el viewmodel llama directo. Toda abstracción nueva se justifica por escrito.

## Cómo correr
Desarrollar en Windows nativo (PowerShell), no en WSL: WPF solo corre en Windows.
Prerrequisitos: .NET 10 SDK (Visual Studio o Rider opcionales).

```powershell
# Desde la raíz del repositorio
dotnet restore KbRestaurador/KbRestaurador.slnx            # instalar dependencias
dotnet run --project KbRestaurador/KbRestaurador.csproj     # levantar en desarrollo
dotnet test KbRestaurador/KbRestaurador.slnx               # tests (sin red)
dotnet publish KbRestaurador/KbRestaurador.csproj -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o publish/
                                                            # .exe portable en publish/ (con las DLL nativas al lado)
```

## Cómo desarrollar
- TDD estricto: primero se escriben los tests y se corren para verlos fallar; recién después se
  escribe el código que los hace pasar, **sin modificar los tests**. Si para que compilen hace
  falta, se agrega solo la firma de la API, con cuerpos que lanzan `NotImplementedException`.
- Si un test parece estar mal, se avisa antes de cambiarlo; no se ajusta para que pase.
- Un commit por tarea: al terminar cada tarea de `specs/<feature>/tasks.md` (T001, T002…),
  se commitean solo los archivos de esa tarea, en formato Conventional Commits y con el ID de
  la tarea en el cuerpo. Sin push. La tarea está terminada cuando está marcada como hecha y
  los tests están en verde; en las tareas de escribir tests y de verlos fallar, los tests
  nuevos todavía no compilan o fallan por la razón esperada. Después del commit se muestra qué
  cambió y cómo se verificó, y se espera la revisión antes de empezar la tarea siguiente. La
  regla vale solo para esas tareas: cualquier otro cambio se commitea únicamente cuando se pide.
- Cada test que verifica un criterio de aceptación lo declara con `[Trait("AC", "AC-03")]`
  (uno por criterio), para poder correrlo con `dotnet test --filter "AC=AC-03"`.
- Validación por historia: al cerrar cada historia de usuario (su checkpoint en la lista de
  tareas), se arma una tabla con cada criterio de aceptación de la historia, los tests que lo
  declaran y su resultado. Un criterio sin test o con un test que falla bloquea el cierre. Los
  criterios que solo se ven en la interfaz se marcan para revisión manual. Se espera la
  aprobación antes de empezar la historia siguiente.

## Qué NO hacer
- No marcar nada como **excluyente** a partir de los datos del Atlas, aunque ningún espécimen tenga ese valor. Lo excluyente lo carga solo el restaurador; un valor no observado es **sin datos** (RF-16, RF-18, R-03, R-06).
- No corregir ni completar en silencio los datos del Atlas (mayúsculas, espacios, typos, datos faltantes). La ingesta no pierde ni inventa facetas, valores, procesos ni especímenes (AC-01 a AC-03); si algo no cierra, se interrumpe en vez de seguir (RF-34). `Unknown` se registra, pero no entra al vocabulario (RF-33).
- No guardar datos fuera de la carpeta junto al `.exe` (ni `%APPDATA%`/`Environment.SpecialFolder`, ni el registro). Respaldar debe ser copiar esa carpeta (RNF-04).
- No agregar features fuera del PRD (`docs/PRD.md`). Lo que no está en sus RF/RNF, o figura en "Fuera de Alcance", no se implementa.

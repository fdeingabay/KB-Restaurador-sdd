# Quickstart: validación del Armador de Base de Conocimiento

Guía para comprobar de punta a punta que la feature funciona. Lo automático corre con
`dotnet test`; lo que depende de la pantalla o de la máquina se verifica con los escenarios
manuales. Detalle de datos en [data-model.md](data-model.md); contratos en [contracts/](contracts/).

## Prerrequisitos

- Windows 11, PowerShell nativo (no WSL: WPF solo corre en Windows).
- .NET 10 SDK.
- Para la ingesta real: red y la autorización escrita de IPI (D-07). **Sin ella, no se ingesta
  contra el Atlas**: se valida con los fixtures.

## Compilar, probar y publicar

Desde la raíz del repositorio (mismos comandos que `AGENTS.md`):

```powershell
dotnet restore KbRestaurador/KbRestaurador.slnx
dotnet test KbRestaurador/KbRestaurador.slnx          # sin red; incluye arquitectura y rendimiento
dotnet run --project KbRestaurador/KbRestaurador.csproj
dotnet publish KbRestaurador/KbRestaurador.csproj -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o publish/
dotnet list KbRestaurador/KbRestaurador.slnx package --vulnerable   # antes de cada entrega (constitución X)
```

Resultado esperado: todos los tests en verde; `publish/` con `KbRestaurador.exe` y las DLL nativas.

Registro de la revisión de paquetes vulnerables (constitución X):

| Fecha | Comando | Resultado |
|---|---|---|
| 2026-12-09 | `dotnet list KbRestaurador/KbRestaurador.slnx package --vulnerable --include-transitive` (origen nuget.org) | Ningún paquete vulnerable, directo ni transitivo, en `KbRestaurador` ni en `KbRestaurador.Tests` |

## Qué cubren los tests automáticos

| Grupo | Criterios |
|---|---|
| Ingesta con fixtures reales y sintéticos, cliente falso con reloj falso | AC-01 a AC-07, AC-48, AC-50 a AC-57 |
| Curaduría y vocabulario sobre SQLite en archivo | AC-15 (datos), AC-16 a AC-18, AC-20, AC-22 a AC-30, AC-32 |
| Regla de decisión, explicación y resumen (unitarios + integración) | AC-21, AC-33 a AC-39, AC-58 |
| Durabilidad y portabilidad de la carpeta | AC-31 (dato), AC-44, AC-45, AC-46 |
| Rendimiento del núcleo (100 repeticiones, p95 < 500 ms) | AC-49 (guarda) |
| Arquitectura (dependencias y `System.Net.Http` solo en `Externos`) | constitución VIII, AC-47 (por construcción) |

El conjunto de AC-37 se arma a mano en un fixture con su resultado esperado escrito al lado
(descarte por un excluyente en cada vista, varios valores en una faceta, faceta no observada,
valor sin datos, desempate por posibles, empate en el primer lugar, obra sin candidatos, proceso
descartado por dos observaciones).

## Escenarios manuales

Cada uno con la aplicación publicada (`publish/KbRestaurador.exe`), salvo que se indique.

### M-1 · Primera apertura e ingesta (AC-04, AC-07, AC-32, AC-40, AC-57)

1. Copiar `publish/` a una carpeta nueva; doble clic en el `.exe`.
2. Esperado: pantalla principal con la atribución completa; lista y conjunto deshabilitados con el
   aviso de completar la ingesta.
3. "Descargar datos del Atlas" (solo con D-07): el progreso pasa a "N de 37 recursos" tras el
   primer pedido y termina en 37 de 37, sin otra intervención. Aparece la fecha de la instantánea
   y el botón ya no está.
4. Sin D-07: el paso 3 no se hace. La ingesta de punta a punta queda cubierta por los tests de
   integración con los fixtures reales; la app no tiene ninguna opción para apuntar a otro host.

### M-2 · Corte y reanudación (AC-06, AC-54)

1. Durante la ingesta, desconectar la red. Esperado: se detiene con el aviso de que se puede
   retomar y el progreso queda a la vista.
2. Cerrar y reabrir: la principal muestra el mismo progreso y "Retomar descarga".
3. Reconectar y retomar: el contador sigue desde N y termina en el total.

### M-3 · Ficha, idioma y reapertura (AC-15, AC-17, AC-31, FR-039)

1. Abrir "Silver Gelatin": 9 facetas en Objeto, Superficie, Magnificación, con "N de 31".
2. Cargar un término en español en un valor; recorrer todas las pantallas: ningún texto en inglés
   salvo nombres del Atlas.
3. Cerrar con la ficha abierta; reabrir → la misma ficha. Repetir terminando el proceso desde el
   Administrador de tareas → la misma ficha.

### M-4 · Portabilidad y respaldo (AC-41, AC-42, AC-44, AC-45)

1. En una máquina con Windows 11 sin .NET instalado y con usuario sin permisos de administrador,
   copiar la carpeta con una base completa y abrir con doble clic: abre sin pedir elevación y en
   menos de 5 s la pantalla inicial está completa (cronometrar desde el doble clic).
2. Copiar `datos/` como respaldo, cambiar datos, cerrar, copiar el respaldo encima, abrir: se ven
   los datos del respaldo.
3. Verificar que Smart App Control no bloquea el `.exe` (research R-10).

### M-5 · Sin red y sin conexiones salientes (AC-43, AC-47)

1. Con la instantánea completa, desconectar la red: todas las funciones salvo la ingesta andan.
2. Con la red conectada, abrir el Monitor de recursos (pestaña Red) y usar la app 5 minutos
   (fichas, afirmaciones, conjunto): 0 conexiones TCP de `KbRestaurador.exe`.

### M-6 · Carpeta sin escritura y doble instancia (FR-035, FR-037)

1. Copiar la app a una carpeta de solo lectura y abrir: mensaje de carpeta sin escritura y ninguna
   función habilitada; no se crea nada en otro lugar.
2. Con la app abierta, abrir el `.exe` otra vez: aviso "La aplicación ya está abierta" y la
   segunda se cierra.

### M-7 · Medición de rendimiento de aceptación (AC-49, AC-41)

1. Base completa (1260 pares clasificados, ≥ 20 obras), compilación de medición
   (`-p:DefineConstants=MEDICION`; la entrega no incluye el registro de tiempos).
2. 100 repeticiones de buscar, abrir ficha y guardar afirmación sobre procesos distintos; el
   registro de tiempos queda en `datos/medicion.tsv`.
3. Esperado: p95 < 500 ms por operación.
4. Registrar la máquina usada:

   | Dato | Valor |
   |---|---|
   | Máquina | Referencia (no es la del restaurador) |
   | CPU | No informado |
   | RAM | No informado |
   | Disco | No informado |
   | Windows | No informado |

   Medición del 2026-12-10: resultado informado como correcto (p95 < 500 ms); no se registraron
   los valores de p95 ni las características de la máquina, y no está confirmado que sean iguales
   o menores que las del restaurador.

   Si no es la del restaurador, debe ser de características iguales o menores (pedir sus datos
   antes de medir).

## Registro de los escenarios manuales

Ejecución con `publish/KbRestaurador.exe`, 2026-12-09 y 2026-12-10.

| Escenario | Resultado |
|---|---|
| M-1 | Bien, incluida la ingesta real del paso 3. |
| M-2 | Bien: se detuvo con el aviso, al reabrir mostró el progreso y "Retomar descarga", y al retomar siguió desde N hasta el total. |
| M-3 | Bien: ficha con 3 vistas y "N de 31"; reabre la misma ficha tras cerrar o terminar el proceso; textos visibles en español salvo nombres y atribución del Atlas (se corrigieron los nombres accesibles, `c7c97b3`). |
| M-4 | Bien: abrió sin pedir elevación en una máquina sin .NET, en 3 s; Smart App Control no lo bloqueó; el respaldo restaurado vuelve a sus datos. |
| M-5 | Bien: sin red funciona todo salvo la ingesta; 0 conexiones TCP durante el uso. |
| M-6 | Bien: carpeta sin escritura con su mensaje y sin crear nada; segunda instancia con "La aplicación ya está abierta." |
| M-7 | Informado como bien en una máquina de referencia; ver la nota del paso 4. |

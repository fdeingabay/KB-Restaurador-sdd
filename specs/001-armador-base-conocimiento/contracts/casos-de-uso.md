# Contrato: casos de uso por slice

Lo que cada slice de `Features` expone a la UI (la UI los llama directo, sin mediator). Firmas
orientativas en C#: los nombres de dominio siguen el PRD (constitución IX). Los tipos de resultado
viven en `Dominio` o en el propio slice; la UI nunca ve `Infrastructure` ni `Externos`.

Convenciones:

- Cada caso de uso es una clase que recibe sus dependencias concretas por constructor
  (`BaseDeDatos`, `CarpetaDatos`, `ClienteAtlas`, `TimeProvider`). Sin interfaces salvo que un test
  lo exija y se justifique por escrito.
- Las operaciones que guardan devuelven `Resultado` (éxito o `Falla` con mensaje en español). Una
  falla de guardado (disco lleno, permisos) no deja nada a medias: la transacción se revierte
  (FR-037).
- Las validaciones de dominio fallan con mensaje en español y no tocan la base.

## `Features/Ingesta` (FR-001 a FR-010, AC-01 a AC-07, AC-48, AC-50 a AC-57)

| Caso de uso | Firma | Notas |
|---|---|---|
| `EstadoIngesta` | `EstadoDeIngesta Leer()` | `SinInstantanea`, `EnCurso(descargados, total?)`, `Completa(fecha)` |
| `Ingerir` | `Task<FinDeIngesta> Ejecutar(IProgress<ProgresoIngesta>, CancellationToken)` | inicia o reanuda; no disponible si `Completa` (AC-57) |

- `ProgresoIngesta(int Descargados, int? Total)`: se informa tras cada pedido (FR-008).
- `FinDeIngesta`: `Completa` | `Cortada(mensaje)` (reanudable, AC-54) | `Interrumpida(mensaje que
  nombra el dato)` (se descartó todo, AC-52, AC-53, AC-55).
- La cancelación (cerrar la app) termina como `Cortada`.

## `Features/Vocabulario` (FR-011 a FR-013, AC-15, AC-16, AC-51)

| Caso de uso | Firma |
|---|---|
| `GuardarTermino` | `Resultado Ejecutar(int idValor, string? termino)` — vacío o espacios lo quita |

Los términos se leen como parte de la ficha y del formulario de obra.

## `Features/Curaduria` (FR-014 a FR-025, AC-17 a AC-32)

| Caso de uso | Firma | Notas |
|---|---|---|
| `ListarProcesos` | `IReadOnlyList<SeccionDeLista> Ejecutar(string textoBusqueda, bool soloAcervo)` | agrupado por sección, orden del catálogo; combina filtros (FR-024) |
| `AbrirFicha` | `FichaDeProceso Ejecutar(int idProceso)` | guarda `ultimo_proceso` en la misma llamada (FR-038) |
| `GuardarAfirmacion` | `Resultado Ejecutar(int idProceso, int idValor, Clasificacion, Fuente)` | `Fuente = Atlas | Criterio(justificacion?)`; sin fuente no compila ni guarda |
| `RetirarAfirmacion` | `Resultado Ejecutar(int idProceso, int idValor)` | pasar a sin datos |
| `MarcarAcervo` | `Resultado Ejecutar(int idProceso, bool presente)` | |
| `PantallaInicial` | `PantallaDeInicio Ejecutar()` | `Ficha(idProceso)` o `Principal` (FR-025) |

`FichaDeProceso`: proceso (nombre, sección, tipo, M, en acervo), cobertura, y por vista → faceta
(nombre Atlas y español) → filas (valor con término Atlas y español opcional, N, afirmación vigente
o sin datos). Valores en el orden de `filters`, sin `Unknown`.

## `Features/Validacion` (FR-026 a FR-033, AC-33 a AC-39, AC-21, AC-58)

| Caso de uso | Firma |
|---|---|
| `ListarObras` | `IReadOnlyList<ObraResumida> Ejecutar()` |
| `LeerObra` | `ObraDeControl Ejecutar(int idObra)` |
| `GuardarObra` | `Resultado<int> Ejecutar(ObraEditada)` — alta si `Id` es nulo, edición si no (FR-027, FR-028) |
| `BorrarObra` | `Resultado Ejecutar(int idObra)` |
| `EjecutarConjunto` | `Resultado<Ejecucion> Ejecutar()` — falla si no hay obras (FR-030) |

`EjecutarConjunto` lee procesos, afirmaciones y obras, y delega en la regla pura de `Dominio`
(`ReglaDeDecision.Evaluar`, `Resumen.Calcular`). No escribe (FR-033).

## `Features/Atribucion` (FR-034, AC-40)

| Caso de uso | Firma |
|---|---|
| `LeerAtribucion` | `Atribucion Ejecutar()` — fuente, aviso y dirección como constantes |

## Arranque (raíz de composición, `App.xaml.cs`)

No es un slice: abre `CarpetaDatos` (bloqueo, sondeo de escritura, base con migraciones) y, según el
resultado, muestra la ventana principal o una pantalla de error sin funciones (FR-035, FR-037).

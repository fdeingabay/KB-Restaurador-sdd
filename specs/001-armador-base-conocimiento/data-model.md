# Data Model: Armador de Base de Conocimiento (MVP)

**Fecha**: 2026-12-06 · **Plan**: [plan.md](plan.md) · Decisiones en [research.md](research.md)

Dos grupos de datos, separados en tablas distintas:

- **Importados** (de la instantánea): solo los escribe la ingesta, en una transacción al completarse
  (research R-06). Nunca se modifican después.
- **Del restaurador**: afirmaciones, términos en español, marcas de acervo, obras de control y
  estado de sesión. Uno por transacción (FR-038).

Los ids del Atlas se usan como clave primaria tal como llegan (enteros). Los nombres se guardan
idénticos, carácter por carácter (AC-56). Todo dato importado lleva `instantanea_id` (FR-005, AC-05)
y, cuando sale de un recurso puntual, `recurso_id`.

## Entidades fijas (en código, `Dominio`)

### Vista y faceta de la tabla (FR-014)

No se guardan: son la tabla de FR-014, constante en `Dominio`.

| Campo | Tipo | Nota |
|---|---|---|
| `Vista` | enum `Objeto`, `Superficie`, `Magnificacion` | orden de presentación |
| `IdFaceta` | int | id del Atlas |
| `NombreAtlasEsperado` | string | solo documental; se muestra el nombre que llegó |
| `NombreEspanol` | string | "Soporte", "Color/tono de la imagen", … |

## Tablas importadas

### `instantanea`

| Columna | Tipo | Reglas |
|---|---|---|
| `id` | INTEGER PK | `CHECK (id = 1)`: una sola instantánea por base (FR-010) |
| `estado` | TEXT | `'en_curso'` o `'completa'` |
| `iniciada_en` | TEXT | ISO 8601 UTC |
| `completada_en` | TEXT NULL | ISO 8601 UTC; es "la fecha" de la instantánea; no nulo sii `completa` |

**Transiciones**:

```text
(sin fila) ──iniciar──▶ en_curso ──37 recursos guardados y validados──▶ completa
                │  ▲
          corte │  │ reanudar (FR-006): no repide recursos con fila
                ▼  │
             en_curso (detenida)
en_curso ──contenido que no cierra (FR-007)──▶ (sin fila): se borran filas de recurso y archivos
completa ──▶ (terminal; no hay reingesta)
```

"Detenida" no es un estado guardado: es `en_curso` sin una ingesta corriendo en este proceso.

### `recurso`

| Columna | Tipo | Reglas |
|---|---|---|
| `id` | INTEGER PK | |
| `instantanea_id` | INTEGER FK → instantanea | |
| `url` | TEXT UNIQUE | una de las 37 direcciones (contracts/atlas.md) |
| `sha256` | TEXT | 64 hex en minúsculas; nombre del archivo `recursos/<sha256>.json` |
| `tamano` | INTEGER | bytes; ≤ 32 MiB |
| `descargado_en` | TEXT | ISO 8601 UTC |
| `orden` | INTEGER | posición en la secuencia de la ingesta (0 = filters, 1 = catálogo, 2… = búsquedas) |

Una fila existe sii el archivo y su hash quedaron guardados juntos (FR-004). Progreso (FR-008):
descargados = `COUNT(*)`; total = 2 + cantidad de valores de `filters` (incluido `Unknown`),
conocido desde que `filters` está guardado.

### `faceta`

| Columna | Tipo | Reglas |
|---|---|---|
| `id` | INTEGER PK | id del Atlas; ∈ tabla de FR-014 |
| `instantanea_id`, `recurso_id` | FK | recurso = `filters` |
| `nombre` | TEXT | tal como llegó |
| `orden` | INTEGER | posición en `filters` |

### `valor`

| Columna | Tipo | Reglas |
|---|---|---|
| `id` | INTEGER PK | id del Atlas; único entre todas las facetas |
| `faceta_id` | INTEGER FK → faceta | |
| `instantanea_id`, `recurso_id` | FK | recurso = `filters` |
| `nombre` | TEXT | tal como llegó (puede ser vacío) |
| `orden` | INTEGER | posición dentro de su faceta en `filters` (FR-016) |

**Vocabulario** = valores con `nombre <> 'Unknown'` (comparación exacta, FR-011). `Unknown` se
guarda con su matriz, pero no aparece en ficha, clasificación ni formulario de obra.

### `seccion`, `tipo`, `proceso`, `especimen`

| Tabla | Columnas propias | Padre |
|---|---|---|
| `seccion` | `id` PK, `nombre`, `orden` | — |
| `tipo` | `id` PK, `nombre`, `orden` | `seccion_id` |
| `proceso` | `id` PK, `nombre`, `orden` | `tipo_id` (de él salen sección y tipo, FR-002) |
| `especimen` | `id` PK, `nombre`, `orden` | `proceso_id` |

Todas con `instantanea_id` y `recurso_id` (= catálogo). `orden` es la posición en el arreglo; la
lista de procesos va por sección y, dentro, por orden de catálogo (FR-024). Un espécimen pertenece a
un solo proceso (id PK global). Un proceso puede tener 0 especímenes (M = 0).

### `matriz` (entrada de la matriz)

| Columna | Tipo | Reglas |
|---|---|---|
| `valor_id` | INTEGER FK → valor | |
| `especimen_id` | INTEGER FK → especimen | |
| `instantanea_id`, `recurso_id` | FK | recurso = `process-search?items=<valor_id>` |
| PK | (`valor_id`, `especimen_id`) | |

Invariante (AC-03): para cada valor, el conjunto de `especimen_id` es exactamente el de su recurso
de búsqueda.

## Tablas del restaurador

### `termino_espanol` (FR-012, FR-013)

| Columna | Tipo | Reglas |
|---|---|---|
| `valor_id` | INTEGER PK FK → valor | solo valores del vocabulario |
| `termino` | TEXT | no vacío ni solo espacios; se guarda tal como lo escribió |

Guardar vacío o solo espacios = borrar la fila.

### `afirmacion` (FR-017 a FR-020)

| Columna | Tipo | Reglas |
|---|---|---|
| `proceso_id` | INTEGER FK → proceso | |
| `valor_id` | INTEGER FK → valor | solo vocabulario |
| `clasificacion` | TEXT | `CHECK IN ('tipico','posible','excluyente')` |
| `fuente` | TEXT | `CHECK IN ('atlas','criterio')` (obligatoria, FR-020) |
| `justificacion` | TEXT NULL | solo con `criterio`; opcional |
| `instantanea_id` | INTEGER NULL FK | no nulo sii `fuente = 'atlas'` |
| `recurso_id` | INTEGER NULL FK | no nulo sii `fuente = 'atlas'`; = búsqueda de `valor_id` |
| PK | (`proceso_id`, `valor_id`) | a lo sumo una afirmación por par |

- **Sin datos** = no hay fila. Pasar a sin datos = borrar la fila (FR-018).
- `CHECK ((fuente='atlas' AND recurso_id IS NOT NULL AND instantanea_id IS NOT NULL AND justificacion IS NULL) OR (fuente='criterio' AND recurso_id IS NULL AND instantanea_id IS NULL))`.
- Solo la acción del restaurador crea filas; la ingesta nunca escribe aquí (FR-017, SC-003).
- Al cambiar la clasificación, el formulario precarga `fuente` y `justificacion` de la fila vigente
  (FR-018).

### `marca_acervo` (FR-022)

| Columna | Tipo | Reglas |
|---|---|---|
| `proceso_id` | INTEGER PK FK → proceso | la fila existe sii el proceso está marcado |

### `obra` y `observacion` (FR-026 a FR-029)

| Tabla | Columna | Tipo | Reglas |
|---|---|---|---|
| `obra` | `id` | INTEGER PK AUTOINCREMENT | interno |
| | `identificador` | TEXT UNIQUE | obligatorio; no vacío ni solo espacios; comparación exacta |
| | `proceso_id` | INTEGER FK → proceso | obligatorio |
| `observacion` | `obra_id` | INTEGER FK → obra `ON DELETE CASCADE` | |
| | `valor_id` | INTEGER FK → valor | solo vocabulario |
| | PK | (`obra_id`, `valor_id`) | |

- Una obra tiene ≥ 1 observación. Una faceta está "observada" si la obra tiene ≥ 1 valor de ella.
- Guardar una obra (alta o edición) reemplaza sus observaciones en la misma transacción.
- La lista del conjunto va por `identificador`.

### `sesion` (FR-025)

| Columna | Tipo | Reglas |
|---|---|---|
| `clave` | TEXT PK | `'ultimo_proceso'` |
| `valor` | TEXT | id del proceso; se guarda al abrir su ficha |

## Validaciones (en `Dominio`, puras; la base repite las estructurales)

| Regla | Origen | Dónde |
|---|---|---|
| Afirmación con fuente; `atlas` sin justificación | FR-020, AC-25 | `Dominio` + `CHECK` |
| Clasificación ∈ {típico, posible, excluyente} | FR-017 | `Dominio` + `CHECK` |
| Valor del vocabulario (no `Unknown`, existe) | FR-011, FR-027 | `Dominio` |
| Obra: identificador no vacío, único; proceso; ≥ 1 valor; valores del vocabulario | FR-027, AC-34 | `Dominio` + `UNIQUE`/FK |
| Término: vacío o espacios → quitar | FR-012 | `Dominio` |
| Ingesta: estructura, tamaño, ids únicos, facetas de la tabla, especímenes del catálogo | FR-007, FR-007a | `Externos/Atlas` (forma) + `Features/Ingesta` (consistencia) |

## Datos calculados (no se guardan)

| Dato | Cálculo | Origen |
|---|---|---|
| M de un proceso | `COUNT(especimen)` del proceso | FR-016 |
| N de un valor en un proceso | especímenes del proceso con ese valor en `matriz` | FR-015, FR-016 |
| Borrador | valores con N > 0 | FR-015 |
| Cobertura | E = M; A = afirmaciones del proceso; facetas sin datos = 9 − facetas con ≥ 1 afirmación | FR-021, AC-27 |
| Resultado de ejecución | ver abajo | FR-030 a FR-033 |

### Resultado de ejecución (FR-030 a FR-032, en memoria)

```text
Ejecucion
├── Obras: ResultadoObra[] (en el orden del conjunto)
│   ├── Identificador, ProcesoDictaminado
│   ├── Resultado: MismoProceso | CandidatosQueLoContienen | Incompatible
│   ├── Descartados: [Proceso, Motivos: [ValorObservado, Afirmacion(clasificación, fuente, justificación)]]
│   └── Candidatos: [Puesto, Proceso, Tipicos: Valor[], Posibles: Valor[]]
│        orden: típicos desc, posibles desc, nombre A–Z; puesto con empate compartido (1, 1, 3)
└── Resumen: por resultado, Cantidad y Porcentaje (1 decimal, mitades hacia arriba)
```

Intervienen todos los procesos de la instantánea, marcados o no en el acervo. La ejecución solo
lee; no escribe nada (FR-033, AC-21, AC-58).

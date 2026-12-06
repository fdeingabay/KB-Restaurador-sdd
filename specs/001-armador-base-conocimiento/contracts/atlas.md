# Contrato: recursos del Graphics Atlas (entrada)

Interfaz externa que la aplicación consume. Vive en `Externos/Atlas`. Derivado de los recursos
reales del 2026-11-15 (research R-01). Base: `https://www.rit.edu/ipi/graphicsatlas/api/images/`.

## Pedidos

| # | Recurso | URL | Orden en la ingesta |
|---|---|---|---|
| 1 | Facetas | `GET {base}filters` | 0 |
| 2 | Catálogo | `GET {base}sections/with-relations` | 1 |
| 3 | Búsqueda | `GET {base}process-search?items={idValor}` | 2…, uno por valor en el orden de `filters`, incluido `Unknown` |

- Solo HTTPS, solo ese host, sin seguir redirecciones, de a uno, 1 s de espera antes de cada pedido,
  30 s de tiempo de espera, cuerpo de hasta 32 MiB (research R-02 a R-04, R-14).
- No se piden imágenes, PDF ni páginas (AC-48).

## Forma esperada

Se exigen solo los campos listados, con el tipo indicado; los demás se ignoran (quedan en el crudo).
`int` = número JSON entero; `string` = string JSON (puede ser `""`; `null` no es string).

### `filters`

```text
[                                 # arreglo de secciones de filtros (se ignora su agrupación)
  { "types": [                    # facetas
      { "id": int, "name": string,
        "items": [ { "id": int, "name": string } ]   # valores, en orden
      } ] } ]
```

Validaciones:

- Cada `types[*].id` está en la tabla de FR-014, y las 9 de la tabla aparecen (research R-03).
- Ids de faceta únicos; ids de valor únicos entre todas las facetas.
- Una faceta sin valores no interrumpe.

### `sections/with-relations`

```text
[ { "id": int, "name": string,                      # sección
    "image_types": [ { "id": int, "name": string,   # tipo
        "images": [ { "id": int, "name": string,    # proceso
            "subtypes": [ { "id": int, "name": string } ]   # especímenes
        } ] } ] } ]
```

Validaciones: ids únicos por nivel (sección, tipo, proceso, espécimen); un espécimen no figura en
más de un proceso. Un proceso con `subtypes: []` se registra con M = 0.

### `process-search?items={idValor}`

Mismo árbol que el catálogo, filtrado a los especímenes que tienen el valor (`[]` si ninguno).

Validaciones:

- Cada `subtypes[*].id` existe en el catálogo → si no, "espécimen desconocido" (AC-53).
- Cada espécimen está bajo el mismo `images[*].id` que en el catálogo → si no, "espécimen en más de
  un proceso".
- Sin especímenes repetidos dentro de la búsqueda.
- De cada búsqueda se registran solo los pares (idValor, idEspécimen); secciones, tipos y procesos
  del árbol no se vuelven a importar.

## Resultado del cliente

El cliente devuelve los bytes tal como llegaron o una de estas fallas, que la ingesta clasifica
(research R-03):

| Falla | Clase |
|---|---|
| `Corte(motivo)`: red, tiempo agotado, 3xx, 4xx ≠ 404/410, 5xx, cancelación | reanudable (FR-006) |
| `Inexistente(url)`: 404, 410 | no cierra (FR-007) |
| `DemasiadoGrande(url)`: > 32 MiB | no cierra (FR-007) |

La interpretación (`System.Text.Json` sobre `JsonDocument`) devuelve el modelo crudo o
`FormaNoReconocida(url, ruta JSON, esperado)`, que también es "no cierra". El mensaje al
restaurador nombra el dato en español (p. ej. "El Atlas trae una faceta que esta versión no conoce:
id 43, «Mount Type»").

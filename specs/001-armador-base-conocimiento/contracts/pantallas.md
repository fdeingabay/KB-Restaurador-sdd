# Contrato: pantallas

Contrato de la interfaz con el restaurador. Todos los textos en español (FR-039); la UI no tiene
reglas de negocio (constitución VII): muestra lo que devuelven los casos de uso y los llama.

## Ventana principal

```text
┌───────────────────────────────────────────────────────────────────────────┐
│ [Inicio] [Conjunto de control]                                            │
├──────────────────────┬────────────────────────────────────────────────────┤
│ Buscar: [_________]  │                                                    │
│ [ ] Solo del acervo  │   contenido: Principal | Ficha | Conjunto | Obra   │
│ ▸ Pre-Photographic   │              | Reporte                             │
│   [x] Planographic…  │                                                    │
│ ▸ Photographic       │                                                    │
│   [ ] Bromoil        │   (casilla = marca de acervo, FR-022)              │
└──────────────────────┴────────────────────────────────────────────────────┘
```

- Sin instantánea completa: la lista, la ficha y "Conjunto de control" están deshabilitados, con el
  aviso "Primero hay que completar la ingesta" (FR-025).
- Lista: agrupada por sección, orden del catálogo, búsqueda y filtro combinados; vacía sin error.

## Principal (FR-025, FR-034, FR-008)

- Atribución siempre visible: `Graphics Atlas — Image Permanence Institute (IPI)`,
  `Copyright © Rochester Institute of Technology. All Rights Reserved.`,
  `https://www.rit.edu/ipi/graphicsatlas/` (texto, sin abrir el navegador: FR-036).
- Sin instantánea: botón "Descargar datos del Atlas". En curso o cortada: "Retomar descarga" y
  progreso "N de T recursos" ("N recursos" mientras T no se conoce). Completa: fecha de la
  instantánea; el botón no existe (AC-57).
- Mensajes: corte → "Se cortó la descarga: … Podés volver a iniciarla cuando quieras." Interrupción →
  "La descarga se interrumpió: <dato>. Se descartó lo descargado." Ninguno usa términos técnicos
  (constitución V); el detalle técnico (código HTTP, ruta JSON) va entre paréntesis al final.

## Ficha de proceso (FR-014 a FR-021)

- Encabezado: nombre, sección, tipo, cobertura ("M especímenes · A afirmaciones · S facetas sin
  datos"), casilla de acervo.
- Tres grupos en orden Objeto, Superficie, Magnificación; dentro, sus facetas con nombre en español
  y del Atlas. Cada faceta es una grilla:

  | Valor (Atlas / español) | Especímenes | Clasificación | Fuente |
  |---|---|---|---|
  | Paper / *Papel* (editable) | 12 de 31 | Típico ▾ | Atlas |

- Elegir una clasificación distinta de "Sin datos" abre un panel en la fila con la fuente (Atlas /
  Criterio del restaurador + justificación opcional), precargada con la vigente si la hay
  (FR-018); "Guardar" queda deshabilitado sin fuente (FR-020). Elegir "Sin datos" retira la
  afirmación en el acto. Sin diálogos de confirmación (constitución III).
- Término en español: se guarda al salir del campo o con Enter (FR-038).

## Conjunto de control (FR-026 a FR-032)

- Lista por identificador con proceso dictaminado; "Nueva obra", "Editar", "Borrar", "Ejecutar".
  "Ejecutar" deshabilitado con el conjunto vacío y aviso "Hace falta al menos una obra".
- Formulario de obra: identificador, proceso (lista del catálogo), y por vista → faceta, casillas de
  los valores del vocabulario (varios por faceta, ninguno = no observada). "Guardar" muestra los
  errores de FR-027 en español y no guarda.

## Reporte de ejecución (FR-030 a FR-032)

- Resumen arriba: "Mismo proceso: 15 (75,0 %) · Candidatos que lo contienen: 4 (20,0 %) ·
  Incompatible: 1 (5,0 %)".
- Por obra: identificador, proceso dictaminado, resultado y explicación desplegable:
  candidatos con puesto ("1.º", "1.º", "3.º"), típicos y posibles coincidentes (incluidos 0 y 0), y
  descartados con cada observación, afirmación excluyente y su fuente.
- No se guarda: al cerrar o reabrir, no queda (FR-033).

## Pantalla de error de arranque (FR-035, FR-037)

- Otra instancia abierta: "La aplicación ya está abierta." y se cierra.
- Carpeta sin escritura: "No se puede guardar en la carpeta de la aplicación. Copiala a una carpeta
  donde tengas permiso de escritura (por ejemplo, Documentos) y abrila desde ahí." Sin funciones.

# Constitución de KB Restaurador

## Principios

### I. Jerarquía de autoridad

- **Sobre el conocimiento** (qué es típico, posible o excluyente, qué dictaminó en cada obra), la
  palabra del restaurador prevalece sobre el Atlas, el sistema y cualquier inferencia.
- **Sobre el alcance** (qué hace la herramienta), manda el PRD vigente (`docs/PRD.md`). Si el
  restaurador pide algo que el PRD no contempla, primero se modifica el PRD y recién después se
  implementa. Nunca se implementa directo.

*Por qué:* separa los dos ejes para que ningún principio anule al otro.

### II. El sistema nunca inventa ni especula

Si un dato falta o es ambiguo, el sistema no lo completa, no lo corrige y no elige por el
restaurador. Lo deja **visible como tal** y la decisión queda en manos del restaurador, con los
mecanismos que define el PRD:

- un valor no observado es **sin datos**;
- una ingesta que no cierra **se interrumpe**;
- un empate en la validación se informa como **candidatos que lo contienen**, con su explicación.

Hacerlo visible no es crear un circuito de revisión aparte.

*Por qué:* la base solo vale si cada afirmación es del restaurador o del Atlas, nunca del sistema.

### III. Nada entra a la base sin una acción explícita del restaurador

El sistema puede *proponer*, por ejemplo con el borrador derivado del Atlas y los conteos de
especímenes, pero una propuesta no es conocimiento. Un par se convierte en afirmación solo cuando
el restaurador lo clasifica y le asigna una fuente. El sistema nunca clasifica por él, ni siquiera
cuando el Atlas parece obvio.

Esa acción explícita *es* la confirmación. No se agregan diálogos de confirmación sobre ella.

*Por qué:* control total del restaurador sin fricción en la carga en ratos sueltos.

### IV. La base es viva: se corrige, no se versiona

El restaurador puede cambiar, retirar o completar cualquier afirmación y cualquier obra del
conjunto de control en cualquier momento y en cualquier orden, sin recorrer todo de una vez. El
sistema refleja siempre el estado actual:

- la cobertura y los resultados de validación se recalculan sobre lo vigente;
- no se guarda historial de cambios ni de ejecuciones;
- el respaldo es copiar la carpeta de datos.

Lo que sí es innegociable es que **todo lo guardado sobrevive** a un cierre abrupto (RNF-05).

*Por qué:* el historial y el versionado están fuera de alcance; la durabilidad no.

### V. La herramienta está al servicio del trabajo del restaurador

Cuando hay que elegir *cómo* implementar algo que el PRD ya pide, gana la opción que mejor le
sirve a un experto en su dominio que no es programador, carga en ratos sueltos y necesita retomar
sin esfuerzo. En la práctica:

- todo se le muestra en español y en sus términos, nunca en términos técnicos;
- cada resultado viene con su porqué;
- la herramienta nunca le exige terminar una tarea para poder cerrar;
- ningún error pierde lo que ya cargó.

Este principio orienta el *cómo*; no amplía el *qué*. El alcance lo fija el PRD.

### VI. Todo dato tiene un origen verificable

Ninguna afirmación existe sin fuente, ya sea el Atlas, con la instantánea y el recurso de los que
salió, o el criterio del restaurador. Lo que viene del Atlas se conserva tal como llegó, con su
hash, para que cualquier dato pueda rastrearse hasta el recurso crudo que lo originó. Todo
resultado que el sistema calcula se explica en términos de las afirmaciones que lo sustentan: un
resultado sin explicación no se muestra como si fuera válido.

*Por qué:* un dictamen de restauración que no se puede justificar no sirve.

### VII. Test primero, contra lo real donde importa

Toda funcionalidad se desarrolla con TDD estricto, según el procedimiento de `AGENTS.md`.

- **El test es la spec:** una vez escrito y visto fallar, el test no se modifica para que el
  código pase. Si un test parece estar mal, se avisa y se decide antes de tocarlo.
- **Reglas puras:** la regla de validación (RF-29), la cobertura y las validaciones de formulario
  se prueban con tests unitarios exhaustivos.
- **Lo que toca persistencia o la ingesta:** se prueba con tests de integración contra **SQLite
  real en archivo**, nunca contra un doble, y contra **fixtures del Atlas**, sin red. Esto incluye
  la durabilidad, la fidelidad de la ingesta y la portabilidad de la carpeta de datos.
- **La interfaz** es delgada: no contiene reglas de negocio, para que todo lo que importa quede
  cubierto por tests fuera de la UI.
- **Ningún test necesita red** para correr.

Cada criterio de aceptación del PRD tiene al menos un test que lo verifica.

### VIII. Slices por feature, dependencias hacia adentro, sin ceremonia

- **Una sola solución:** todo vive en una carpeta. Las subcarpetas separan los alcances: `UI`,
  `Features`, `Dominio`, `Infrastructure`, `Externos` y `Tests`.
- **Slices:** cada RF se implementa dentro de su slice en `Features`, que siguen las secciones
  del PRD.
- **Dependencias hacia adentro:** `Dominio` no depende de nada. Ninguna carpeta depende de `UI`.
  Una feature no usa los internos de otra. Las reglas de dominio, como RF-29, la cobertura y las
  validaciones, son funciones puras.
- **Verificación:** un test de arquitectura controla estas reglas; no basta con la disciplina.
- **Sin ceremonia:** no se agregan proyectos, interfaces, repositorios genéricos, mediators ni
  capas de mapeo sin un problema concreto que lo justifique, y la justificación queda por escrito.

*Por qué:* de VSA, que cada RF se encuentre en un solo lugar; de Clean Architecture, un dominio
puro y testeable. La estructura y la tabla de dependencias detalladas están en `AGENTS.md`.

### IX. Código simple y explícito

- **Lenguaje del dominio:** los nombres del dominio están en español y coinciden con los del PRD
  (proceso, faceta, afirmación, típico, posible, excluyente, sin datos), para que el código se lea
  en los mismos términos que la spec. Los términos del Atlas se mantienen como en el Atlas.
- **Lo más simple que cumpla el RF:** no se generaliza para casos que el PRD no tiene.
- **Errores visibles:** no se tragan excepciones ni se continúa en silencio ante un estado
  inválido; se interrumpe y se informa.
- **Compilación estricta:** nullable habilitado y warnings tratados como errores.

### X. Seguridad proporcional a la superficie real

- **Red mínima:** solo hay conexión durante la ingesta, solo por HTTPS y solo hacia el host del
  Atlas. No hay telemetría, actualizador automático ni ninguna otra conexión saliente (RNF-03,
  RNF-06).
- **Entrada no confiable:** todo lo que llega del Atlas se valida antes de usarse, en estructura,
  tipos y tamaño. Si no cierra, la ingesta se interrumpe (RF-34).
- **SQL siempre parametrizado:** nunca se arma SQL concatenando texto.
- **Disco acotado:** solo se escribe dentro de la carpeta de datos. Los nombres de archivo se
  derivan del hash, nunca de la URL ni de datos externos.
- **Mínimo privilegio:** no se piden permisos de administrador, no se usa el registro y no se
  escribe fuera de la carpeta (RNF-01, RNF-04).
- **Dependencias mínimas y auditadas:** cada paquete se justifica, con versión fija, y se revisa
  con `dotnet list package --vulnerable` antes de cada entrega.

No hay autenticación ni control de acceso: el PRD los deja fuera de alcance porque hay un solo
usuario.

## Relación con otros documentos

- **`docs/PRD.md`** define *qué* hace el producto: requerimientos, criterios de aceptación y alcance.
- **Esta constitución** define los *principios* que guían toda decisión de diseño e
  implementación.
- **`AGENTS.md`** define el *cómo* operativo: stack, layout, comandos, procedimiento de TDD y
  restricciones concretas.

Ante una contradicción entre ellos, no se elige uno en silencio: se señala y se corrige el
documento que corresponda.

## Flujo de desarrollo

- Toda spec, plan y lista de tareas se contrasta con estos principios antes de implementarse.
- Toda revisión de código verifica el cumplimiento de los principios. Un desvío se justifica por
  escrito o se corrige.
- El test de arquitectura (VIII) y los tests de cada criterio de aceptación (VII) son condición
  para dar por terminado un cambio.

## Gobierno

- Esta constitución prevalece sobre cualquier otra práctica de desarrollo del proyecto.
- Toda enmienda se documenta en este archivo, la aprueba el responsable del proyecto y, si afecta
  al PRD o a `AGENTS.md`, se actualizan en el mismo cambio.
- Versionado semántico: **MAJOR** para quitar o redefinir un principio; **MINOR** para agregar un
  principio o ampliar materialmente su guía; **PATCH** para aclaraciones de redacción.

**Version**: 1.0.1 | **Ratified**: 2026-11-29 | **Last Amended**: 2026-12-07

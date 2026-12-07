# Feature Specification: Armador de Base de Conocimiento (MVP)

**Feature Branch**: `001-armador-base-conocimiento`

**Created**: 2026-11-29

**Status**: Approved

**Input**: User description: "Generá el spec a partir del PRD en docs/PRD2.md" (el PRD vigente es
`docs/PRD.md`, PRD-002).

> **Fuente y trazabilidad.** Esta spec deriva de `docs/PRD.md` (PRD-002). Cada requerimiento cita
> el RF/RNF de origen (o, si no tiene uno propio, el AC o la exclusión del PRD de la que sale) y
> cada escenario el AC que lo verifica. Equivalencias con el PRD: *huella de integridad* = hash;
> *dirección* = URL; *recurso de facetas*, *de catálogo* y *de búsqueda* = `filters`,
> `sections/with-relations` y `process-search`. En el código se usan los términos del PRD. Ante
> una diferencia, manda el PRD (constitución, principio I).

## Clarifications

### Session 2026-11-29

- Q: Cuando dos o más procesos no descartados empatan en típicos y en posibles, ¿cómo se ordenan
  entre sí en la lista de candidatos de una obra? → A: Comparten el mismo puesto y, dentro de él,
  van por nombre de la A a la Z.
- Q: Al cambiar la clasificación de un par que ya tiene afirmación, ¿qué pasa con la fuente? → A:
  Se conserva la fuente anterior (y su justificación) precargada, y el restaurador puede cambiarla
  antes de guardar.
- Q: Si la ingesta se interrumpe por una faceta o un espécimen que no cierran (FR-007), ¿qué pasa
  con lo ya descargado? → A: Se descarta la instantánea incompleta con sus recursos; el siguiente
  intento empieza de cero.
- Q: En la lista del conjunto de control y en el reporte, ¿cómo distingue el restaurador una obra
  de otra? → A: Por un identificador corto obligatorio que escribe él (p. ej. su n.º de
  inventario), único dentro del conjunto.

## User Scenarios & Testing *(mandatory)*

El único usuario es **el restaurador**: experto en su dominio, no programador, sin permisos de
administrador. Carga en ratos sueltos, cierra cuando quiere y retoma donde dejó.

Las historias siguen la Prioridad de Entrega del PRD: P1 = tanda 1 (base cargable), P2 = tanda 2
(medición), P3 = tanda 3 (apoyo a la carga). La durabilidad, la portabilidad, el trabajo sin red y
la interfaz en español valen desde la primera historia.

### User Story 1 - Traer el Atlas a una instantánea propia (Priority: P1)

Con una sola acción, el restaurador descarga del Graphics Atlas las facetas con sus valores, el
catálogo de procesos con sus especímenes y qué especímenes tienen cada valor. Queda guardado como
una instantánea identificada, tal como llegó y con su huella de integridad, y desde entonces todo
lo demás funciona sin red.

**Why this priority**: Sin instantánea no hay vocabulario, procesos ni borradores. Es la base de
todas las demás historias.

**Independent Test**: Se ingesta un juego de recursos de prueba del Atlas y se compara lo
registrado con los recursos: 0 faltantes, 0 sobrantes y cada dato remite a la instantánea.

**Acceptance Scenarios**:

1. **(AC-01)** **Given** un recurso de facetas de prueba con un valor que no existe en el Atlas,
   **When** se ingesta, **Then** ese valor queda registrado en su faceta con su id y su nombre, y
   la cantidad de valores de cada faceta es igual a la del recurso.
2. **(AC-02)** **Given** un recurso de catálogo de prueba con un proceso que no existe en el Atlas,
   **When** se ingesta, **Then** ese proceso queda registrado con su sección, su tipo y sus
   especímenes (id y nombre), con 0 procesos ni especímenes faltantes o sobrantes.
3. **(AC-03)** **Given** una instantánea ingestada, **When** se compara, para cada valor, la lista
   de especímenes registrados con su recurso de búsqueda guardado, **Then** coinciden
   exactamente.
4. **(AC-04)** **Given** ninguna instantánea y acceso a la red, **When** el restaurador inicia la
   ingesta con una sola acción, **Then** termina sin otra intervención y queda una instantánea con
   su fecha y, por cada recurso, su dirección y su huella, que coincide con la del archivo
   guardado.
5. **(AC-05)** **Given** una instantánea ingestada, **When** se consulta cada dato importado
   (faceta, valor, proceso, espécimen y entrada de la matriz), **Then** cada uno remite a una
   instantánea registrada.
6. **(AC-52)** **Given** un recurso de facetas con una faceta que no está en la tabla de vistas
   (FR-014), y otro al que le falta una faceta de esa tabla, **When** se ingesta cada uno,
   **Then** la ingesta se interrumpe con un mensaje que nombra esa
   faceta y no queda ninguna instantánea ni recursos descargados de ese intento.
7. **(AC-53)** **Given** un recurso de búsqueda que nombra un espécimen que no está en el
   catálogo, **When** se ingesta, **Then** la ingesta se interrumpe con un mensaje que nombra ese
   espécimen y no queda ninguna instantánea ni recursos descargados de ese intento.
8. **(AC-50)** **Given** una ingesta en curso, **When** se registran sus pedidos, **Then** nunca
   hay dos simultáneos ni dos separados por menos de 1 s.
9. **(AC-48)** **Given** una ingesta en curso, **When** se registran sus pedidos, **Then** el
   100 % va a los tres recursos del Atlas, con 0 pedidos a otras rutas o destinos (imágenes, PDF,
   páginas).
10. **(AC-51)** **Given** una instantánea con `Unknown` en una faceta y especímenes que lo
    tienen, **When** se abren la ficha de su proceso y el formulario de una obra, **Then**
    `Unknown` no aparece en esa faceta en ninguno de los dos, y está registrado en la instantánea
    con sus especímenes.
11. **(AC-55)** **Given** una ingesta en curso, **When** un recurso no existe, llega con
    estructura o tipos que no se reconocen o supera el límite de tamaño, o los recursos traen un
    id repetido o un espécimen en más de un proceso, **Then** en cada caso la ingesta se
    interrumpe con un mensaje que nombra el dato y no queda ninguna instantánea ni recursos
    descargados de ese intento.
12. **(AC-56)** **Given** recursos de prueba con nombres que tienen mayúsculas irregulares,
    espacios de más y errores de tipeo, **When** se ingestan, **Then** cada nombre queda
    registrado idéntico, carácter por carácter, al del recurso.
13. **(AC-57)** **Given** una instantánea completa, **When** el restaurador busca iniciar una
    ingesta, **Then** la acción no está disponible y no se hace ningún pedido al Atlas.

---

### User Story 2 - Volcar el criterio propio en la ficha de cada proceso (Priority: P1)

El restaurador abre la ficha de un proceso y ve las nueve facetas agrupadas en objeto,
superficie y magnificación, con sus nombres en español y los del Atlas. Para cada valor del
vocabulario ve en cuántos especímenes del proceso aparece (el borrador) y lo clasifica como
típico, posible, excluyente o sin datos, siempre con fuente. Puede cargar términos en español
para los valores. Al reabrir la aplicación vuelve a la última ficha que tenía abierta, y la
pantalla principal muestra la atribución al Atlas.

**Why this priority**: Es el objetivo central: que la base sea del restaurador, trazable y
cargable en ratos sueltos.

**Independent Test**: Con una instantánea de prueba, se clasifica parte de los pares de un
proceso con distintas fuentes, se cierra y se reabre: se conserva lo clasificado, el resto figura
como sin datos y no hay ningún excluyente que el restaurador no haya cargado.

**Acceptance Scenarios**:

1. **(AC-17)** **Given** una instantánea ingestada, **When** se abre la ficha de un proceso,
   **Then** cada una de las 9 facetas aparece una vez, en su vista, con su nombre en español y el
   del Atlas, y las vistas van en el orden objeto, superficie, magnificación.
2. **(AC-18)** **Given** un proceso con M especímenes, **When** se abre su ficha, **Then** cada
   faceta muestra todos los valores de su vocabulario con "N de M", y los valores con N > 0 son
   exactamente la unión de los valores de sus especímenes (p. ej. M = 31 en Silver Gelatin, M = 1
   en Bromoil).
3. **(AC-20)** **Given** una instantánea recién ingestada y ninguna afirmación, **When** se abre
   la ficha de cualquier proceso, **Then** hay 0 pares excluyentes, incluidos los valores que
   ningún espécimen tiene.
4. **(AC-22)** **Given** un valor que ningún espécimen del proceso tiene, **When** se abre la
   ficha, **Then** aparece como "0 de M" y sin datos, el restaurador puede clasificarlo como
   excluyente con fuente, y la clasificación se conserva al reabrir.
5. **(AC-23)** **Given** un par típico con fuente, **When** el restaurador lo pasa a posible y
   después a sin datos, **Then** tras cada cambio la ficha y la cobertura muestran el estado
   nuevo, al pasarlo a posible la fuente anterior aparece precargada y se conserva si no se
   cambia, y al final el par no cuenta como afirmación.
6. **(AC-24)** **Given** la ficha de un proceso, **When** el restaurador clasifica solo parte de
   los pares y cierra, **Then** al reabrir los clasificados conservan su estado y los demás
   figuran como sin datos.
7. **(AC-25)** **Given** una afirmación sin fuente, **When** el restaurador intenta guardarla,
   **Then** no se guarda: la base tiene 0 afirmaciones sin fuente.
8. **(AC-26)** **Given** una afirmación con fuente Atlas y otra con fuente criterio del
   restaurador sin justificación, **When** las guarda, **Then** quedan las dos con su fuente, y la
   primera remite a la instantánea y al recurso de búsqueda de ese valor.
9. **(AC-15)** **Given** un valor con término en español y otro sin él, **When** el restaurador
   recorre las pantallas, **Then** todos los textos están en español, el primer valor se muestra
   en español y en inglés, y el segundo solo en inglés, tal como figura en el Atlas.
10. **(AC-16)** **Given** un valor con término en español, **When** el restaurador lo modifica,
    cierra y reabre, **Then** se muestra el término nuevo; y si después lo deja vacío, cierra y
    reabre, el valor se muestra solo con su término del Atlas.
11. **(AC-31)** **Given** la ficha de un proceso abierta, **When** la aplicación se cierra,
    normalmente o por un corte, y se reabre, **Then** se muestra la ficha de ese proceso.
12. **(AC-32)** **Given** que nunca se abrió una ficha, **When** se inicia la aplicación,
    **Then** se muestra la pantalla principal.
13. **(AC-40)** **Given** la aplicación recién abierta, **When** se muestra la pantalla
    principal, **Then** sin ninguna acción se ven la fuente `Graphics Atlas — Image Permanence
    Institute (IPI)`, el aviso `Copyright © Rochester Institute of Technology. All Rights
    Reserved.` y la dirección `https://www.rit.edu/ipi/graphicsatlas/`.

---

### User Story 3 - Medir si la base reproduce sus dictámenes (Priority: P2)

El restaurador carga, obra por obra, un conjunto de control de obras que ya dictaminó, con el
proceso que determinó y lo que observó en cada faceta. En cualquier momento ejecuta el conjunto
contra la base y ve, para cada obra, si el resultado es **mismo proceso**, **candidatos que lo
contienen** o **incompatible**, con la explicación de por qué, y un resumen con cantidades y
porcentajes.

**Why this priority**: Responde la pregunta por la que existe el MVP: si el esquema alcanza. Si el
plazo aprieta, va antes que la historia 4.

**Independent Test**: Con una base y un conjunto de control de prueba con resultados calculados a
mano, la ejecución da exactamente esos resultados, órdenes, explicaciones y resumen.

**Acceptance Scenarios**:

1. **(AC-33)** **Given** una instantánea, **When** el restaurador carga una obra con valores en
   algunas facetas (más de uno en alguna) y su proceso, y reabre, **Then** la obra conserva sus
   valores y su proceso.
2. **(AC-34)** **Given** el formulario de una obra, **When** intenta guardarla sin identificador,
   con un identificador que ya tiene otra obra, sin proceso, sin ningún valor observado o con un
   valor fuera del vocabulario, **Then** en cada uno de los cinco casos no se guarda.
3. **(AC-35)** **Given** una obra guardada, **When** cambia su proceso y uno de sus valores y
   reabre, **Then** la obra conserva los cambios.
4. **(AC-36)** **Given** una obra guardada, **When** la borra, **Then** deja de figurar en el
   conjunto y no aparece en la siguiente ejecución.
5. **(AC-37)** **Given** una base y un conjunto de prueba con resultado y orden calculados a mano
   que cubren: descarte por un excluyente en cada una de las tres vistas, varios valores en una
   faceta, una faceta no observada, un valor sin datos, un desempate por posibles, un empate en el
   primer lugar y una obra sin candidatos, **When** se ejecuta, **Then** cada obra obtiene
   exactamente el resultado y el orden esperados.
6. **(AC-38)** **Given** el conjunto de AC-37, **When** se ejecuta, **Then** la explicación cita,
   para cada proceso descartado, cada afirmación excluyente que lo descartó y su fuente (incluido
   un proceso descartado por dos observaciones), y para cada candidato, los
   valores que coincidieron como típicos y como posibles; ningún descartado queda sin afirmación
   citada.
7. **(AC-39)** **Given** el conjunto de AC-37, **When** se ejecuta, **Then** el resumen muestra,
   por resultado, la misma cantidad que surge del reporte obra por obra y su porcentaje sobre el
   total.
8. **(AC-21)** **Given** una base con X pares excluyentes, **When** se ejecuta el conjunto,
   **Then** la base sigue con exactamente X pares excluyentes.
9. **(AC-58)** **Given** una base con afirmaciones, términos, marcas de acervo y obras, **When**
   se ejecuta el conjunto de control, **Then** todos esos datos quedan iguales y al reabrir la
   aplicación no queda guardado ningún resultado de la ejecución.

---

### User Story 4 - Saber dónde poner el esfuerzo (Priority: P3)

El restaurador ve la cobertura de cada proceso (especímenes, afirmaciones y facetas sin datos),
marca qué procesos están en el acervo del museo, filtra la lista por esos y busca procesos por
nombre. Todo responde rápido aun con la base completa.

**Why this priority**: Mitiga el abandono de la carga y la confianza mal puesta en procesos con
pocos especímenes, pero la base es cargable y medible sin esto.

**Independent Test**: Con una instantánea de prueba, se marcan procesos de acervo, se filtra, se
busca y se compara la cobertura con conteos hechos a mano.

**Acceptance Scenarios**:

1. **(AC-27)** **Given** un proceso con E especímenes y A afirmaciones repartidas en F facetas,
   **When** se muestra su cobertura, **Then** muestra E especímenes, A afirmaciones y 9 − F facetas
   sin datos.
2. **(AC-28)** **Given** N procesos marcados como presentes en el acervo, **When** se activa el
   filtro, **Then** la lista muestra exactamente esos N.
3. **(AC-29)** **Given** el filtro activo con N procesos, **When** se desmarca uno, **Then** la
   lista muestra N − 1 y ese proceso ya no figura.
4. **(AC-30)** **Given** el catálogo, **When** se busca un fragmento de nombre, **Then** la lista
   muestra exactamente los procesos cuyo nombre lo contiene, sin distinguir mayúsculas.
5. **(AC-49)** **Given** una base completa (todos los pares clasificados y al menos 20 obras de
   control), **When** el restaurador busca un proceso, abre su ficha o guarda una afirmación en su
   máquina, **Then** cada operación responde en menos de 500 ms en el 95 % de los casos. Se mide
   desde la acción del restaurador hasta que el resultado se ve en pantalla, con al menos 100
   repeticiones de cada operación sobre procesos distintos, en la máquina del restaurador; si no
   está disponible durante el desarrollo, en una máquina de características iguales o menores,
   que el plan documenta.

---

### User Story 5 - Retomar una ingesta cortada y ver su avance (Priority: P3)

Si la ingesta se corta (red, cierre), el restaurador la vuelve a iniciar y sigue desde donde
quedó, sin volver a descargar lo ya obtenido. Durante la ingesta ve cuántos recursos lleva y, en
cuanto se conocen las facetas, cuántos hay en total.

**Why this priority**: La ingesta completa lleva varios minutos por el ritmo de 1 s entre pedidos;
retomarla evita repetir trabajo, pero una ingesta sin cortes ya funciona con la historia 1.

**Independent Test**: Se interrumpe una ingesta de prueba tras N recursos, se reinicia y se
verifica que arranca en N, que no repide ninguno y que el total final coincide.

**Acceptance Scenarios**:

1. **(AC-06)** **Given** una ingesta interrumpida tras N recursos, **When** se reinicia, **Then**
   el progreso arranca en N, no se repide ninguno de esos N y tras cada pedido el contador aumenta
   en 1.
2. **(AC-07)** **Given** una ingesta sin instantánea previa, **When** termina de descargarse el
   recurso de facetas, **Then** el progreso muestra un total, y al terminar los descargados
   igualan ese total.
3. **(AC-54)** **Given** una ingesta en curso, **When** un pedido recibe un error del servidor,
   una redirección o un rechazo, o no responde, **Then** la ingesta se detiene sin seguir la
   redirección ni volver a pedir ese recurso, se muestra un aviso de que se puede volver a
   iniciar, y al reiniciarla reanuda como en AC-06.

---

### Cualidades transversales (aplican a todas las historias desde la P1)

1. **(AC-41)** **Given** la aplicación copiada en una carpeta, sin permisos de administrador y con
   la base completa, **When** el restaurador hace doble clic en ella, **Then** abre sin instalación ni
   elevación y en menos de 5 s la pantalla inicial está completa y responde. "Completa" significa
   que se ven todos sus datos: si es la pantalla principal, la atribución (FR-034); si es la ficha
   de un proceso, sus nueve facetas con cada valor y su "N de M". "Responde" significa que la primera acción del restaurador (p.
   ej. buscar un proceso o abrir otra ficha) cumple AC-49. Se mide en la misma máquina que AC-49,
   desde el doble clic.
2. **(AC-42)** **Given** la máquina del restaurador, con Windows 11 y sin ningún programa
   adicional instalado, **When** abre la aplicación, **Then** todas las funciones están
   disponibles y no corre ningún otro programa aparte de ella.
3. **(AC-43)** **Given** una instantánea ingestada, **When** se desconecta la red, **Then** todas
   las funciones salvo la ingesta siguen disponibles.
4. **(AC-44)** **Given** una instantánea y al menos un dato de cada tipo guardado (afirmación,
   término en español, marca de acervo, obra de control), **When** se copia la carpeta de datos,
   junto con la aplicación, a otra ubicación o máquina y se abre, **Then** están la instantánea y todos
   esos datos.
5. **(AC-45)** **Given** un respaldo de la carpeta de datos, **When** se hacen cambios y después
   se copia el respaldo encima, **Then** se ven los datos del respaldo y no los cambios
   posteriores.
6. **(AC-46)** **Given** al menos un dato de cada tipo guardado, **When** se corta la energía,
   **Then** al reabrir se conservan todos.
7. **(AC-47)** **Given** la aplicación en uso fuera de la ingesta, **When** se monitorea la red,
   **Then** hay 0 conexiones salientes.

### Edge Cases

- **Primera apertura, sin instantánea**: solo se puede iniciar la ingesta; el resto se habilita
  cuando se completa (FR-025).
- **Faceta desconocida o faltante** en el recurso de facetas, o **espécimen desconocido** en una
  búsqueda: la ingesta se interrumpe nombrando el dato, se descarta lo descargado y no queda
  instantánea (FR-007). Reintentar empieza de cero: puede resolver un espécimen que apareció en el
  Atlas durante la descarga, pero no una faceta nueva o faltante, que requiere una versión nueva
  de la herramienta.
- **Valor `Unknown`**: se registra en la instantánea, pero no entra al vocabulario, no se clasifica
  ni se observa; un espécimen que solo tiene `Unknown` en una faceta no suma a ningún valor de esa
  faceta (FR-011).
- **Datos del Atlas con mayúsculas, espacios o typos raros**: se guardan tal como llegaron, sin
  corregir ni completar.
- **Proceso con un solo espécimen** (p. ej. Bromoil, M = 1): el borrador se muestra igual, y la
  cobertura deja ver la baja confianza; nada se marca excluyente por no haberse observado.
- **Especímenes sin valor conocido en una faceta**: siguen contando en M, así que en esa faceta la
  suma de los N puede ser menor que M (FR-016).
- **Valor con 0 de M**: figura como sin datos, nunca como excluyente, hasta que el restaurador lo
  clasifique.
- **Doble apertura sobre la misma carpeta**: la segunda instancia avisa y se cierra (FR-035).
- **Carpeta de datos sin permiso de escritura, o disco lleno**: se informa; al abrir no se
  habilita nada y durante el uso no se guarda el dato que falló; nunca se guarda en otro lugar
  (FR-037).
- **Corte de energía durante una edición**: se pierde solo la edición en curso; todo lo ya
  guardado se conserva.
- **Corte durante la ingesta**: la siguiente ingesta retoma sin repetir lo descargado (FR-006).
- **El restaurador quiere detener la ingesta**: no hay un control propio; cerrar la aplicación
  la detiene como un corte y se retoma después sin repetir lo descargado (FR-006, FR-008).
- **El Atlas no responde o responde con error del servidor, una redirección o un rechazo**: la
  ingesta se detiene y se puede
  reanudar más tarde; no reintenta sola (FR-007a).
- **Recurso inexistente, con formato no reconocido o demasiado grande; id repetido; espécimen en
  dos procesos**: se interrumpe como en FR-007, nombrando el dato, y se descarta lo descargado
  (FR-007a).
- **Proceso sin especímenes o valor con nombre vacío**: no interrumpe; se registra tal como llegó
  (el proceso, con M = 0).
- **Intento de nueva ingesta con una instantánea completa**: no se permite; cada base tiene una
  sola instantánea.
- **Empate en el primer lugar** entre el proceso dictaminado y otro: el resultado es candidatos
  que lo contienen, no mismo proceso; los empatados comparten el puesto y van por nombre.
- **Obra sin ningún candidato** (todos descartados): el resultado es incompatible.
- **Proceso sin ninguna afirmación**: nunca se descarta y queda como candidato con 0 típicos y 0
  posibles; con la base a medio cargar, esto hace que muchas obras salgan **candidatos que lo
  contienen** por empate (FR-030, FR-031).
- **Conjunto de control vacío**: no se puede ejecutar; se avisa que hace falta al menos una obra
  (FR-030).
- **Búsqueda sin coincidencias**, o **filtro de acervo sin procesos marcados**: la lista queda
  vacía, sin error.
- **Búsqueda y filtro de acervo a la vez**: se combinan; si ningún proceso cumple los dos, la
  lista queda vacía, sin error.
- **Obra con una faceta no observada**: esa faceta no interviene en el descarte ni en el orden.
- **Proceso fuera del acervo que empata o gana**: cuenta igual que cualquier otro; el acervo no
  restringe la medición.
- **Obra sin identificador, o con uno que ya usa otra obra**: no se guarda (FR-027).

## Requirements *(mandatory)*

### Functional Requirements

**Ingesta**

- **FR-001** (RF-01): El sistema MUST descubrir desde el Atlas las facetas (id y nombre) y sus
  valores (id y nombre), sin una lista fija salvo los nombres en español de FR-014.
- **FR-002** (RF-02): El sistema MUST descubrir desde el Atlas el catálogo: cada proceso con su id,
  nombre, sección y tipo, y sus especímenes con id y nombre, sin una lista fija.
- **FR-003** (RF-03): El sistema MUST armar la matriz consultando, por cada valor de cada faceta,
  qué especímenes lo tienen.
- **FR-004** (RF-04): El sistema MUST registrar la ingesta como una instantánea identificada:
  fecha y, por cada recurso descargado, su dirección y su huella de integridad, guardando el
  recurso tal como llegó. Un recurso cuenta como descargado solo cuando su archivo y su huella
  quedaron guardados juntos; uno a medio guardar por un corte no cuenta y se vuelve a pedir al
  reanudar (FR-006). La huella se calcula y se compara al guardar cada recurso; después no se
  vuelve a verificar: queda como constancia de qué se descargó.
- **FR-005** (RF-05): El sistema MUST vincular cada dato importado con la instantánea de la que
  salió.
- **FR-006** (RF-06): El sistema MUST reanudar una ingesta interrumpida sin volver a descargar
  los recursos ya obtenidos.
- **FR-007** (RF-34): El sistema MUST interrumpir la ingesta, con un mensaje que nombre el dato,
  si aparece una faceta fuera de la tabla de FR-014, si falta alguna faceta de esa tabla o si una
  búsqueda nombra un espécimen fuera del catálogo; en los tres casos no queda ninguna instantánea
  completa. La interrupción descarta la
  instantánea en curso y sus recursos crudos, y el siguiente intento empieza de cero (no se
  reanuda según FR-006, que vale solo para cortes de red o cierre).
- **FR-007a** (RF-06, RF-34): El sistema MUST distinguir dos tipos de falla durante la ingesta:
  - **Corte**: sin respuesta, tiempo de espera agotado, error del servidor, pedido de bajar el
    ritmo, una redirección (que no se sigue), un rechazo del pedido (p. ej. acceso denegado) o una
    falla al guardar un recurso en la carpeta de datos (p. ej. disco lleno; FR-037). La
    ingesta se detiene sin reintentar por su cuenta, conserva lo descargado y muestra un
    mensaje que indica que se puede volver a iniciar; el siguiente intento reanuda (FR-006).
  - **Contenido que no cierra**: un recurso que el Atlas informa como inexistente; uno con estructura o tipos que no se
    reconocen o más grande que el límite de tamaño que fija el plan; un id repetido de faceta,
    valor, proceso o espécimen; o un espécimen que figura en más de un proceso. Se trata como
    FR-007: mensaje que nombra el dato y se descarta lo descargado. Un proceso sin especímenes o
    un nombre vacío no son inconsistencias: se registran tal como llegaron.
- **FR-008** (RF-07): El sistema MUST mostrar, tras cada pedido, la cantidad de recursos
  descargados y, una vez conocidas las facetas, el total a descargar. El total cuenta todos los
  recursos de la ingesta: el de facetas, el de catálogo y una búsqueda por cada valor de cada
  faceta, incluido `Unknown`. Si la ingesta se detiene
  por un corte, el progreso queda a la vista con lo descargado y el total; al reabrir la
  aplicación con una ingesta sin completar, la pantalla principal lo indica con ese mismo
  progreso y ofrece retomarla.
- **FR-009** (RNF-09): El sistema MUST hacer los pedidos de a uno, con al menos 1 s entre ellos.
- **FR-010** (RF-04; AC-01 a AC-03, AC-56, AC-57; Fuera de Alcance: Reingesta): El sistema MUST NOT corregir ni completar los datos del Atlas, y MUST NOT iniciar
  una nueva ingesta si ya hay una instantánea completa.

**Vocabulario**

- **FR-011** (RF-33): El sistema MUST excluir del vocabulario el valor `Unknown`: no aparece en
  la ficha, no se clasifica, no se elige como observación; se registra en la instantánea, y un
  espécimen que solo lo tiene en una faceta no suma a ningún valor de esa faceta.
- **FR-012** (RF-12): El restaurador MUST poder cargar y modificar, de forma opcional, un término
  en español para cada valor del vocabulario. Dejar el término vacío (o solo con espacios) lo
  quita: el valor vuelve a mostrarse solo con su término del Atlas.
- **FR-013** (RNF-07): El sistema MUST mostrar cada valor con su término del Atlas y, si el
  restaurador lo cargó, con su término en español; nunca muestra un término en español que el
  restaurador no haya cargado.

**Curaduría**

- **FR-014** (RF-13): El sistema MUST presentar las facetas en tres vistas, en este orden y con
  estos nombres, por id de faceta. La agrupación es solo de presentación: en la medición todas las
  facetas cuentan por igual.

  | Vista | Id | Atlas | Español |
  |---|---|---|---|
  | Objeto | 31 | Primary Support | Soporte |
  | Objeto | 35 | Image Color/Tone | Color/tono de la imagen |
  | Objeto | 39 | Image Deterioration | Deterioro de la imagen |
  | Superficie | 7 | Surface Sheen | Brillo de superficie |
  | Superficie | 11 | Surface Defects | Defectos de superficie |
  | Magnificación | 15 | Image Structure | Estructura de la imagen |
  | Magnificación | 19 | Magnification Indicators | Indicadores bajo magnificación |
  | Magnificación | 23 | Layer Structure | Estructura de capas |
  | Magnificación | 27 | Layer Structure – Textured | Estructura de capas – texturada |

- **FR-015** (RF-14): El sistema MUST proponer por proceso un borrador del rango de cada faceta,
  agregando los valores de sus especímenes.
- **FR-016** (RF-15): El sistema MUST indicar, para cada valor de la faceta, en cuántos de los M
  especímenes del proceso aparece ("N de M"; "0 de M" si no está en el borrador). M es la
  cantidad de especímenes del proceso en el catálogo y es la misma en las nueve facetas; un
  espécimen que en una faceta solo tiene `Unknown`, o ningún valor, cuenta en M pero no en ningún
  N de esa faceta. Los valores de cada faceta, en la ficha y en el formulario de obra, van en el
  orden del recurso de facetas del Atlas.
- **FR-017** (RF-16): El restaurador MUST poder clasificar cada par proceso-valor, esté o no en el
  borrador, como **típico**, **posible**, **excluyente** o **sin datos**. Ningún par es
  excluyente si el restaurador no lo clasificó así.
- **FR-018** (RF-17): El restaurador MUST poder cambiar en cualquier momento una clasificación;
  pasarla a sin datos retira la afirmación. Al pasarla entre típico, posible y excluyente, la
  fuente anterior (y su justificación) queda precargada y el restaurador puede cambiarla antes de
  guardar.
- **FR-019** (RF-18): El sistema MUST permitir clasificar en forma parcial; los pares no
  clasificados figuran como sin datos.
- **FR-020** (RF-19): El sistema MUST exigir fuente en toda afirmación: **Atlas** (registra la
  instantánea y el recurso de búsqueda del valor) o **criterio del restaurador** (con
  justificación opcional). No se guarda una afirmación sin fuente.
- **FR-021** (RF-20): El sistema MUST mostrar por proceso su cobertura: especímenes, afirmaciones
  (pares típico, posible o excluyente) y facetas sin datos (sin ninguna afirmación).
- **FR-022** (RF-21): El restaurador MUST poder marcar y desmarcar los procesos presentes en el
  acervo.
- **FR-023** (RF-22): El sistema MUST permitir filtrar la lista para mostrar solo los procesos del
  acervo.
- **FR-024** (RF-23): El sistema MUST permitir buscar procesos por una parte del nombre, sin
  distinguir mayúsculas. Los procesos se listan agrupados por sección y, dentro de cada una, en
  el orden del catálogo del Atlas; la búsqueda y el filtro de acervo conservan ese orden. Con el
  texto de búsqueda vacío, la lista muestra todos los procesos. La búsqueda y el filtro de acervo
  se combinan: con los dos activos, la lista muestra solo los procesos del acervo cuyo nombre
  contiene el texto.
- **FR-025** (RF-24): El sistema MUST abrir, al iniciar, la ficha del último proceso abierto o, si
  nunca se abrió ninguna, la pantalla principal. Mientras no haya una instantánea completa, la
  pantalla principal muestra la atribución, la acción para iniciar (o retomar) la ingesta y su
  progreso; la lista de procesos, las fichas y el conjunto de control no están disponibles, y se
  indica que primero hay que completar la ingesta.

**Validación**

- **FR-026** (RF-25): El restaurador MUST poder cargar por formulario, obra por obra, un conjunto
  de control: cada obra con un identificador corto que escribe el restaurador (p. ej. su n.º de
  inventario), su proceso dictaminado y sus observaciones elegidas del vocabulario, con uno o más
  valores por faceta observada y facetas sin observar. La lista del conjunto y el reporte de cada
  ejecución nombran cada obra por su identificador. Es solo una etiqueta: no se vincula con el
  inventario del museo.
- **FR-027** (RF-26): El sistema MUST rechazar una obra sin identificador, con un identificador que
  ya tiene otra obra del conjunto, sin proceso, sin ningún valor observado o con un valor fuera del
  vocabulario.
- **FR-028** (RF-27): El restaurador MUST poder editar el identificador, los valores y el proceso
  de una obra, con las reglas de FR-027.
- **FR-029** (RF-28): El restaurador MUST poder borrar una obra del conjunto.
- **FR-030** (RF-29): El sistema MUST ejecutar el conjunto contra la base y dar, obra por obra, un
  resultado según esta regla. Intervienen todos los procesos del catálogo de la instantánea, estén
  o no marcados en el acervo; la marca y el filtro de acervo (FR-022, FR-023) no afectan la
  ejecución.
  1. **Descarte**: un proceso queda descartado si algún valor observado es excluyente para él, en
     cualquier faceta de cualquier vista. Solo lo excluyente descarta; una faceta no observada no
     interviene.
  2. **Orden**: los no descartados se ordenan por cantidad de valores observados que son típicos
     del proceso y, a igualdad, por cantidad de posibles. Cada valor observado suma por separado:
     una faceta con dos valores típicos aporta 2. "Todas las facetas cuentan igual" significa que
     no hay pesos por faceta ni por vista. Los procesos que empatan en típicos y en posibles
     comparten el mismo puesto (p. ej. "2.º") y, dentro de él, se listan por nombre de la A a la
     Z; el puesto siguiente salta los ocupados (p. ej. dos en el 1.º, el próximo es 3.º).
  3. **Resultado** respecto del proceso dictaminado: **mismo proceso** si queda primero sin
     empate; **candidatos que lo contienen** si no fue descartado pero no queda primero o empata;
     **incompatible** si fue descartado, incluido el caso sin ningún candidato.

  Con el conjunto de control vacío, la ejecución no está disponible y el sistema avisa que hace
  falta al menos una obra.
- **FR-031** (RF-30): El sistema MUST explicar cada resultado: qué observación descartó qué
  procesos y qué afirmación (con su fuente) lo sustenta, y, por cada candidato, qué valores
  coincidieron como típicos y cuáles como posibles. La explicación lista todos los candidatos en
  el orden de FR-030, incluidos los que no tienen ningún valor típico ni posible, que figuran con
  0 y 0. Si varias observaciones descartan al mismo proceso, se citan todas, cada una con su
  afirmación y su fuente.
- **FR-032** (RF-31): El sistema MUST mostrar en cada ejecución la cantidad y el porcentaje de
  obras con cada uno de los tres resultados. Cada porcentaje se calcula sobre el total de obras
  de la ejecución y se muestra con un decimal, redondeado al más cercano (las mitades hacia
  arriba); por el redondeo, la suma de los tres puede no dar exactamente 100,0 %.
- **FR-033** (AC-21, AC-58; Fuera de Alcance: Historial de ejecuciones): Ejecutar el conjunto MUST NOT modificar la base, y cada ejecución se calcula de
  nuevo sin guardarse.

**Atribución**

- **FR-034** (RF-32): El sistema MUST mostrar en la pantalla principal la fuente `Graphics Atlas —
  Image Permanence Institute (IPI)`, el aviso `Copyright © Rochester Institute of Technology. All
  Rights Reserved.` y la dirección `https://www.rit.edu/ipi/graphicsatlas/`.

**Cualidades del producto**

- **FR-035** (RNF-01, RNF-02): La aplicación MUST abrirse con doble clic, sin instalación, sin
  permisos de administrador y sin depender de ningún otro programa. Solo una instancia de la
  aplicación usa la carpeta de datos a la vez: si ya hay una abierta, la segunda avisa que la
  aplicación ya está abierta y se cierra sin modificar nada.
- **FR-036** (RNF-03, RNF-06): Fuera de la ingesta, la aplicación MUST funcionar sin red y no hacer
  ninguna conexión saliente; durante la ingesta, solo pide los tres recursos del Atlas.
- **FR-037** (RNF-04): Todos los datos MUST vivir en una sola carpeta junto a la aplicación; copiarla
  respalda todo y copiarla de vuelta lo restaura. Si al abrir la carpeta de datos no se puede
  crear o escribir, la aplicación lo informa, indica que hay que copiarla a una carpeta con
  permiso de escritura y no habilita ninguna función; nunca guarda en otro lugar. Si un guardado
  falla durante el uso (p. ej. disco lleno), se informa, ese dato no se guarda y lo ya guardado
  se conserva.
- **FR-038** (RNF-05): Cada dato guardado (afirmación, término en español, marca de acervo, obra
  de control) MUST sobrevivir a un cierre abrupto; solo puede perderse la edición en curso. Un
  dato queda guardado en cuanto el restaurador lo confirma, sin un paso de "guardar todo": la
  afirmación, al elegir su clasificación con su fuente; el término en español, al confirmarlo al
  terminar de escribirlo; la marca de acervo, al marcarla o desmarcarla; la obra de control, al
  guardar su formulario; el último proceso abierto, al abrir su ficha. La edición en curso es lo
  que todavía no se confirmó: el término que se está escribiendo o el formulario de una obra sin
  guardar.
- **FR-039** (RNF-07): Todos los textos de la interfaz MUST estar en español.

### Key Entities *(include if feature involves data)*

- **Instantánea**: la única ingesta de la base. Tiene fecha y estado (en curso o completa) y agrupa
  los recursos crudos. Pasa de en curso a completa, o se descarta entera si la ingesta se
  interrumpe por FR-007. Todo dato importado remite a ella.
- **Recurso crudo**: lo descargado del Atlas tal como llegó, con su dirección y su huella de
  integridad.
- **Vista**: objeto, superficie o magnificación; agrupa facetas para presentarlas.
- **Faceta**: una de las nueve dimensiones de observación, con id y nombre del Atlas, nombre en
  español y vista.
- **Valor del vocabulario**: un valor de una faceta, con id y nombre del Atlas y término en
  español opcional. `Unknown` se registra pero no forma parte del vocabulario.
- **Proceso**: proceso fotográfico del catálogo, con id, nombre, sección, tipo y marca de presente
  en el acervo.
- **Espécimen**: ejemplar del Atlas que pertenece a un proceso, con id y nombre.
- **Entrada de la matriz**: un espécimen tiene un valor; sale del recurso de búsqueda de ese valor.
- **Afirmación**: la clasificación típico, posible o excluyente de un par proceso-valor, con su
  fuente (Atlas, con instantánea y recurso, o criterio del restaurador, con justificación
  opcional). Sin datos es la ausencia de afirmación.
- **Obra de control**: una obra que el restaurador ya dictaminó, con su identificador (obligatorio
  y único dentro del conjunto), su proceso y sus observaciones (uno o más valores por faceta
  observada).
- **Resultado de ejecución** (no se guarda): por obra, el resultado, el orden de candidatos y la
  explicación; en conjunto, el resumen.
- **Estado de sesión**: el último proceso abierto, para retomar al iniciar.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001** (objetivo del MVP): Con un conjunto de control de al menos 20 obras, que incluya al
  menos una de cada proceso del acervo, el restaurador puede leer en el resumen si hay 0 resultados
  incompatibles y si el porcentaje de mismo proceso es mayor o igual al umbral acordado (80 % si no
  fijó otro). Que el conjunto tenga al menos una obra de cada proceso del acervo lo comprueba el
  restaurador; la aplicación no lo verifica. No alcanzarlo indica falta de conocimiento o de esquema, no un fallo del producto.
- **SC-002**: La ingesta reproduce el Atlas con 0 facetas, valores, procesos, especímenes o
  entradas de la matriz faltantes o sobrantes, y el 100 % de los datos importados remite a su
  instantánea y a un recurso crudo con huella verificable.
- **SC-003**: El 100 % de las afirmaciones tiene fuente y el 100 % de los pares excluyentes fue
  clasificado así por el restaurador: el sistema crea 0 excluyentes por su cuenta. Un excluyente
  puede tener cualquiera de las dos fuentes de FR-020.
- **SC-004**: El 100 % de los resultados de una ejecución viene con su explicación, y ningún
  proceso descartado queda sin la afirmación que lo descartó.
- **SC-005**: Con datos de prueba calculados a mano, la ejecución coincide en el 100 % de las
  obras en resultado, orden y resumen.
- **SC-006**: Un cierre abrupto pierde 0 datos guardados, y retomar una ingesta cortada repide 0
  recursos.
- **SC-007**: Desde el doble clic, la pantalla inicial está lista en menos de 5 s; buscar un
  proceso, abrir su ficha y guardar una afirmación responden en menos de medio segundo en el 95 %
  de los casos, con la base completa.
- **SC-008**: Fuera de la ingesta hay 0 conexiones salientes y el 100 % de las funciones opera sin
  red.
- **SC-009**: El 100 % de los textos de la interfaz está en español y el 100 % de los datos cabe
  en una carpeta que se respalda y restaura copiándola.

## Assumptions

- **Un solo usuario y una sola máquina**: no hay cuentas, roles, autenticación ni edición
  concurrente.
- **El Atlas es la única fuente**, en `https://www.rit.edu/ipi/graphicsatlas/`, y se leen de él
  tres recursos bajo `api/images/`: `filters` (las facetas con sus valores),
  `sections/with-relations` (el catálogo de procesos con sus especímenes) y
  `process-search?items=<id del valor>` (qué especímenes tienen cada valor). Si el Atlas cambia,
  el restaurador sigue con su instantánea.
- **Una sola instantánea por base**: no hay reingesta ni comparación entre instantáneas.
- **Lo que no se importa**: la prosa de las fichas, las guías en PDF y las imágenes. La prosa que
  llega dentro del catálogo queda solo en el recurso crudo.
- **El umbral de éxito no se guarda en la aplicación**: el restaurador compara el resumen con el
  umbral acordado; no hay veredicto automático.
- **Sin historial**: no se guarda historial de cambios ni de ejecuciones; la base refleja siempre
  el estado vigente.
- **Fuera de alcance** (según el PRD): identificar obras del acervo, una aplicación que consuma la
  base, exportar o imprimir reportes, importar el conjunto de control en forma masiva, agregar
  valores o facetas que el Atlas no publica, el conjunto de confusión, el orden de observación
  recomendado, la validación estructural automática y la accesibilidad más allá de lo que da
  Windows por defecto (lectores de pantalla, alto contraste, uso completo con teclado).
- **Dependencias externas**:
  - D-01/D-02: el Atlas disponible y red solo durante la ingesta.
  - D-04: un conjunto de control de obras ya dictaminadas y el umbral.
  - D-05: la confirmación de la clasificación en tres niveles.
  - D-06: tiempo del restaurador.
  - D-07: la autorización escrita de IPI antes de la primera ingesta, que gestiona el museo y no
    la herramienta.

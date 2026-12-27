# Riesgus · v0.38.0

Juega en **[riesgus.com](https://riesgus.com)**. La v0.38 distingue mejor a los mandos de tierra y mar, separa las trazadoras de los virotes y reduce el coste de las salvas simultáneas.
[Comparación de caballería](docs/audits/unit-art/caballeria-v038.jpg) · [Proyectiles e impactos](docs/audits/unit-art/proyectiles-v038.jpg) · [Pruebas y mediciones](docs/VALIDATION-RIESGUS-v0.38.md).

Siguen pendientes las pruebas con móvil y panel táctil físicos.
[Validación v0.37](docs/VALIDATION-RIESGUS-v0.37.md) · [Validación v0.30](docs/VALIDATION-RIESGUS-v0.30.md) · [Mediciones de rendimiento](docs/audits/PERFORMANCE-PARETO-v0.28.md).

Prototipo RTS local de conquista por ciudades, inspirado en mapas Risk de Warcraft III. Unity 6.7 LTS (6000.7.1f1), URP y arte propio/CC0. Abre **Play-Riesgus.cmd** para jugar la compilación local. Al clonar el repositorio, genera primero el ejecutable con `scripts/Unity.ps1 -Action Build`.

La v0.26 presenta la interfaz Riesgus y un onboarding de campaña de 5 s: la cuenta atrás muestra tres hitos —seleccionar una ciudad y reclutar, asegurar el relevo aliado, y obtener oro y refuerzos— antes de liberar el campo de batalla.

La v0.27 incorpora el pathing numérico original WPM: las zonas someras de Europe/New World admiten tropas y barcos y sustituyen las pasarelas artificiales. Sus ciudades y astilleros usan torres integradas en el centro del edificio, sin aumentar daño o alcance ni mover coordenadas. Las Marcas/Cuatro Riberas conservan las variantes separadas.

La v0.28 evita actualizar los controladores de animación de unidades fuera de cámara, sin detener su simulación, y libera explícitamente las mallas procedurales de conos, tejados y banderas. Los experimentos de agrupación de edificios quedan desactivados por defecto: reducir dibujos no demostró suficiente ahorro y la variante manual aumentó la memoria reservada. La prueba de 900 unidades todavía puede saturar el hilo principal; no se promete una mejora fija de FPS ni rendimiento móvil físico.

La v0.29 deja visible el fondo de las aguas someras con textura de piedra fina y agua azul sin grandes vetas. Las torres integradas ganan parapetos de piedra más claros; los ballesteros disparan virotes de madera, metal y plumas, sin estela luminosa. No cambian navegación, capturas, daño ni tiempos de impacto.

La v0.29.1 eleva 0,45 m las torres integradas (aproximadamente un 10 %), conservando anchura y detalles. El rótulo y la selección acompañan la altura visual; los puntos de disparo y las reglas permanecen iguales.

La v0.30 incorpora ocho unidades nuevas del mapa original —Fusilero de élite, Rugidor, General, Artillería, Tanque, Buque de guerra, Acorazado y Transporte blindado— con las estadísticas de la fuente, y un Sanador con maná (200, 5 por curación) y 220 de vida. La IA se reescribe: plan de composición, defensa proporcional, oleadas agrupadas fuera del alcance de la torre y desembarcos con escolta; la nueva dificultad Difícil no usa trampas. Añade registro de mensajes, chat con teclado en móvil, alertas de ataque en el minimapa y efectos de impacto, muerte y conquista. El sonido se genera con ElevenLabs y la música de fondo se activa con F8. Las órdenes de producción usan una rejilla 4×3 con atajos QWER/ASDF/ZXCV. Los colores de jugador se corrigen —el color se linealizaba dos veces—, la torre de ciudad pasa a torreón y la ballesta es nueva. El arranque ya no muestra la pantalla de Unity.

La v0.31 sustituye las zonas de suelo geométricas por un campo continuo guiado por el relieve (sin rectángulos, círculos ni diagonales forzadas; una prueba lo vigila), da a la vista estratégica rellenos por dueño y bordes de país claros al estilo WC3, y reagrupa Las Marcas y Cuatro Riberas en países compactos con hogueras centradas. [Detalle](docs/audits/MAPS-POLISH-v0.31.md).

La v0.32 hace que los países de los mapas propios sigan acantilados, ríos y lagos (crecimiento en 16 direcciones con coste de acantilado), elimina las líneas rectas del fondo marino y la arena de las islas, y restablece el minimapa visible por defecto en escritorio. [Detalle](docs/audits/TERRITORY-RELIEF-v0.32.md).

La v0.33 hace que los buques con orden de ataque disparen desde su alcance (clic en todo el casco, alcance medido al casco), muestra siempre el aviso de zona perdida, cambia el granate del jugador 13 por burdeos, retira los sonidos de muerte provisionales y elimina capas de compatibilidad, alias y código legacy.

La v0.34 lleva todas las unidades a una sola fuente de datos: `units.json`, con esquema TypeBox y contrato C# generado, alimenta estadísticas, armas, sonidos, retratos y reglas ([cómo añadir una unidad](docs/DEVELOPMENT.md), [reglas generadas](docs/RISK-RULES-v0.34.md)). Soldados, barcos y torres comparten una capa de reglas y un único punto de despacho de órdenes. Shift (o el conmutador **Encolar** en táctil) encola cualquier orden —mover, atacar, seguir, capturar, embarcar, desembarcar—, también en barcos, y mientras está pulsado muestra las rutas de la selección. Una orden sin Shift enseña la ruta un momento y se desvanece. El paneo rápido de cámara pasa a F4. Las Marcas y Cuatro Riberas reciben países más compactos ([reglas de disposición](docs/audits/LAYOUT-v0.34.md)). Cambios de comportamiento intencionados: plan §7 de [PLAN-v0.34](docs/PLAN-v0.34-CONFIG-DRIVEN-UNITS.md).

La v0.34.1 da una sola regla de clic para toda la selección, sin distinguir tierra y mar: pinchar una unidad enemiga es siempre atacar (también dentro del círculo de un puerto o puesto), y capturar es pinchar el puesto o su círculo. Seguir y patrullar pasan a ser capacidades de `units.json`. Las líneas de ruta solo se muestran con Shift o **Encolar**, o como un destello de 1,2 s tras una orden, y nunca dibujan el tramo ya recorrido.

La v0.34.2 unifica lo que quedaba duplicado entre unidades de tierra y mar: una cola de producción por edificio, una sola selección, una sola métrica de poder de la IA y la presentación (audio, muerte, barras de vida, tooltips) leída del tipo de unidad; las capacidades restantes (guarnición inicial, transporte de expediciones, alcance del rugido y de la curación) pasan a `units.json`. Los iconos del HUD son un único sistema de siluetas rellenas, y en móvil la tira compacta centra los iconos de acción en su casilla.

La v0.34.3 junta todos los textos de la interfaz en `Resources/Config/text.json`, con la misma línea en español e inglés. Las frases compuestas son plantillas y sólo se traducen líneas exactas, así que ya no salen mensajes mezclados. Los nombres de muelles también se traducen. El audio sale sólo de `Resources/Audio/clips.json`, y cada unidad elige en `units.json` su sonido de muerte: una caída en tierra y un hundimiento en los barcos. Hay sonidos nuevos para seleccionar un muelle, para el inicio de ronda y un quinto proyectil de mago. El chat del móvil apunta hacia donde se abre la lista, y el pie de escritorio ya no muestra una barra de desplazamiento vacía.

La v0.34.4 pule la sensación de juego. El despliegue inicial dura 6 s, 2 s por línea, y la música se reparte en orden aleatorio. Las tropas salen por la puerta de la ciudad o del muelle, y cada unidad que cae deja escapar un alma que sube al cielo, como en The Settlers. Las líneas de órdenes se dibujan pegadas al suelo, o por encima si la ruta va más alta, y ataque y movimiento comparten un único trazado del que sólo cambia el color. Lo que dispara cada arma sale de `units.json`: los barcos tiran bolas de cañón, que ahora coinciden con su sonido. Sus alcances ya eran los del mapa original (1000 y 1500 → 20 y 30 m). Los cinco barcos siguen a sus modelos de WC3 (Fragata humana, Juggernaught orco, Acorazado humano, Transporte humano y Transporte orco), y al crearse ya no se amontonan. En móvil y tableta hay un joystick de cámara abajo a la derecha y un modo mano: con un dedo se mueve el mapa, y con doble toque y arrastre se selecciona un área. Los botones de acción centran el icono y su texto, y los bosques ya no separan las ciudades de un mismo país.

La v0.34.5 unifica la interpretación del touchpad en C# para Windows y WebGL. Deslizar dos dedos mueve el mapa en ambos ejes; pellizcar amplía alrededor del cursor. El touchpad y la pantalla táctil comparten las acciones de cámara. La rueda conserva el zoom y los paneles conservan su scroll, también durante la pausa.

La v0.35.0 pasa a Unity 6.7 LTS. Corrige la línea recta del mar en el borde del mapa, la costa en escalera y la cuadrícula del suelo; mejora campamentos, ruedas de mortero y artillería, y las caras de los marines. La interfaz fija el generador de texto estándar.

La v0.36.0 rehace los menús y el terreno. La pantalla inicial muestra cada mapa con una vista real, agrupa las opciones y se adapta al móvil en vertical y apaisado. Abrir el menú detiene la batalla y cerrarlo la reanuda; salir o reiniciar pide confirmación, y el resultado trae estadísticas, clasificación y revancha. En el terreno, las costas importadas se dibujan con una línea suave (`ImportedShoreline`, sólo visual: navegación y colisión siguen leyendo el original), con aguas claras y espuma; la hierba, la tierra y la arena se unen con bordes irregulares, y hay más matas y flores.

La v0.37.0 hace visibles las fronteras de los mapas importados: tono de suelo por país, ríos y cordilleras donde los hay de verdad y arboledas en el resto (`NaturalBorders`). Al pulsar la bandera, la tienda o la hoguera de un país, su área queda iluminada y el resto se oscurece.

La v0.38.0 reúne la revisión de las [unidades](docs/audits/unit-art/unidades.jpg) y el [fusilero de élite](docs/audits/unit-art/fusilero.jpg) con nuevos retratos de caballería, trazadoras para las armas de fuego e impactos distintos para perforación, magia y asedio. Los efectos comparten mallas y el combate procesa las llegadas simultáneas en una sola pasada.

La configuración vive en una escena inicial separada: permite elegir los cuatro mapas, 2–16 jugadores, reparto, semilla y dificultad sin crear terreno, NavMesh ni una sesión. Al pulsar **Iniciar** carga Las Marcas y aplica la configuración elegida. Las capturas y pruebas automatizadas omiten esa pantalla.

## Historial de la base v0.22

Los párrafos siguientes describen la base histórica v0.22 y sus validaciones; no son el estado de publicación actual.

La v0.22 distingue los círculos navales, mantiene al guardián anclado al disparar y hace visible la luz de entrenamiento en la puerta. Arena, roca y reglas de desembarco comparten el mismo campo. Europe y NewWorld también suavizan esquinas de costa hasta 0,512 m: terreno, agua, colisión y consultas de navegación usan la misma geometría, con ciudades y muelles protegidos. El caballero articula el trote y sincroniza la lanza con el golpe real.

Windows y Web están exportados en `9fb6beb`. El mapa de colores entra algo más lejos, el zoom mantiene una respuesta proporcional y las regiones de una misma hoguera tienen borde propio. El HUD añade moneda y cuenta atrás de tres segundos. Seguir una unidad conserva su identidad; avanzar atacando por mar recupera su destino y recibir daño respeta el blanco explícito. Esta ronda aprobó 77 casos Unity distintos. [Mapa estratégico y arranque](docs/VALIDATION-v0.22-STRATEGY-START.md).

El mar es algo más oscuro y su color ya no copia los escalones del fondo; los barcos completan el atraque de puertos vacíos y los edificios ajenos ocultan la producción. La revisión anterior de WC3 incorpora la matriz completa de daño, armas instantáneas/proyectiles/área, alcances de adquisición, entrenamiento fuente de un segundo y transporte de diez plazas. Se aprobaron 81 casos Unity distintos en aquella revisión. [Agua y combate: pruebas y límites](docs/VALIDATION-v0.22-WATER-COMBAT.md).

Contrastadas las tablas actuales de Reforged 2.0.4.23745, incluidas sus tres variantes de balance. Hay campos invariantes verificados y otros pendientes de saber qué capa carga el motor. Las ocho unidades nuevas y las variantes Marine se presentan antes de ampliar el catálogo. [Herencia actual](docs/audits/REFORGED-LATEST-INHERITANCE.md) · [Unidades pendientes](docs/audits/SOURCE-ROSTER-NEXT.md).

El catálogo original completo está auditado; faltan unidades, modos y datos heredados del parche exacto para una réplica computativa completa. El minimapa conserva la textura reutilizada de `2a9192b`; su prueba anterior completó 90 s con 900 unidades y 27.000 órdenes sin rechazos, con carga externa. Siguen pendientes las mediciones limpias de 2000/partida avanzada, mayor fluidez Web con 900 unidades y ARM físico; el presupuesto sigue en 500. [Validación inicial v0.22](docs/VALIDATION-v0.22.md) · [Seguimiento de rendimiento](docs/VALIDATION-v0.22-FOLLOWUP.md) · [Fase 2](docs/PHASE2.md).

![v0.22: luz de entrenamiento](docs/audits/v0.22/classic-town-training.webp)

[Animación del caballero: trote, pausa y ataque](docs/audits/v0.22/knight-animation.webp).

## Estado actual v0.33.0

### Escenarios y reglas comunes

| Mapa | Ciudades y grupos | Terreno |
| --- | --- | --- |
| Las Marcas | 33 ciudades, 11 grupos | Mesetas, costa, río, islas y secano al suroeste. |
| Cuatro Riberas | 44 ciudades, 11 grupos | Río largo, cruces, islas y claros irregulares. |
| Europe · Saran | 212 ciudades, 69 grupos; 44 ciudades portuarias incluidas | Geografía europea y mediterránea de datos importados. |
| New World | 293 ciudades, 100 grupos; 59 ciudades portuarias incluidas | Europa y América de datos importados. |

Los cuatro mapas comparten ángulo, zoom inicial, mínimo, sensibilidad, cámara estratégica y sus reglas de partida. El encuadre máximo depende de la extensión geográfica y del espacio disponible bajo el HUD. La vista estratégica oculta detalle táctico y proyecta territorios y puertos sobre el suelo existente; la simulación, navegación y colisiones siguen activas. La transición tiene histéresis para que la rueda no alterne junto al umbral.

![v0.18: vista estratégica](docs/images/v0.18-strategic.png)

Cada jugador empieza con 4 de oro. Las ciudades al azar reparten el mismo número por equipo y dejan el resto neutral. Cada ciudad y puesto tiene un defensor retenido. Una guarnición sólo puede salir si un aliado elegible dentro de su círculo toma el relevo; una orden inválida conserva al defensor. El puerto comparte un único guardián terrestre o naval y la misma sucesión; cada tipo usa su ancla física. Un barco guardián habilita la producción, y un guardián vivo conserva su puesto.

El límite es uniforme: **100 tropas móviles por equipo**, excluidas las guarniciones, en todos los escenarios. Los encargos pendientes cuentan para ese límite. La victoria exige mantener `ceil(ciudades × 0,60)` durante 20 s: 20 ciudades en Las Marcas, 27 en Cuatro Riberas, 128 en Europe y 176 en New World. El último jugador con puestos o tropas también vence; eliminar a una IA no concluye una partida con más rivales.

Los países completos reciben créditos de refuerzo y sus unidades aparecen en la hoguera. Sin salida asignada, esperan allí; clic derecho en terreno fija el punto de salida. Los puestos de frontera muestran propietario y la inspección de una hoguera dibuja su territorio y los puertos miembros.

Cada 60 segundos, conservar al menos una ciudad concede 4 de oro base. Cada ciudad propia de un país completo añade 1 de oro; los países incompletos no aportan ese ingreso. Cada país completo recibe `ceil(ciudades / 2)` créditos de ballesteros; emite uno cada 0,5 segundos, con un máximo de cinco puntos vivos por ciudad del país. Las torres permanentes del puesto usan 46–50 de daño perforante, 0,9 segundos de cadencia y alcance 13. [Reglas y costes](docs/RISK-RULES-v0.16.md) · [Counters](docs/audits/COUNTERS-v0.17.md) · [Escala y procedencia de mapas](docs/MAP-SCALE-v0.15.md).

### Selección, colas y estrategia

La caja de selección prioriza tropas móviles y, cuando no las contiene, permite seleccionar edificios propios. Shift añade. Un doble clic en una ciudad propia agrupa ciudades propias cercanas y visibles. Casa y torre remiten al mismo puesto y el anillo de selección cubre su huella. Los puertos importados conservan una única identidad de selección.

La selección múltiple muestra las colas de cada edificio y permite cancelar encargos concretos. Una compra encarga una unidad por cada edificio compatible seleccionado y descuenta el oro de cada encargo; las colas no disponibles se omiten. Las ciudades y los puertos mantienen colas independientes de tierra y mar.

![v0.20: ciudad y producción simultáneas](docs/images/v0.20-city.png)

![v0.20: retrato, selección y órdenes](docs/images/v0.20-orders.png)

![v0.18: colas múltiples](docs/images/v0.18-queues.png)

| Acción | Control |
| --- | --- |
| Seleccionar / añadir | Clic izquierdo o caja / Shift |
| Mover, atacar o seguir | Clic derecho y soltar |
| Mover cámara / girar | Arrastrar con botón derecho; flechas o bordes / arrastrar con botón central |
| Touchpad | Deslizar dos dedos mueve el mapa; pellizcar amplía alrededor del cursor |
| Zoom / centrar selección | Rueda / Espacio |
| Avanzar atacando / patrulla | A + clic / P + clic |
| Detener / mantener | S / H |
| Ejército / flota | E / N |
| Base inicial / puerto | F2 / F3 |
| Comprar unidades en ciudad o puerto | Q W E R / A S D F / Z X C V con ciudad o puerto seleccionado; o botones |
| Embarcar / desembarcar | B / D con transporte seleccionado |
| Guardar / recuperar grupo | Ctrl + 1…9 / 1…9 |
| Ver grupo territorial / fijar salida | Clic en hoguera / clic derecho en terreno |
| Marcadores | Mantener Tab |
| Pausa / menú | F10 / F1 |
| Chat | Intro (escritorio) o botón Chat (táctil) |
| Música | F8 |
| Saltar a la última alerta | Espacio sin selección |

### Perfiles, arte y mapas

Los perfiles compartidos incluyen los tiempos de preparación de ataque comprobados en las fuentes locales; el backswing queda como metadato y no crea un bloqueo de movimiento inventado. El soldado local no se presenta como una unidad extraída de Europe. La evidencia y los campos aún no resueltos están en la [auditoría de combate v0.18](docs/audits/v0.18-combat-source.md).

La actividad de entrenamiento ilumina la entrada existente de cada edificio. El caballero usa una embestida de lanza; el mortero es un artillero a pie con cañón corto y proyectil arqueado; los impactos distinguen perforación, magia y asedio mediante efectos reutilizados y acotados. Las Marcas y Cuatro Riberas son escenarios originales; Europe y New World conservan sus coordenadas y cantidades importadas. No se distribuyen assets de Warcraft.

![v0.18: Cuatro Riberas](docs/images/v0.18-riverlands.png)

## Desarrollo

Guía de entorno, comandos y publicación: [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md). Controles completos: [docs/CONTROLS-v0.30.md](docs/CONTROLS-v0.30.md).

Abre **Open-Unity.cmd** o añade `RiskAI/` a Unity Hub. La batalla está en `Assets/RiskAI/Scenes/LasMarcas.unity`; la escena de inicio se prepara como índice 0. Con el editor cerrado:

```powershell
.\scripts\Unity.ps1 -Action Test       # Reglas en EditMode
.\scripts\Unity.ps1 -Action PlayTests  # Batallas reales, navegación e input
.\scripts\Unity.ps1 -Action Build      # Builds/Windows-v<VERSION>/RiskAI.exe
.\scripts\Unity.ps1 -Action BuildWeb   # Requiere Web Build Support del mismo editor
```

Ejecuta una operación Unity por proyecto a la vez. Informes: `TestResults/`; logs: `RiskAI/Logs/`. El ejecutable acepta `--riskai-seed 701` y `--riskai-map classic`, `riverlands`, `europe` o `newworld`.

Tras exportar Web, `python scripts/serve_web.py`
sirve la build actual en `http://127.0.0.1:8080`. Para probar desde una tablet en la misma red, usa
`--bind 0.0.0.0` y la IP local del equipo. Las utilidades
`check_web_player.py` y `check_web_ui.py` conservan resultados, consola y
capturas del reproductor real con Playwright y Edge. Su ejecución en Windows
no certifica rendimiento en Android/ARM.

El proxy público de `riesgus.com` se prepara y verifica con
[`docs/DEPLOY-RIESGUS-CLOUDFLARE.md`](docs/DEPLOY-RIESGUS-CLOUDFLARE.md).
El `Check` local no publica ni necesita credenciales; la asociación de las
rutas de producción queda como operación explícita.

La v0.18 tiene build Windows, 171 casos Unity aprobados y 7 pruebas Python. Las sondas incluyen una partida avanzada de 16 jugadores y una carga de hasta 660 unidades; registran respuesta a órdenes, tiempos de fotograma y coste naval. Persisten esperas de navegación y picos: [mediciones y límites](docs/VALIDATION-v0.18.md). [Cambios v0.18](docs/ITERATION-v0.18.md) · [Estructura del código](RiskAI/README.md) · [Diagnóstico en vivo](docs/OBSERVABILITY.md) · [Pendientes](TODO.md).

La v0.19 reúne **213 casos Unity distintos aprobados y ocho Python**, con
repeticiones dirigidas de los fallos encontrados. Europe, tras 900 segundos
simulados, registró 10,05 ms por fotograma de media durante 90 segundos a 1x;
no es una comparación determinista con v0.18. [Validación v0.19](docs/VALIDATION-v0.19.md)
· [Cuatro revisiones Grok 4.6](docs/audits/GROK-v0.19.md). La v0.20 añade una
regresión de victoria con menú abierto y una [revisión UI](docs/audits/GROK-v0.20.md).

Los controles táctiles usan el mismo adaptador de órdenes: un dedo/lápiz
selecciona o arrastra una caja; dos dedos mueven/zoom; un toque de dos dedos
o doble toque da una orden contextual. El toque simple espera 240 ms para
conservar la selección anterior en un doble toque. Las pruebas de dispositivos
son sintéticas: falta comprobar el comportamiento en hardware real.

## Referencias y licencias

`RiskAI.Core` no depende de Unity. `BattleWorld` ordena ticks a 20 Hz; `CombatWorld` resuelve impactos sin depender de la vista; NavMesh y actores aún usan Unity y no garantizan replay determinista. Touch y lápiz cuentan con pruebas sintéticas; Web y Android necesitan validación de plataforma. Multijugador, niebla, guardado y diplomacia siguen pendientes.

El juego distribuye arte propio y KayKit CC0. No incluye modelos, texturas, sonidos, discos ni claves de Warcraft. [Créditos y licencias](THIRD_PARTY_NOTICES.md). Las referencias de investigación y compilaciones quedan fuera de Git.

# Validación de Riesgus v0.38.0

La [PR #25](https://github.com/lveillard/riskai/pull/25) continúa el rediseño de unidades de la [PR #24](https://github.com/lveillard/riskai/pull/24).
La comparación parte de `6614d50`, que ya incluye los cambios del fusilero de élite y el resto de la infantería.

## Lectura en combate

El color del equipo sigue ocupando la gualdrapa. La corona, el estandarte y las anclas permiten separar al mando de tierra del naval. Los generales llevan capa y protección dorada para la cabeza del caballo. La lanza conserva su articulación y el estandarte queda fuera del cálculo de altura del jinete.

![Caballería antes y después y vista elevada](audits/unit-art/caballeria-v038.jpg)

El virote conserva sus dos aletas cruzadas. El fusil y la pistola dibujan una trazadora recta sin retrasar el daño. Los proyectiles de mortero y barco se distinguen por el perfil y la estela. Un destello, un aro de runas y una onda expansiva separan los impactos de perforación, magia y asedio.

![Proyectiles e impactos antes y después](audits/unit-art/proyectiles-v038.jpg)

Las imágenes proceden del reproductor de Unity para Windows con la misma cámara e iluminación por pareja. Los impactos se muestran a los 75 ms. La vista elevada sirve para comparar siluetas en estudio.

## Coste de dibujo

| Modelo o grupo | Triángulos antes | Ahora | Renderizadores activos antes | Ahora |
|---|---:|---:|---:|---:|
| Caballero | 4.966 | 4.698 | 11 | 11 |
| General del ejército | 4.878 | 4.830 | 12 | 12 |
| Mayor de marina | 5.334 | 5.046 | 11 | 11 |
| General de marina | 5.274 | 5.178 | 11 | 11 |
| 128 proyectiles | 124.032 | 17.856 | 320 | 128 |
| 192 impactos | 163.840 | 42.624 | 832 | 320 |

Se contaron los componentes activos y los índices de sus mallas. En los 320 efectos hay un 61,1 % menos de renderizadores activos y un 79,0 % menos de triángulos. La medida excluye el terreno y las unidades. Las llamadas de dibujo dependen también del agrupamiento que haga Unity.

## Prueba aislada de CPU

Medianas en milisegundos. Se ejecutó el nuevo código dos veces, con una ejecución de la base entre ambas, en el mismo reproductor de pruebas para Windows y con el código de cada revisión recompilado. La carga del equipo varió entre ejecuciones.

| Trabajo medido | Base | v0.38 primera | v0.38 segunda |
|---|---:|---:|---:|
| Resolver 128 disparos | 0,7486 | 0,0175 | 0,0359 |
| Resolver 512 disparos | 11,4456 | 0,0763 | 0,1427 |
| Resolver 1.024 disparos | 44,9786 | 0,1456 | 0,2989 |
| Reutilizar 320 efectos | 4,7319 | 0,5376 | 1,1461 |

- **Simulación.** Tres rondas de calentamiento y 37 muestras por tamaño. Se dispararon virotes de arquero a un metro, sin objetivo ni presentación, antes de iniciar el cronómetro. Se midió sólo `CombatWorld.Tick(20f)` para que toda la salva llegara en el mismo paso. Se comprobó que no quedaran disparos pendientes. Se compacta la lista una vez al final del paso. Los impactos mantienen su orden y los supervivientes se pueden consultar durante los avisos.
- **Efectos.** Tras llenar y devolver los objetos una vez, se midieron 61 ciclos de préstamo y devolución de 128 proyectiles (32 de cada tipo físico) y 192 impactos (64 por perfil), rotando los perfiles entre ciclos. Se excluyeron los tiempos de renderizado y la primera creación de las mallas.

Estos tiempos aíslan el mantenimiento de la lista y la reutilización de efectos. Una partida también ejecuta navegación, IA, consultas de área, daño y dibujo. No se pueden extrapolar las cifras a los FPS del navegador.

## Verificación

| Comprobación | Resultado |
|---|---|
| Unity 6000.7.1f1, EditMode | 347/347 |
| PlayMode, seis grupos de pruebas | 37/37 |
| Compilaciones Windows y WebGL | Correctas |
| Europa, 16 jugadores en Edge local | 28,5 s hasta la señal de batalla lista, sin errores |
| Nuevo Mundo, 16 jugadores en Edge local | 33,0 s hasta la señal de batalla lista, sin errores |
| Archivos WebGL, incluidas las licencias | 73.842.968 B frente a 73.786.197 B en v0.37 |
| Herramientas de entrega | 29 pruebas en Windows y la prueba de activación y vuelta atrás en Linux. Comprobaciones del Worker correctas |

PlayMode cubre `AttackPresentationTests`, `GeneratedResourceOwnerTests`, `PresentationIsolationTests`, `SimulationInfrastructureTests`, `SourceGeometryRuntimeTests` y `TowerCombatTests`. La revisión con Opus 5.6 detectó tres problemas corregidos antes de compilar la versión publicada. Se ajustó la malla del virote a 80 vértices, se protegió la lista de proyectiles ante excepciones y se aseguró una posición visible de la trazadora en fotogramas lentos. Las pruebas incluyen un fotograma forzado de 120 ms, la salud del objetivo al reanudar la simulación y el cambio de perfil de una onda reutilizada.

## Partida en WebGL

Se sirvieron en local la publicación anterior y el nuevo paquete. Ambas versiones incluyen el mismo mapa y las mismas reglas. La comparación entre versiones abarca también el arte de la PR #24. Se usó Edge 159 en Windows, a 1.600 × 900 con DPR 1 y una RTX 5080 Laptop, mapa Europa, semilla 19031 y 16 jugadores. Las cuatro sesiones llegaron a 236 unidades y 18 órdenes aplicadas sin pérdida de foco.

Se ejecutó `scripts/measure_web_resources.py --scenario europe` primero durante 25 segundos por versión y después durante 42 segundos en orden inverso. La tabla usa el último informe de 30 segundos de `RuntimeDiagnostics` en la consola de cada sesión. Unity excluye los fotogramas en pausa, por eso varía el número de pasos. Los avisos `requestAnimationFrame` de Edge pueden llegar incluso cuando Unity todavía no presenta un nuevo fotograma.

| Orden | Versión | Pasos | ms por paso de simulación | ms por fotograma activo | Fotogramas de más de 50 ms |
|---|---|---:|---:|---:|---:|
| 1 | v0.37 | 601 | 3,74 | 47,95 | 180 de 626 |
| 2 | v0.38 | 600 | 3,49 | 30,23 | 9 de 993 |
| 3 | v0.38 | 600 | 3,82 | 39,32 | 54 de 763 |
| 4 | v0.37 | 579 | 3,93 | 37,56 | 13 de 772 |

Las cuatro sesiones usaron 597.098.496 bytes de memoria lineal de WebAssembly. El tiempo medio por paso de simulación bajó en las dos parejas. El tiempo por fotograma mejoró en la primera y empeoró ligeramente en la segunda, con más fotogramas lentos. La muestra no permite asegurar una mejora general de FPS. Quedan fuera de esta prueba los dispositivos móviles físicos y Safari.

El [paquete de v0.38.0](https://github.com/lveillard/riskai/releases/tag/v0.38.0) incluye el manifiesto de diez archivos públicos. El origen anterior para volver atrás es `20261226T044721Z-v0370-a7119c6`.

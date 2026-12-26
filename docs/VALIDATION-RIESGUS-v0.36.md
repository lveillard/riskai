# Validación Riesgus v0.36.0

Publicado en https://riesgus.com como `20261226T022130Z-v0360-70c72ea`, desde la PR #22 (`70c72ea`).
Release anterior, disponible para volver atrás: `20261225T075637Z-v0350-8d4cdf7`.

## Pruebas

| Comprobación | Resultado |
|---|---|
| EditMode | 333/333 sobre el código final |
| PlayMode completo, por partes | 334/334 sobre el código final |
| Build Windows / WebGL | correctas |
| Tamaño WebGL | 73.730.077 B (v0.35: 73.057.880 B) |

PlayMode se hizo en cuatro partes por falta de memoria, más `ImportedNavalTests` y `BattleHudTests` aparte: el
reparto deja fuera los casos con dos parámetros, y las dos pruebas nuevas no estaban en su inventario.

Fallos encontrados durante la validación:

- El fallo de la suite completa era del test `BarrelHeldAcrossHelpClosure…`: el menú principal ahora
  detiene la batalla y reanudarla descarta la orden armada. El test usa el panel de ingresos, que no la detiene.
- Una pasada parcial (77/78) falló en `ClassicAndEuropeMatchTeardownRetainsNoNativeMemory`: un salto único de 32 MB en el
  quinto ciclo de Europa, tras cuatro planos. No se repitió en las pasadas siguientes. **La causa no está demostrada.**

## WebGL frente a v0.35

Media por fotograma en Europa, rondas alternadas, primeros 30 s:

| Ronda | v0.35 | v0.36 |
|---|---|---|
| 1, PC tranquilo | 31,1 ms | 30,8 ms |
| 2, PC tranquilo | 39,1 ms | 36,5 ms |
| 3, otro Unity en marcha | 37,0 ms | 48,2 ms |

Con el PC tranquilo no hay pérdida medible. Con otro Unity trabajando, la v0.36 salió más lenta en varias
rondas; puede que aguante peor un equipo cargado, y no está descartado.

Memoria en New World: 658 MB en las dos versiones. Una versión intermedia llegó a 771 MB, porque cada trozo de
costa y cada celda de hierba creaba sus propias listas y el heap web no encoge. Ahora se reutilizan.

`measureFrameMaxMs` puede incluir la carga del mapa (16-31 s) si la medición empieza en los primeros
fotogramas. Para comparar medias, usar `RuntimeDiagnostics 30s`. Los tirones de 100-185 ms al
terminar de cargar existen también en la v0.35.

El probe de New World termina con `success=False` en ambas versiones: la unidad 591 no se mueve.

## Revisión de código

Revisado por Astra y Neon antes de publicar. Corregido:

- Pausa del menú: F10 con el menú abierto lo volvía a pausar o deshacía la pausa del jugador, y el título no cambiaba.
- El menú se reabría en la última página o en la pregunta de salida; en compacto no había forma de reanudar una pausa previa.
- Los errores de configuración no se mostraban en móvil apaisado.
- Las aguas claras de las islas de Las Marcas usaban un tamaño antiguo; la hierba costera no seguía la orilla dibujada.
- Retirados 60 textos, un canal de vértices y el campo de profundidad de costa, que nadie leía.

Sin cambiar: el nivel del agua se toma de la primera muestra (es único en los dos mapas), la arena en pendiente
solo pasa en parte a roca, y las normales de la orilla suponen celdas regulares.

## Revisión visual

- Menús a 1600×900, 412×860 y 860×412: sin excepciones; la pantalla de victoria ya no parte el título.
- Terreno de los cuatro mapas con `RiskArtReview`.

## Producción

- 10/10 archivos verificados en el servidor y 10/10 públicos iguales a su SHA-256.
- Arranque de Europa a 1600×900 y de Las Marcas a 390×844 sin errores de página ni consola.
- `check_web_zoom.py` pasa contra producción.
- Herramientas Python: 30 (1 omitida).

Sin probar: touchpad y móvil físicos, y Safari real.

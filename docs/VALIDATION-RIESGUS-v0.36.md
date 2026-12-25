# Validación Riesgus v0.36.0

**Sin publicar.** Producción sigue en `20261225T075637Z-v0350-8d4cdf7` (v0.35.0).

## Pruebas

| Comprobación | Resultado |
|---|---|
| EditMode | 333/333 sobre el código final |
| PlayMode completo | 331/332, antes de los últimos cambios de memoria |
| PlayMode en cuatro partes | 330/330 sobre el código final; faltan 2 por ejecutar |
| Lápiz, HUD y pantalla inicial | 29/29, después de corregir ese fallo |
| Clases que usan mapas importados, HUD o cámara | 77/78, con la costa ya cambiada |
| Memoria, variantes, mapas importados y costa | 9/9 sobre el código final |
| Build Windows / WebGL | correctas |
| Tamaño WebGL | 73.730.794 B (v0.35: 73.057.880 B) |

Las 2 que faltan son `ImportedPortCitiesHaveBoundedSafeBerthsAndACoastalRoute` en Europa y New World: el reparto
en partes no las incluyó. Pasaron en la suite completa anterior, pero no se han repetido sobre el código final.

- El fallo de la suite completa era del test `BarrelHeldAcrossHelpClosure…`: el menú principal ahora
  detiene la batalla y reanudarla descarta la orden armada. El test usa el panel de ingresos, que no la detiene.
- El fallo de las 78 fue `ClassicAndEuropeMatchTeardownRetainsNoNativeMemory`: un salto único de 32 MB en el
  quinto ciclo de Europa, tras cuatro planos. No se repitió en tres pasadas. **La causa no está demostrada.**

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

## Revisión visual

- Menús a 1600×900, 412×860 y 860×412: sin excepciones; la pantalla de victoria ya no parte el título.
- Terreno de los cuatro mapas con `RiskArtReview`.

Sin probar: touchpad y móvil físicos, y Safari real.

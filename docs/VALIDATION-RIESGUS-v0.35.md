# Validación Riesgus v0.35.0

Publicado en https://riesgus.com como `20261225T075637Z-v0350-8d4cdf7`, desde la PR #21 (`8d4cdf7`).
Release anterior, disponible para volver atrás: `20261005T143709Z-v0345-4e153e5`.

## Unity 6.3 frente a 6.7

| Comprobación | 6000.3.23f1 (v0.34.5) | 6000.7.1f1 (v0.35.0) |
|---|---|---|
| EditMode | 331/331 | 331/331 |
| PlayMode | 330/330 (2824 s) | 330/330 (2225 s) |
| Build Windows / WebGL | correctas | correctas |
| Tamaño WebGL | 76.837.139 B | 73.048.201 B |
| Windows, Europa 45 s, media | 11,05 ms | 10,06 ms |
| Memoria WebGL, Europa | 577 MB | 597 MB |

Rendimiento WebGL en Europa, mismo arte (v0.34.5) y rondas alternadas, media por fotograma:
53,0 / 40,6 / 43,4 ms en 6.3 y 52,4 / 40,4 / 41,5 ms en 6.7. No hay pérdida medible.
La v0.35.0 dio 37,8 ms en una sola medida.

## Texto corrupto en Windows

En 2 de 26 arranques de Windows con 6.7 el texto de la interfaz salió con métricas corruptas.
Los dos fueron seguidos, justo después de compilar; otros 16 arranques no lo reprodujeron.
Unity 6.7 activa por defecto el generador de texto avanzado, principal sospechoso, y
`RtsUiRuntime` fija ahora el estándar, el de 6.3. Los 2 arranques de captura posteriores
salieron bien, pero **la causa no está demostrada**. Si reaparece, empezar por ahí.

## Mapa

- La línea clara del mar venía del campo de costa, que leía como tierra el relleno plano
  situado fuera del rectángulo jugable. Ahora lee la tierra que se dibuja (`ImportedMapSkirt`).
- Fuera del borde, la costa cruza el nivel del agua con pendiente en vez de seguir celdas de 2,56 m.
- `scripts/make_ground_tiles.py` hace que las baldosas de los atlas encajen; `--check` lo comprueba.

Revisado en los cuatro mapas con `RiskArtReview` (`--riskai-art-terrain`, `--riskai-art-posts`).

## Producción

- 10/10 archivos verificados en el servidor y 10/10 públicos iguales a su SHA-256.
- Arranque de Europa a 1600×900 y de Las Marcas a 390×844 sin errores de página ni consola.
- `check_web_zoom.py` pasa contra producción.
- Herramientas Python 30 (1 omitida) y Worker correctos.

Sin probar: touchpad y móvil físicos, y Safari real.

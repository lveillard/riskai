# Validación Riesgus v0.37.0

Publicado en https://riesgus.com como `20261226T044721Z-v0370-a7119c6`, desde la PR #23.
Release anterior, disponible para volver atrás: `20261226T022130Z-v0360-70c72ea`.
En producción: 10/10 archivos con su hash, Europa en escritorio (30,3 s hasta la batalla) y Clásico en tamaño móvil
(12,2 s) sin errores, y control de zoom correcto.

Fronteras naturales en Europa y el Nuevo Mundo, y área del país clara al pulsar su estandarte.

## Cambios

- **Suelo:** cada país tiene un tono distinto al de sus vecinos (coloreado de cuatro tonos, `NaturalBorders`) y una
  franja irregular de tierra y piedra en la frontera.
- **Ríos y cordilleras:** la tabla de `NaturalBorders` da a cada pareja de países su río o cordillera real. Los ríos
  son vados pintados en el suelo; las cordilleras suben hasta 3,4 m, con pendiente limitada y lejos de ciudades,
  campamentos y agua.
- **Árboles y rocas de frontera:** sólo decorativos. No cuentan como bosque, así que no frenan a las tropas.
- **Selección de país:** la bandera y la tienda también responden al clic; antes sólo la hoguera. El país queda
  iluminado con un borde suave y el resto se oscurece.

El atlas de territorios reutiliza dos canales libres de su textura; no hay texturas nuevas.

## Pruebas

| Comprobación | Resultado |
|---|---|
| EditMode | 338/338 |
| PlayMode completo, por partes | 335/335 |
| Build Windows / WebGL | correctas |
| Web local, Europa y Nuevo Mundo, 16 jugadores | sin errores |
| Memoria web, Nuevo Mundo | 658 MB, igual que v0.36 |
| Tamaño WebGL | 73786197 B |

Las pruebas corrieron antes de cambiar el número de versión y las dos imágenes de mapa del menú; el código es el mismo.
Sin medir: fotogramas por segundo frente a v0.36. Sin probar: móvil y touchpad físicos, Safari.

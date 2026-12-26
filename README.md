# Violeta

**Español** · [English](README.en.md)

Programa para Windows que ayuda a preparar planchas de **DTF textil** con CorelDRAW, pensado para gente que no es diseñadora. Se llama así por el fondo violeta que usa para mostrar recuadros blancos y partes que faltan antes de imprimir.

![Violeta](docs/pantalla-es.png)

> **Versión de prueba.** La parte que maneja CorelDRAW se probó con un Corel simulado, y ya se conectó a CorelDRAW 2026, pero falta probar cada paso. Probalo primero con una copia de tu archivo.

## Qué hace

1. **Nueva plancha:** crea la hoja en Corel con un fondo violeta que no sale en el PDF.
2. **Preparar imagen:** quita el fondo sin borrar ese mismo color adentro del logo, y hace semitonos para telas oscuras o claras. El punto se calcula sobre la medida impresa: el mismo lpi sale igual en cualquier imagen. Se pueden cargar varios archivos o una carpeta, usar los mismos ajustes en todos y mandarlos juntos.
   También agrega el **contorno de corte** para TPU o vinilo imprimible: el logo va impreso entero y el plotter corta solo el borde.
3. **Vectorizar:** usa PowerTRACE con opciones simples.
4. **Acomodar:** repite diseños y los ubica para gastar menos largo.
5. **Exportar:** revisa la plancha y saca un PDF 1.7, que admite transparencia. Si hay contornos, los saca en un PDF de corte aparte.
6. **Revisar un PDF:** avisa si el formato no admite transparencia o si hay imágenes con recuadro blanco. Funciona sin Corel.

Busca versiones nuevas en GitHub al abrir (se puede apagar) y se actualiza con un botón. No manda tus archivos a ningún lado. El idioma y el tema (claro, oscuro o el de Windows) se cambian en Ajustes.

## Usarlo

**[Bajar la última versión](https://github.com/Galahad555/Violeta_dtf_maker/releases/latest)** (`Violeta.zip`).

Necesitás Windows 10 u 11 y, para los pasos 1, 3, 4 y 5, CorelDRAW abierto. Las instrucciones y una prueba guiada están en [LEEME.txt](LEEME.txt).

## Compilarlo

En Windows, doble clic en `compilar.bat`: usa el compilador que ya trae el sistema. En Linux, `./compilar.sh` con Mono (paquete `mono-devel`). El programa queda en `dist/`.

Pruebas: `dist\Pruebas.exe .`

## Publicar una versión

1. Cambiar el número en `src/Version.cs`.
2. Agregar esa versión en `CAMBIOS.md`, con líneas `es:` y `en:`.
3. Subirlo a `main`. GitHub compila, prueba y publica, y a los usuarios les aparece el aviso.

El repo tiene que ser público para que las actualizaciones funcionen.

## Código

| Archivo | Qué tiene |
|---|---|
| `src/Imagen.cs` | Quitar fondo y semitonos |
| `src/Varias.cs` | Lista de imágenes y miniaturas |
| `src/Corte.cs` | Contorno de corte |
| `src/Corel.cs` | Todo lo que se habla con CorelDRAW |
| `src/Acomodo.cs` | Ubicar los diseños en la plancha |
| `src/Pdf.cs` | Revisor de PDF |
| `src/Actualizar.cs` | Buscar e instalar versiones nuevas |
| `src/Idioma.cs` | Traducciones |
| `src/Estilo.cs` | Colores, íconos y controles propios |
| `src/Ventana.cs` | La interfaz |
| `tests/` | Pruebas y Corel simulado |

## Qué falta

- [ ] Probar todos los pasos con CorelDRAW real
- [ ] Abrirlo con un botón desde Corel
- [ ] Guardar ajustes por taller
- [ ] Marcas de registro para plotter
- [ ] Capas de blanco y barniz para DTF UV

Proyecto independiente, sin relación con Corel. CorelDRAW y PowerTRACE son marcas de sus dueños.

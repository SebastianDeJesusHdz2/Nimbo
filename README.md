# Nimbo 1.1.0 · Cristal

Nimbo es un estudio de escritura de escritorio para Windows y Linux. Organiza novelas, revistas, presentaciones y otros documentos en una biblioteca local. Escribe por secciones, ilustra tus páginas y prepara tu edición para imprimir.

![Biblioteca de Nimbo con novelas, documentos y revistas en la estantería](docs/capturas/biblioteca.png)

[Manual de uso y recuperación](docs/MANUAL.md) · [Descargar Linux x64](https://github.com/SebastianDeJesusHdz2/Nimbo/releases/download/v1.1.0/Nimbo.AppImage) · [Descargar Windows x64](https://github.com/SebastianDeJesusHdz2/Nimbo/releases/download/v1.1.0/Nimbo-win-Setup.exe)

## Nimbo 1.1.0 · Cristal

Nimbo abre directamente la **Biblioteca**. Pulsa **Continuar** para retomar la última obra, elige **Nueva obra** o abre **Archivos** para importar y respaldar. Los filtros, el orden y la posición se mantienen al regresar durante la sesión. Pulsa una portada para escribir, su título para consultar la ficha o la estrella para cambiar tus favoritas.

### Un espacio para cada tarea

- **Biblioteca** y **Recursos** permanecen arriba. Dentro de cada obra hay una barra compacta. Pulsa **»** para ver los nombres de los apartados. **Manuscrito**, **Lectura**, **Ficha**, **Diseño**, **Organizar**, **Universo**, **Estadísticas**, **Historial** y **Publicar** conservan sus propias páginas. El **Glosario** aparece en novelas y la **Mesa de revista** en revistas.
- **Recursos** reúne imágenes y fragmentos. Selecciona una miniatura para editar nombre, etiquetas y favorita o consultar dónde se utiliza. Al insertar desde el editor, elige la imagen directamente.
- En el editor, **Índice** oculta o muestra los capítulos. **Esc** permite salir del modo de concentración.

### Fondos y estantería

En **Preferencias → Fondos → Elegir carpeta** selecciona tus imágenes. Pulsa las flechas cruzadas de la barra superior o **Ctrl + Mayús + B** para cambiar al azar sin abandonar la página actual. Nimbo recuerda el fondo y evita repetir los archivos ya mostrados hasta recorrer la carpeta. Admite PNG, JPEG, WebP y BMP de hasta 40 MB. Los originales permanecen en su ubicación y no se agregan a Recursos.

Elige un perfil o ajusta intensidad, velo, opacidad de las barras y desenfoque. Puedes atenuar la imagen al escribir o cambiarla al arrancar. En **Preferencias → Apariencia y escritura** elige el tamaño de las obras y el acabado de las baldas, incluido cristal, grafito o flotante.

### Rendimiento

Se reutilizan los datos de las obras sin cambios entre consultas. Las portadas y miniaturas se cargan en segundo plano. Al ampliar la estantería se añaden los siguientes resultados y se mantienen los ya visibles. Las pruebas gráficas usan bibliotecas temporales.

- **Publicar** reúne impresión, perfiles por obra, LaTeX y visor PDF integrado con zoom, doble página y exportación PNG.
- **Archivos** importa proyectos .nimbo, DOCX, ODT, HTML, Markdown y TXT. El centro de publicación también exporta EPUB. Los formatos de texto tienen alcance básico. Usa .nimbo para conservar el proyecto editable.
- **Historial** permite recuperar secciones. Las copias diarias de la base y el respaldo completo en ZIP añaden opciones de recuperación.

![Centro de publicación](docs/capturas/publicacion-1.png)

## Descargar e instalar

Descarga la [última versión de Nimbo](https://github.com/SebastianDeJesusHdz2/Nimbo/releases/latest). En **Windows x64**, abre `Nimbo-win-Setup.exe`. En **Linux x86-64**, descarga `Nimbo.AppImage`. El paquete incluye .NET en ambos sistemas.

### Linux

Para añadir Nimbo al menú de aplicaciones, descarga el [instalador actualizado](packaging/instalar-linux.sh), guárdalo junto al AppImage y ejecuta desde allí:

```sh
sh instalar-linux.sh ./Nimbo.AppImage
```

La instalación es por usuario y no necesita `sudo`. El lanzador extrae el AppImage al abrirlo, lo que permite iniciar Nimbo sin FUSE. Si prefieres abrir el archivo directamente, el AppImage también permite iniciar en modo portátil:

```sh
chmod +x Nimbo.AppImage
./Nimbo.AppImage --appimage-extract-and-run
```

Nimbo necesita las bibliotecas del escritorio, incluidas las de X11 o XWayland, fuentes, ICU y OpenSSL. Un sistema mínimo puede requerir paquetes adicionales. La [prueba de compatibilidad](.github/workflows/build.yml) documenta qué paquetes se instalan en cada contenedor. GitHub Actions prueba la instalación por usuario y la apertura de la biblioteca en Ubuntu 24.04, Debian 13, Fedora 44 y CachyOS x86-64 con un servidor gráfico virtual. A partir de 0.7.3, el instalador y el AppImage incluyen su propio TeX Live, listo para exportar a PDF sin conexión.

## El editor

![Manuscrito de una novela con texto e ilustraciones](docs/capturas/manuscrito.png)

En **Revista → Manuscrito → Hoja → Mesa de revista** puedes probar doce diseños. Elige de una a cuatro columnas, ajusta la separación y la línea divisoria, añade antetítulo y firma o cambia la tipografía del titular. Inserta una imagen en el manuscrito y activa la foto a todo lo ancho para regular su altura máxima. Puedes copiar la composición de otra sección sin cambiar el texto ni los créditos. **Aplicar** confirma el diseño y **Cancelar** descarta el ensayo.

![Mesa de revista de Nimbo Horizonte con el diseño Panorámica](docs/capturas/mesa-de-revista.png)

**Ctrl + K** abre la búsqueda de comandos, obras o secciones según la pantalla. Escribe **/** al empezar una línea del manuscrito o pulsa **/ Bloques** para elegir una herramienta. Usa las flechas y pulsa Intro. Esc cancela la búsqueda. Para escribir una barra al inicio elige «Barra literal». La opción **Tabla** crea una tabla editable como texto a partir de celdas.

En la biblioteca puedes elegir Portadas, Catálogo o Lista. **Preferencias** permite ajustar el material de los estantes y usar los perfiles Ahorro, Equilibrado o Calidad. Estos perfiles cambian el número inicial de obras visibles y la resolución del fondo de la aplicación. Ahorro también omite el desenfoque. El interlineado y el espaciado de escritura se aplican al editor. Revisa la vista previa de impresión para comprobar el PDF.

![Editor de revistas con selector visual de diseños y vista previa](docs/capturas/revista.png)

### Universo, historial y publicación

Dentro de una obra, abre **Universo → Crear universo** y elige las obras que lo compartirán. Añade tarjetas, imágenes de Recursos y fichas del glosario. **Documentos** permite colocar obras y destinos enlazados de ese universo. Los enlaces de Organizar aparecen al colocar ambos extremos en el lienzo.

- Arrastra el fondo para desplazarte y gira la rueda para cambiar el zoom. Haz doble clic en una tarjeta para editarla. Usa **Ctrl + clic** para seleccionar varias y **Mayús + clic** para seleccionar un grupo.
- Para enlazar dos tarjetas, selecciónalas en orden y pulsa **Relacionar**. En **Familia**, crea la relación Progenitor desde el padre o madre hacia el descendiente. En **Relaciones** puedes filtrar y retirar vínculos creados en el lienzo.
- En **Cronología**, crea acontecimientos con año, mes o fecha completa. Vincula su origen a una obra y relaciónalos con personajes para usar los filtros.
- En **Historial**, guarda un borrador con nombre o compara versiones por sección. La restauración crea una obra independiente. Se conservan hasta 30 versiones automáticas por obra, separadas al menos 15 minutos. El universo se guarda aparte. Para proteger también las imágenes y los universos, respalda la biblioteca completa con Nimbo cerrado.
- En **Publicar**, revisa las imágenes ausentes, ajusta la impresión, previsualiza y exporta. Escribe `/` al comienzo de una línea del manuscrito para acceder a los bloques, reutilizar imágenes y abrir las herramientas de organización. **Ctrl + K** abre la paleta general.

### Cubiertas de novela

Abre **Manuscrito → Portada y contraportada · posición e imágenes**. Ajusta el título y la sinopsis con los dos selectores independientes. **Solo imagen** oculta la sinopsis sin borrarla. Para retirar la última hoja de Lectura y del PDF, desactiva **Incluir contraportada** en **Publicar → Composición**. Si el texto es muy largo, revisa la legibilidad en la vista previa de impresión.

## Primera sesión

Abre **Biblioteca → Nueva obra**, elige un formato, escribe un título y pulsa **Crear obra**. A la izquierda se selecciona la sección o el capítulo. Nimbo guarda después de una pausa al escribir. **Ctrl+S** guarda inmediatamente. Desde **Ficha** puedes editar título, autor y descripción. Desde **Glosario** puedes crear fichas, asignar una ficha base y añadir campos heredables.

**LaTeX** entrega un ZIP con el archivo fuente y las ilustraciones. **PDF** utiliza el TeX Live incluido. La selección trae XeLaTeX, pdfLaTeX y LuaLaTeX, fuentes y paquetes de edición, matemáticas, bibliografía, tablas, presentaciones y gráficos. Las plantillas de Nimbo funcionan con esa selección. Si un proyecto LaTeX propio necesita un paquete adicional, puedes adjuntarlo al proyecto o elegir otra instalación en **Preferencias → Publicación**.

## Biblioteca y publicación

Las novelas aparecen como libros giratorios con ocho acabados de letras de encuadernación (`Automática`, `Marfil`, `Oro`, `Plata`, `Cobre`, `Carbón`, `Relieve` y `Tejuelo`), y cada formato documental (`Documento`, `Informe`, `Artículo`, `Apuntes`, `CV`, `Carta`, `Propuesta`, `Acta`, `Presentación` y `Revista`) cuenta con su propia miniatura 3D giratoria. En el editor, sitúa el cursor donde quieres una ilustración y abre **Imágenes**. Puedes escoger una imagen o varias, escribir un pie y elegir la composición de cada una, además de insertar subapartados (`### `), listas numeradas (`1. `), tablas editoriales sombreadas, paletas cromáticas (`[[Paleta: #HEX Nombre | ...]]`) y bloques de firmas (`[[Firmas: ...]]`). **Publicar → Vista previa y PNG** permite comprobar el ajuste del texto alrededor de una imagen antes de imprimir.

En **Glosario → Cuadernillo** puedes elegir el tamaño de papel y exportar todas las fichas o una selección. Cada ficha tiene también su propio botón de PDF. **Publicar → Exportar → Edición completa y fichas** prepara el manuscrito, el proyecto LaTeX, el glosario y los retratos de personaje con sus datos en PDF.

### Preparar una edición

En la biblioteca, **Organizar colecciones** permite elegir varias obras y escribir o elegir el nombre de su estante. La etiqueta bajo cada miniatura abre su ficha. Arrastra la portada, hoja o diapositiva para girarla.

En **Diseño** puedes elegir el marco, la posición del título, la visibilidad del subtítulo y una imagen de contraportada para novelas. La portada ilustrada llena el papel mediante un recorte centrado. El campo Autor determina la firma impresa. Para guardar una edición anterior, busca su nombre en la ficha y utiliza el selector de archivo.

**Proyecto LaTeX avanzado** admite una fuente completa, incluida la clase Beamer. Carga el archivo principal o escribe la fuente y activa su uso. Al cargarlo se copian los paquetes locales y recursos con rutas literales detectables. Adjunta manualmente recursos con rutas construidas mediante macros. El motor automático respeta la directiva de cabecera de TeXstudio para pdfLaTeX, LuaLaTeX o XeLaTeX. También puedes elegirlo en Publicar → LaTeX. Los paquetes del sistema deben estar instalados en el motor elegido. El proyecto exportado conserva la fuente y los recursos adjuntos.

### Importación

Usa **Archivos → Importar biblioteca de LumenWriter…** y selecciona la carpeta de LumenWriter que contiene `Data`. Nimbo copia las obras a su propia base local e identifica las obras ya importadas por su ID. Cada obra se confirma por separado y una importación interrumpida se puede repetir. Cuando la biblioteca contiene una edición de lectura en su taller, **Ficha → Edición anterior** permite recuperar los PDF y el ZIP originales. El PDF generado desde el manuscrito usa la maquetación de Nimbo. El importador convierte el énfasis, las listas, las tablas sencillas y las figuras que puede cotejar con el texto original. La fidelidad de diseños anteriores, estilos de párrafo, tablas WPF y posiciones de figuras requiere cotejo antes de sustituir el editor anterior.

## Compilación

Con el SDK de .NET 10:

```sh
dotnet run --project src/Nimbo.Desktop
dotnet run --project tests/Nimbo.Checks
dotnet run --project tests/Nimbo.Checks -- --pdf
```

La última prueba requiere XeLaTeX. La variable opcional `NIMBO_XELATEX` selecciona su ruta. `NIMBO_TEST_LEGACY` permite verificar una biblioteca anterior contra una base temporal.

## Estructura

- `Nimbo.Core` contiene obras, capítulos, formatos, fichas y herencia de atributos.
- `Nimbo.Application` coordina la sesión de escritura, las revisiones y la recuperación por copia.
- `Nimbo.Storage` guarda en SQLite, comprueba conflictos entre revisiones e importa datos y medios.
- `Nimbo.Publishing` compone PDF y proyectos LaTeX en carpetas temporales y entrega el resultado mediante reemplazo al finalizar.
- `Nimbo.Desktop` contiene las ventanas de Avalonia y el arranque con Velopack.

La compilación en GitHub prepara Windows x64 y Linux x64. Una etiqueta de versión que empiece con `v` genera un borrador de publicación. Las actualizaciones del lanzador requieren versiones publicadas en GitHub Releases.

El avance y las comprobaciones pendientes se registran en [el plan](docs/PLAN.txt).

## Historial de versiones

Resumen de las versiones etiquetadas y de las alfas documentadas en [el plan](docs/PLAN.txt).

| Versión | Cambios principales |
| --- | --- |
| [1.1.0](https://github.com/SebastianDeJesusHdz2/Nimbo/releases/tag/v1.1.0) | Cristal · Biblioteca al iniciar, navegación contextual, fondos por carpeta, controles de transparencia, estantería adaptable, galería de recursos y optimizaciones de carga. |
| 1.0.1 | Menú lateral agrupado, Inicio, Recursos, Diseño y Estadísticas independientes, mesa de revista contextual y publicación en seis pestañas. |
| 1.0.0 | Primera edición · Ficha renovada, publicación con visor PDF integrado, nuevos formatos, proyectos portátiles, recuperación por sección y copias diarias. |
| 0.9.0 | [Universo](docs/CONTINUIDAD.txt) · Lienzo compartido, árboles genealógicos, cronologías, mapas de relaciones, historial de versiones, comandos ampliados y centro de publicación. |
| 0.8.2 | Organización · Recursos de imagen reutilizables, etiquetas, favoritas, enlaces entre obras, secciones y fichas, metas y balance semanal de escritura. |
| 0.8.1 | Contraportada independiente, ajuste de sinopsis y caché según la calidad gráfica. |
| 0.8.0 | Horizonte · Mesa de revista, comandos, 23 bloques, tablas por celdas, cuatro temas nuevos y biblioteca con caché de miniaturas. |
| 0.7.3 | TeX Live integrado para exportar sin conexión y revistas con nuevos formatos, tres columnas y aperturas ilustradas. |
| 0.7.2 | Ajuste de las fichas de bolsillo ilustradas para evitar líneas huérfanas. |
| 0.7.1 | Sumario completo de revista en lectura y PDF. |
| 0.7.0 | Revistas con diseños por sección, menú Hoja para componer el manuscrito y sinopsis en la parte superior de la contraportada. |
| 0.6.6 | Dimensiones uniformes para todas las páginas de cada documento. |
| 0.6.5 | Tira de páginas estable en Lectura y glosario con vista de cuadernillo, atributos por clase y exportación selectiva. |
| 0.6.4 | Más plantillas, mejor ajuste panorámico, fichas por formato y miniaturas que reflejan la obra. |
| 0.6.3 | Corrección de un fallo al abrir documentos. |
| 0.6.2 | Corrección de navegación en Lectura, plantillas Libreta y Reporte simplificadas y mejoras en la edición de novela. |
| 0.6.1 | Lectura página a página y portada de novela ilustrada a página completa con desenfoque. |
| 0.6.0 | Manuscrito y Lectura específicos por formato, libreta UASLP, reportes de práctica y diez formatos de CV. |
| 0.5.7 | Autoescala para presentaciones 16:9, más plantillas y comprobaciones de exportación. |
| 0.5.6 | Correcciones en la vista previa 16:9 y nuevos diseños de diapositivas. |
| 0.5.5 | Presentaciones interactivas 16:9, fichas de concepto, tablas HUD y glosario exclusivo de novela. |
| 0.5.4 | Nuevos acabados de encuadernación, miniaturas 3D por formato, paletas y firmas en PDF. |
| 0.5.3 · Revisión 1 | Tinta Carbón sólida y giro completo de documentos y presentaciones con reverso propio. |
| 0.5.3 | Barra de escritura fija, acceso a la ficha desde el título y nuevo icono. |
| 0.5.2 | Colecciones desde la biblioteca, cubierta y contraportada configurables, marcos y proyectos LaTeX con recursos. |
| 0.5.1 | Primera edición estable, miniaturas por formato y exportación de novela y fichas ilustradas. |
| 0.5.0 alfa 8.1 | Maquetación de bolsillo más compacta y pruebas del cuadernillo y la ficha individual. |
| 0.5.0 alfa 8 | Estantería continua, nuevas paletas, galerías de imágenes y cuadernillo con fichas por clase. |
| 0.5.0 alfa 3 | Plantillas de CV, campos por formato, búsqueda en el glosario y vista previa con XeLaTeX. |
| 0.5.0 alfa 2 | Búsqueda en el manuscrito y reanudación del último capítulo. |
| 0.5.0 alfa 1 | Primera edición de escritorio GPLv3 con biblioteca, editor, glosario e impresión en Windows y Linux. |

## Licencia

El código de Nimbo se distribuye bajo la [GNU General Public License, versión 3](LICENSE) (GPL-3.0-only). Los derechos sobre los manuscritos, ilustraciones y presentaciones que creas siguen correspondiendo a sus respectivos autores. Las bibliotecas de terceros conservan sus propias licencias. Se incluyen los [avisos de PDFium](packaging/pdfium/LICENSE) y los de sus dependencias.

En el manuscrito, **Ctrl+F** busca en la sección abierta. **F3** avanza y **Mayús+F3** retrocede. **Esc** devuelve el foco al texto. Al reabrir una obra, Nimbo recupera la última sección visitada.

### Plantillas y lectura

En **Nueva obra** elige el formato y la plantilla. En un CV, **Perfil y diseño** reúne los datos de contacto y el estilo impreso. Cada sección admite varias entradas con puesto, institución, fechas y resultados. Cambiar el estilo desde Publicar conserva los apartados que ya escribiste.

**Lectura** abre la sección sin herramientas de edición; en **Presentación** despliega un visor panorámico 16:9 (`960 × 540`) con escenario escalable, navegación por diapositiva y tira inferior de miniaturas, mientras que su **Manuscrito** integra vista previa en vivo 16:9, asignación de ranuras visuales (`Plataforma`, `Target & ESRB`, `Referencia visual 1..4`, `Gameplay 1..3`, `Fondo de diapositiva`) e inserción de iconos dentro de celdas de tabla (`[[Imagen N]]`). La pestaña **Glosario** se muestra exclusivamente en obras de tipo **Novela**. **Vista previa** compone el PDF con XeLaTeX y lo muestra con PDFium integrado. En **Publicar → Página** puedes elegir papel, interlineado y sangría. Las preferencias de pantalla se guardan aparte, en **Preferencias → Apariencia y escritura**.

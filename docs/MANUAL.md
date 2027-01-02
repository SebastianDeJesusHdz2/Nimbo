# Nimbo 1.1 · Guía de trabajo

## Empezar y personalizar

1. En **Biblioteca** retoma tu última obra con **Continuar** o consulta las favoritas. En **Nueva obra**, elige uno de los once formatos, escribe un título y revisa la plantilla. Si ya tienes un documento, entra en **Archivos → Importar obra o documento**. La importación crea una obra independiente.
2. Abre **Ficha**. En **Datos editoriales** escribe el título, autor y sinopsis. En **Organizar** configura colección, etiquetas, favoritas y enlaces. Consulta tus metas en **Estadísticas**. En **Créditos y derechos** añade seudónimo, colaboradores, editorial, edición, ISBN, idioma, licencia, biografía y campos propios. Los datos que figuren aquí pueden publicarse en la página de créditos de novelas y revistas. Revisa los campos privados antes de activarla.
3. Abre **Diseño**. Para cambiar el color de la cubierta usa los círculos, un código hexadecimal o **Obtener paleta de la portada** con una imagen cargada. En novela y revista prueba familia tipográfica, tamaño, tinta y opacidad. En novela, alterna entre las dos caras para elegir la posición de la sinopsis y el fondo independiente. La miniatura de estantería y la prueba de impresión representan vistas diferentes.
4. Al abrir una obra usa **»** para ver los nombres de los accesos y **Contraer** para dejar solo los iconos. Cada apartado conserva su página. En **Manuscrito** puedes plegar el índice independientemente o salir de concentración con **Esc**.
5. En **Preferencias → Apariencia y escritura** ajusta paleta, acento, material, tamaño de los libros y calidad. En **Fondos** elige una imagen fija o una carpeta local. Las flechas cruzadas o **Ctrl + Mayús + B** seleccionan otra imagen al azar. Si la carpeta ya no está disponible, vuelve a seleccionarla. El modo Ahorro omite el desenfoque. **Quitar fondo** conserva tus archivos.
6. Usa **Recursos** para importar ilustraciones. Pulsa la miniatura para editar su descripción y consultar sus usos. Guarda los cambios antes de cerrar. Los fondos externos son independientes de las ilustraciones de la obra.

![Diseño de una novela](capturas/ficha-1.png)

## Escribir y organizar

Escribe una barra al inicio de una línea del manuscrito y busca una acción por nombre. Si necesitas una barra normal elige **Barra literal**. También puedes abrir los comandos con **Ctrl + K**.

- **Fragmentos y plantillas** permite guardar texto seleccionado, reutilizar una tabla o conservar una paleta escrita. Los fragmentos están disponibles en otras obras de la misma biblioteca.
- **Enlace a obra, sección o ficha** inserta una etiqueta de texto y guarda una referencia en Organizar. La referencia usa identificadores. El texto visible puede editarse y queda fijo al renombrar el destino.
- **Duplicar sección** copia el contenido y sus referencias de imagen. **Nota privada** guarda una anotación editorial fuera del texto publicado.
- **Buscar y reemplazar en la obra** revisa el texto de todas las secciones. Admite expresiones regulares y reemplazo literal. Revisa las coincidencias antes de aplicar. Se guarda una versión previa. Ctrl + F actúa sobre la sección abierta.
- **Recursos** permite buscar imágenes, marcarlas con estrella y guardar el cambio. **Ver usos** consulta las obras y universos actuales. Una imagen también puede estar en versiones anteriores.
- **Revista → Mesa de revista** ofrece doble página cuando el artículo ocupa varias hojas. Aplicar el estilo a toda la revista copia la composición sin reemplazar textos ni firmas. Se guarda un punto de recuperación antes del cambio.
- **Universo** admite tarjetas de seis colores. Usa Encuadrar para ajustar la vista y PNG para guardar lo visible. Las tarjetas ocultas por un filtro quedan fuera de la captura.

## Publicar

En **Publicar → Página** configura el papel, la orientación, los márgenes y el espacio de encuadernación. Para dimensiones propias elige **Personalizado**. Marca el control de márgenes para usar las cifras que has introducido. Las presentaciones conservan el lienzo 16:9 y el cuadernillo de fichas usa su propio formato.

En **Composición** configura los encabezados, el índice y la numeración de los documentos de texto. Puedes añadir créditos y dedicatoria a novelas y revistas. Para la novela también puedes desactivar la contraportada. **Perfiles** guarda las preferencias de página, composición, sangría, interlineado y tinta en la obra actual. Al aplicar un perfil también se recupera su dedicatoria. Una fuente LaTeX personalizada controla su propia composición. Actívala únicamente si conoces y has revisado su contenido.

En **Revisión** comprueba avisos y en **Exportar** elige el formato de salida. La pestaña **LaTeX** permite adjuntar fuentes y recursos. La vista previa compone el PDF localmente. Navega por número, ajusta el zoom o activa Doble página. Guarda el PDF ya generado o exporta las páginas numeradas en una carpeta independiente, a 3000 píxeles por el lado mayor. La vista de Lectura es una aproximación para escribir. Revisa el PDF antes de imprimir.

![Centro de publicación](capturas/publicacion-1.png)

| Formato | Alcance |
| --- | --- |
| .nimbo | Proyecto editable con secciones, imágenes, fichas, perfiles, archivos adjuntos y datos editoriales. Al importar cambia el ID y se desactiva la fuente LaTeX propia. El límite de importación es de 64 MB de JSON y 2 GiB de recursos. |
| PDF y PNG | Edición de apariencia fija. PNG exporta una imagen por página desde la vista previa. |
| EPUB y HTML | Lectura adaptable con índice e imágenes al final de cada sección. HTML integra las imágenes en el archivo. EPUB se exporta en español. |
| DOCX y ODT | Intercambio básico de encabezados y párrafos. Las tablas complejas, las imágenes y los estilos de otros editores pueden perderse. |
| Markdown y TXT | Texto plano. Markdown identifica el título con una almohadilla y las secciones con dos. |
| HTML de entrada | Importación básica de texto y encabezados. Omite scripts y estilos. |
| LaTeX | Proyecto fuente en ZIP. El editor de fuente admite cargar un documento .tex y sus recursos. |

Para trasladar una obra usa el proyecto. Para mover universos, historial, fragmentos y varias obras interconectadas utiliza el respaldo completo. Los formatos de intercambio de texto parten del manuscrito, no interpretan una fuente LaTeX propia.

## Protección y recuperación

- **Ctrl + S** fuerza el guardado. Al editar, Nimbo conserva hasta 30 versiones automáticas por obra, separadas por al menos 15 minutos. Los borradores con nombre se guardan aparte.
- En **Historial** abre una sección modificada y compara las dos columnas. Puedes restaurar la obra como copia o recuperar una única sección en la obra actual. Esta última acción guarda antes una versión completa.
- **Biblioteca → Archivos → Recuperar obra de copia diaria** crea otra obra desde una de las tres últimas copias de la base disponibles. Se generan al arrancar con una biblioteca que ya contiene obras, una por día de uso. Se pueden desactivar en Preferencias. Estas copias comparten los archivos de imagen de la biblioteca.
- **Archivos → Respaldar biblioteca completa** genera un ZIP con una copia verificada de SQLite, obras, historial, universos, recursos y preferencias de texto. Guárdalo en otro disco. No se incluyen las copias diarias, las cachés ni las pruebas PDF. El ZIP puede incluir datos privados y rutas locales.
- Para recuperar todo el ZIP, cierra Nimbo y extrae la carpeta Biblioteca en una ubicación aparte. Conserva la carpeta actual con otro nombre y coloca la recuperada en su lugar. En Linux se encuentra normalmente en ~/.local/share/NimboStudio/Biblioteca. En Windows está en %LOCALAPPDATA%\NimboStudio\Biblioteca. Verifica las obras antes de retirar el respaldo anterior. Las copias no recuperan pulsaciones que nunca llegaron a guardarse.

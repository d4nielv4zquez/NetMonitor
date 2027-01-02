# NetMonitor 6.8

- Desconectar se respeta: no hay reconexión automática hasta pulsar Conectar (también tras reiniciar).
- Menús agrupados (Equipos, Visualización, Ajustes; en cada equipo, Herramientas y Opciones).
- Acerca de: se retiran el código QR y el teléfono.
- publicar.bat: sube el código y el instalador a GitHub con su propia sesión (requiere git y GitHub CLI).

# NetMonitor 6.7

- Actualización desde la aplicación (menú, Acerca de y Configuración). Descarga el instalador de la última
  publicación de github.com/d4nielv4zquez/NetMonitor y verifica su SHA-256 antes de abrirlo.
  Para publicar: etiqueta «vX.Y» y adjuntar el instalador (.exe con «instal» en el nombre).
- MikroTik: corregido «unknown parameter numbers»; selección de interfaz, redes, etiqueta ETECSA y Rx/Tx.

# NetMonitor 6.6

- Novedades de la versión al abrir por primera vez tras instalar, y en Acerca de.
- La cuenta del portal se puede guardar sin PIN (cifrada por Windows para su usuario).
- Experimental: enlace wlan de un router MikroTik en la barra de Internet (Configuración > General).

# NetMonitor 6.5

## Rendimiento
- Se eliminó un repintado doble durante las animaciones; las respuestas de ping se agrupan antes de repintar.
- Fondos de tarjetas y bandera en caché; animaciones a 30 fps medidas por tiempo.
- Transiciones más limpias (sin barrido de luz ni parpadeos; ámbar solo tras dos muestras malas seguidas).

## Barra inferior
- Sin gráfica; descarga y subida separadas, actualizadas cada 3 s.
- Se resalta en color cuando el tráfico es alto (Configuración > Apariencia, 1024 KB/s por defecto).

# NetMonitor 6.4

## Ventana principal
- Siempre en primer plano (menú y Configuración > General).
- Arrastrar equipos para ordenarlos: encajan en la rejilla y el orden («Manual») se guarda.
- Cuadros: más separación entre IP y latencia. Cuadros mini: un clic abre el cuadro completo.
- Doble clic en el globo del panel de Internet: cambia de modo (Nauta → alternativa → resto del mundo).
- Con Internet: IP pública, país y bandera difuminada en diagonal. Consulta https://ipwho.is y flagcdn.com;
  se puede desactivar en Configuración > Apariencia.
- Barra inferior: descarga y subida con cifra animada y gráfica de fondo.

## Red
- El escaneo admite cualquier rango de la red local (no solo los privados); nunca direcciones de Internet.

## Configuración y Acerca de
- Configuración rediseñada como el instalador: barra lateral, tarjetas y ventana sin bordes.
- Acerca de: avatar, correo, GitHub fijo.

## Correcciones
- La opción «Doble clic abre» de cada equipo no se guardaba al cerrar el programa.

# NetMonitor 6.3

- En el modo «Punto de color», el punto se une a la etiqueta de latencia: «● 12 ms» en verde, en ámbar con latencia
  alta o pérdidas y «● Offline» en rojo. Al cambiar de estado: color gradual, destello de la etiqueta, el texto entra
  deslizándose y salen ondas desde el punto. En cuadros mini el punto sigue en la esquina.

# NetMonitor 6.2

## Cambios
- El punto de estado se coloca en el borde derecho de la tarjeta (ya no se solapa con el icono del equipo) y
  conserva el efecto de transición (color gradual, anillos y latido). Se elige en Configuración > Apariencia o en el menú.
- Nueva vista «Cuadros mini»: solo el icono del equipo y su indicador; un punto azul marca los equipos nuevos.
- Menús contextuales con iconos y aspecto más limpio (selección redondeada, separadores finos).
- Configuración más minimalista: iconos en cada sección e interruptores en lugar de casillas.
- Tamaño de la interfaz ajustable del 50 % al 150 % (Configuración > Apariencia o menú «Tamaño de la interfaz»).
- Acerca de: logotipos de C#, .NET, Windows Forms, Visual Studio y GitHub, y botón de GitHub.
  El enlace se escribe en Configuración > General > Enlace de GitHub.
- Configuración > Dispositivos: el botón de equipos detectados ahora dice «Buscar equipos».

# NetMonitor 6.0

## Región de conexión (sustituye a «Estoy en Cuba»)
1. Cuba · Nauta Hogar / WiFi ETECSA: Conectar, Portal web, Desconectar, saldo y reconexión automática.
2. Cuba · vía alternativa (Starlink / redes privadas): botón «Abrir el login» con dirección configurable y
   vigilancia de esa dirección en un puerto configurable; avisa cuando responde estando sin Internet.
3. Resto del mundo: solo se vigila Internet y se avisa cuando hay o se pierde.
Se elige en el instalador (paso «Conexión») y en Configuración > General. Los ajustes antiguos se migran solos.

## Equipos
- El recuadro entero muestra el estado (verde/ámbar/rojo) con transición de color; al cambiar entre en línea y sin
  conexión hay onda de luz, anillo y borde brillante. Desaparece el punto de color.
- Cada equipo caído muestra cuánto lleva sin conexión (p. ej. «Offline · 12 min»).

## Mejoras
- No molestar (30 min, 1 h, hasta mañana): silencia globo y sonido; los avisos siguen apareciendo en la ventana.
- Exportar la lista a CSV (Excel).
- El icono de la bandeja resume «N en línea · N sin conexión».
- La dirección de login solo admite http/https (no puede lanzar otros programas).
- Correcciones: respuesta de mensajería sin cerrar, fuente del menú creada en cada apertura, foto original bloqueada
  al recortar, código sin uso eliminado.

# NetMonitor 5.3

## Novedades
- Ordenar los equipos por creación, IP o MAC (botón de la cabecera, menú y Configuración).
- Nueva vista de cuadros compactos (detallada → compacta → cuadros).
- Equipo nuevo: solo se muestra la etiqueta NUEVO, sin el nombre repetido.
- Eliminar un equipo ya no deja huecos «No configurado»; los antiguos se limpian al abrir.
- Equipos detectados en la red: botón «Limpiar listado».
- Fondo flotante: solo recuadros, sin fondo; los espacios vacíos dejan pasar los clics. Asa en la esquina inferior derecha para cambiar el tamaño.

- Cabecera: en el modo de una columna el nombre ya no se corta (la columna estrecha mide 360 px; si aun así
  no cupiera, se muestra solo el icono).
- Instalador moderno: asistente con diseño propio, pasos laterales, interruptores, selector de color, barra de
  progreso animada, detección de instalación previa (actualiza sin tocar sus datos) y desinstalador con el mismo estilo.

## Limpieza
- Se eliminó el nombre antiguo del proyecto de todo el código, recursos, carpetas y archivos.
  Los ajustes que la aplicación guardaba en el Registro con el nombre anterior no se migran: la primera vez
  se usarán los valores por defecto (los equipos, en la carpeta Data, no se tocan).

# NetMonitor 5.2

## Correcciones
- Editar equipo / cambiar la foto (clic en el icono): se quitó la carpeta relativa "Devices" que se creaba en el
  directorio de trabajo; si ese directorio no era escribible (Archivos de programa, inicio con Windows, acceso
  directo con "Iniciar en" distinto) .NET lanzaba el error de ruta no encontrada. Ahora solo se usa Data\Images
  (junto al .exe) y se crea si falta.
- Cambiar la foto ya no deja la ventana oculta si algo falla; se muestra el motivo en vez del cuadro de error de .NET.
- Iconos .ico: el recurso alternativo volvía a pedir el mismo tamaño y fallaba; ahora usa el tamaño del icono.
- Imágenes que no se pueden abrir: aviso en lugar de un error por valor nulo.
- Cualquier error inesperado se anota en Data\error.log y se muestra un aviso (en lugar del cuadro de .NET).

## Novedades
- Aviso "Portal ETECSA disponible" cuando el portal vuelve a responder y no hay Internet
  (Configuración > Notificaciones > Internet). Máximo un aviso cada 30 s.
- Reconexión automática (desactivada por defecto): si la red se cae del todo y vuelve sin Internet, inicia sesión sola
  con la cuenta guardada. Pide el PIN una vez (la contraseña solo vive en memoria), no actúa tras pulsar Desconectar,
  espera la tolerancia de cortes, reintenta cada 20 s y se detiene tras 3 intentos fallidos.

## Pruebas de la 5.2
NO se pudo compilar ni ejecutar en el entorno donde se escribieron los cambios (sin compilador de C#).
Compile con compilar.bat (ver arriba) y pruebe: editar equipo, cambiar foto (PNG, JPG, ICO), aviso del portal y reconexión.

# NetMonitor 5.1
Propietario y desarrollador: Daniel Alejandro Castillo Vázquez
d4nielv4zquez.pc@gmail.com

## Novedades de la 5.1
- Instalador (NetMonitor_Instalador_5.1.exe): carpeta, "¿Vive en Cuba?", modo, skin, transparencia, accesos directos,
  inicio con Windows e inicio oculto. Instala solo para su usuario (sin administrador) y crea Desinstalar.exe.
  Opciones para scripts: /S (silencioso) /D=carpeta /NOCUBA /SKIN=Neón /AUTOSTART /NOLAUNCH.
- Empieza desde cero: sin dispositivos, con botones para añadir uno o buscar en la red.
- "Vivo en Cuba": si se desmarca (instalador o Configuración > General) se ocultan Conectar, Portal web, Desconectar,
  el ping al portal y el saldo. Fuera de Cuba basta con que responda el servidor de ping.
- Desenfoque Aero rehecho: ya no usa una ventana auxiliar. La app se excluye de la captura, fotografía lo que hay detrás,
  lo desenfoca y lo dibuja dentro de la ventana con las esquinas redondeadas. Requiere Windows 10 2004 o posterior.
  Mientras está activo la ventana no sale en capturas de pantalla ni al compartir pantalla.
- "Equipos detectados" y "Buscar equipos en la red" abren una sola ventana.
- Skin Neón: fondo negro y grises, sin tonos rojizos.
- El panel de Internet muestra "Internet" (antes "Google"): es el ping al servidor configurado en Notificaciones.
  Ese servidor mide la latencia; la comprobación de conexión usa la dirección de DetectUrl en Data\internet.cfg.

## Notas
- El instalador no está firmado: Windows SmartScreen puede avisar ("Más información > Ejecutar de todos modos").
- Para compilar el instalador: instalador_fuente\mkinst.txt.

# Historial 5.0

## Novedades de la 5.0
- Portal ETECSA: se sigue la redirección posterior al acceso (ahí viene el identificador de sesión).
  El acceso se confirma comprobando Internet; si conecta pero falta el identificador, se avisa sin tratarlo como fallo
  y se guarda Data\portal_diagnostico.txt (sin la contraseña).
- Cronómetro: un corte breve muestra "Verificando conexión…" y no lo reinicia. Solo se da por caído tras
  varias comprobaciones fallidas y la tolerancia configurada (15 s por defecto).
- Cuenta guardada con PIN (4 a 12 números), cifrada y ligada a su usuario de Windows. Tras 5 PIN erróneos se borra.
- Seguimiento por MAC: si un equipo cambia de IP conserva nombre, icono y ajustes. Ante la duda no mueve nada.
  Si otra MAC ocupa la IP se marca "IP ocupada" (clic derecho para aceptar la nueva MAC).
- Auto-agregar IP nuevas con etiqueta "Nuevo" (desactivado: Configuración > Dispositivos).
- Apariencia nueva: fondo translúcido y recuadros sólidos, bordes suavizados, opacidad del fondo 15-100 %,
  desenfoque Aero opcional (experimental).
- Contadores Online / Offline centrados (clic para filtrar); se quitó el buscador inferior.
- Vista compacta: un clic despliega el equipo y otro lo recoge. Doble clic lo abre.
- Sin botón en la barra de tareas: queda en la bandeja del sistema. Opción para iniciar oculto.
- Se quitó la pantalla de bienvenida; "Acerca de" rediseñado; icono nuevo.

## Notas de uso
- Copie su carpeta Data (incluida Data\Images) junto al nuevo NetMonitor.exe.
- Si Windows 11 oculta el icono de la bandeja, está en la flecha "^"; puede arrastrarlo junto al reloj.
- El seguimiento por MAC solo funciona en las redes locales propias que la app explora. Los teléfonos con
  "MAC aleatoria" pueden aparecer como equipos nuevos.
- La cuenta guardada no se traslada a otro PC o usuario. El PIN protege contra accesos casuales.
- No comparta Data\sesion.cfg ni Data\cuenta.cfg.

## Limitaciones
- Las ventanas antiguas (editar equipo, perfiles, búsqueda) y algunos diálogos conservan su estilo anterior.
- Fondo flotante: las zonas vacías dejan pasar el clic; la ventana se mueve desde la barra superior.

## Pruebas de la 5.0
Probado en Linux con Mono: acceso, cortes de 7 s y 40 s, desconexión y PIN contra un portal SIMULADO;
traslado por MAC y alta automática con datos simulados; vista compacta, temas y "Acerca de".
Sin probar: portal real de ETECSA, transparencia real y Aero en Windows, bandeja, notificaciones,
exploración de una red real y escalado de pantalla.

# Historial 4.0

## Novedades de la 4.0
- Nuevo nombre: NetMonitor (NetMonitor.exe). Los ajustes guardados con el nombre anterior se copian solos.
- Pantalla de bienvenida (desactivable en la propia pantalla o en Configuración > General).
- Botón de engranaje: Configuración, Añadir dispositivo, Notificaciones, Acerca de.
- Apariencia: modo oscuro, claro o según Windows; skins Grafito, Océano, Esmeralda, Violeta, Ámbar y Neón;
  contorno (ninguno, fino, grueso, degradado); opacidad 60-100 %; fondo flotante; ocultar paneles.
- Notificaciones de Internet (conexión, pérdida, recordatorio de tiempo, saldo bajo) y de equipos
  (desconexión, regreso, paquetes perdidos, IP nuevas), con sonido propio opcional. Los avisos cercanos se agrupan.
- Los ajustes nuevos se guardan en Data\ajustes.cfg.

## Logotipos
La bienvenida muestra fichas propias con las siglas de cada tecnología. Para usar los logotipos oficiales,
guarde en la carpeta Logos (junto al .exe): csharp.png, dotnet.png, winforms.png, gdi.png, visualstudio.png.

## Limitaciones
- Las ventanas antiguas (editar equipo, perfiles, búsqueda) conservan su estilo oscuro y parte de sus textos en inglés.
- Fondo flotante: las zonas vacías dejan pasar el clic; la ventana se mueve desde la barra superior.

## Pruebas de la 4.0
Compilado y probado en Linux con Mono: bienvenida, Configuración, modo claro, skins, contornos, copia de ajustes
anteriores y conexión/avisos/desconexión contra un portal SIMULADO.
Sin probar en Windows: transparencia, fondo flotante real, esquinas redondeadas, notificaciones, sonido,
inicio con Windows y escalado de pantalla.

# Historial 3.0

## Novedades de la 3.0
- Corregido el "0..." en la latencia y Offline (error al medir el texto).
- Fotos reducidas por pasos y recortadas con borde suave; sin foto se dibuja un icono vectorial del tipo.
- MAC en cada tarjeta. Solo existe para equipos de la red local; la última conocida se guarda en el perfil.
- Monitor de Internet: estado, cronómetro, ping a 8.8.8.8, respuesta del portal y saldo (si conecta desde la app).
  El cronómetro cuenta desde que la app detecta la conexión.
- Conectar / Portal web / Desconectar.
  "Conectar" inicia sesión y guarda el enlace de desconexión en Data\sesion.cfg (la contraseña no se guarda;
  no comparta ese archivo). Si abrió la sesión en el navegador, copie el enlace LogoutServlet y pulse "Desconectar".
  Direcciones editables en Data\internet.cfg.
- Aviso de IP nuevas: explora cada 90 s las redes locales propias (/24 privadas) que contienen equipos de su lista.
  El primer recorrido registra lo que encuentra. Icono de radar para ver y añadir equipos.
- Iconos de línea, tarjetas minimalistas y transiciones al filtrar, cambiar columnas y cambiar de estado.

## Pruebas de la 3.0
Probado en Linux con Mono: ventana, filtro animado, lista de detectados, y conectar/saldo/desconectar contra un portal SIMULADO.
Sin probar: portal real de ETECSA (protocolo tomado de clientes de código abierto), exploración de una red real,
notificaciones de Windows y escalado de pantalla.

# Historial 2.0

## Novedades
- Ventana de 1 o 2 columnas (botón ▥); al arrastrar los bordes admite hasta 4.
- Vista compacta o detallada (botón ≡).
- Tarjetas con latencia, pérdida de paquetes, tipo de equipo e historial de las últimas 30 respuestas.
- Insignia de tipo: Windows, Linux, Android, Apple, Router, Cámara, TV, Servidor, Internet.
  Se deduce del nombre y, si no basta, del TTL (marcado "(TTL)", es una estimación).
  Se corrige con clic derecho > Tipo de equipo.
  Para usar iconos propios: carpeta Badges junto al .exe (Windows.png, Linux.png, Router.png...).
- Contadores en línea/fuera (clic para filtrar), buscador y aviso de IP repetida.
- Un equipo se marca Offline tras 2 paquetes perdidos seguidos.

## Windows 10/11
- .NET Framework 4.8, sin pedir permisos de administrador.
- Manifiesto con soporte DPI, esquinas redondeadas (11) y barras oscuras.
- Tecla rápida con RegisterHotKey (sustituye al gancho global de teclado).
- Instancia única: abrir de nuevo el programa muestra la ventana existente.

## Correcciones
- Al editar un equipo se guardaba el nombre en el campo IP interno.
- Al cambiar de perfil seguían haciendo ping los equipos del perfil anterior.
- Eliminar un perfil no borraba su archivo .json.
- El icono de un equipo nuevo se guardaba sin número (Device_.png).
- El servidor de mensajes (puerto 28082) solo acepta IP de la lista actual y mensajes de hasta 8 KB.
  Sigue sin cifrado ni clave.
- Antes de guardar un perfil se crea una copia .json.bak.

## Cambios de comportamiento
- "Ping a puerto" usa TCP con cualquier puerto, incluido el 80.
- La pantalla de bienvenida se eliminó.
- El programa ya no se ejecuta como administrador: colóquelo en una carpeta con permiso de escritura (no en Archivos de programa).

## Compilar
1. Visual Studio con "Desarrollo de escritorio de .NET" y paquete de destino .NET Framework 4.8.
2. Abra NetManager.csproj y compile en Release.
3. Copie Datos_originales\Data junto al .exe (bin\Release).

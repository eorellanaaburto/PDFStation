# Sistema visual

## Temas

Los colores provienen de la especificación §7.

| Token | Blanco | Negro |
|---|---|---|
| WindowBgBrush (fondo) | #F0F3F8 | #0B0E13 |
| TopBarBrush | #FFFFFF | #10151D |
| SidebarBrush | #E6EBF2 | #141922 |
| CardBrush | #FFFFFF | #191F29 |
| PanelBrush | #FFFFFF | #171D27 |
| ViewerBrush | #DFE5EC | #080B10 |
| TextBrush | #162033 | #F1F5F9 |
| TextSecondaryBrush | #64748B | #94A3B8 |
| BorderBrush | #D2DAE7 | #2C3543 |
| SelectionBrush | #DBEAFE | #183653 |
| AccentBrush (azul) | #0879E8 | #0879E8 |
| BrandBrush (rojo) | #DC3545 | #EF4444 |
| SuccessBrush | #22A95C | #22C55E |

Tokens adicionales (no estaban en la especificación): `HoverBrush`, `WarningBrush`, `ErrorBrush`, `DisabledTextBrush`.

## Uso

- Todos los colores se consumen con `{DynamicResource Token}`. Excepciones: texto blanco sobre distintivos de color (ID de herramienta) y en el botón principal.
- Estilos compartidos en `Themes/Common.xaml`: botón principal (`PrimaryButton`), texto secundario (`SecondaryText`), tarjeta (`CardBorder`).
- El tema se elige en la barra superior (Blanco, Negro o Sistema) y se aplica de inmediato.
- El botón de favorito (`StarButton`) se define en la vista que lo usa. Las barras de desplazamiento (`ScrollBar`) están en `Themes/Common.xaml`: finas, sin flechas y con los colores del tema.

## Diseño de la ventana principal

Basado en la imagen de referencia del proyecto, con datos reales:

- **Barra superior:** marca y eslogan, selector de tema.
- **Barra de herramientas:** acceso directo a las herramientas implementadas (01, 02, 03, 15, 14, 11, 22, 42).
- **Menú lateral:** Inicio, Favoritos, categorías, cada una con un icono de Segoe MDL2 Assets (códigos verificados dibujándolos con la fuente instalada). Algunos iconos son genéricos, como el de Comprimir, que se ve pequeño. Se contrae con Ctrl+B. "Recientes" está deshabilitado: su contenido está en el panel derecho.
- **Centro de herramientas:** buscador, favoritos (★) y cuadrícula de tarjetas con icono y estado. Las categorías se filtran solo desde el menú lateral (no hay chips duplicados en el centro).
- **Columna derecha (solo en el centro de herramientas):** zona para arrastrar archivos (se pasan a la herramienta que se abra después) y lista de archivos recientes (salidas reales de operaciones completadas).
- **Panel inferior:** operaciones de la sesión actual, con contadores de completadas y errores.
- **Barra de estado:** mensaje, disponibilidad del catálogo y motor PDF.

No incluido por ahora: botones Abrir, Guardar, Editar, Firmar, OCR e Imprimir (sus herramientas no están implementadas), vista de lista, panel de estadísticas y botones de pausa y cancelación de cola.

## Limitaciones

- Barras de desplazamiento, menús contextuales y cuadros de diálogo nativos (OpenFileDialog) siguen el tema de Windows, no el de la aplicación.
- Los tooltips usan el estilo global; no se verificó visualmente el contraste.
- Icono: PNG de 256 px y ICO de una sola resolución (256 px), generados por script. El ICO multirresolución y el SVG están pendientes.
- Icono generado de forma programática: es un icono provisional, no un diseño final de marca.



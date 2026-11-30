/*
 * Plantilla de importación (formato WooCommerce) con una fila de AYUDA y filas de EJEMPLO.
 * El importador ignora la fila cuyo Type es «AYUDA» y todo SKU que empiece con «EJEMPLO-» (y sus variaciones),
 * para que nunca lleguen a la tienda aunque el cliente olvide borrarlas.
 */
import { toCsv } from './csv';

export const HELP_TYPE = 'AYUDA';
export const EXAMPLE_PREFIX = 'EJEMPLO-';

const HEADER = [
  'Type',
  'SKU',
  'Name',
  'Parent',
  'Published',
  'Short description',
  'Description',
  'Stock',
  'Regular price',
  'Categories',
  'Images',
  'Attribute 1 name',
  'Attribute 1 value(s)',
  'Attribute 2 name',
  'Attribute 2 value(s)',
];

const HELP = [
  'AYUDA (borra esta fila y las de EJEMPLO antes de subir). Tipo de fila: simple = producto normal · variable = producto con calibres, colores o diámetros · variation = cada calibre/color de un variable',
  'Código único sin espacios (ej. SRP-MNT22). Si el SKU ya existe en la tienda, el producto se actualiza; si no, se crea',
  'Nombre que verá el cliente en la tienda (máximo 200 caracteres)',
  'Solo en filas variation: el SKU del producto variable al que pertenece. En simple y variable déjalo vacío',
  '1 = visible en la tienda · 0 = oculto (lo publicas después desde el panel)',
  'Texto corto que sale debajo del nombre (opcional)',
  'Ficha completa del producto (opcional). Puede ser texto normal o el HTML que exporta WooCommerce',
  'Piezas en existencia, número entero (ej. 6). En filas variable déjalo vacío: las existencias van en cada variation',
  'Precio en pesos, sin $ ni comas (ej. 9800.00). En filas variable déjalo vacío: el precio va en cada variation',
  'Categoría > Tipo, y la marca como Marcas > Nombre. Ej.: Munición > Pellets, Marcas > Cóndor Ammo (si no hay tipo: Rifles PCP, Marcas > Sierra PCP)',
  'Déjalo vacío. Las fotos se suben aparte en el panel, nombradas con el SKU: SKU.jpg (principal), SKU_2.jpg, SKU_3.jpg…',
  'Escribe: Marca',
  'Nombre de la marca (ej. Sierra PCP)',
  'Solo en variable y variation: Calibre, Color o Diámetro',
  'En variable: todas las opciones separadas por coma (.22, .25). En cada variation: solo la suya (.22)',
];

const EXAMPLES = [
  [
    'simple',
    'EJEMPLO-RIFLE',
    'Rifle PCP de ejemplo (borra esta fila)',
    '',
    '1',
    'Rifle PCP con culata de madera.',
    '<p><strong>Rifle PCP de ejemplo</strong>: rifle de aire precomprimido.</p><h3>Características</h3><ul><li>Calibre: .22</li><li>Cañón: 450 mm</li></ul>',
    '6',
    '9800.00',
    'Rifles PCP, Marcas > Sierra PCP',
    '',
    'Marca',
    'Sierra PCP',
    '',
    '',
  ],
  [
    'variable',
    'EJEMPLO-PELLETS',
    'Pellets de ejemplo – lata 250 (borra esta fila)',
    '',
    '1',
    'Balines para rifle de aire comprimido.',
    'Lata con 250 piezas. Disponible en .22 y .25.',
    '',
    '',
    'Munición > Pellets, Marcas > Cóndor Ammo',
    '',
    'Marca',
    'Cóndor Ammo',
    'Calibre',
    '.22, .25',
  ],
  ['variation', 'EJEMPLO-PELLETS-22', 'Pellets de ejemplo – .22', 'EJEMPLO-PELLETS', '1', '', '', '40', '180.00', '', '', '', '', 'Calibre', '.22'],
  ['variation', 'EJEMPLO-PELLETS-25', 'Pellets de ejemplo – .25', 'EJEMPLO-PELLETS', '1', '', '', '25', '210.00', '', '', '', '', 'Calibre', '.25'],
];

export const templateCsv = () => toCsv([HEADER, HELP, ...EXAMPLES]);

export const isHelpOrExample = (type: string, sku: string, parent = '') =>
  type.trim().toUpperCase().startsWith(HELP_TYPE) || [sku, parent].some((s) => s.trim().toUpperCase().startsWith(EXAMPLE_PREFIX));

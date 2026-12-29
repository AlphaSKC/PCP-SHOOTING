/**
 * Políticas de privacidad (texto del cliente, tomado de pcpshooting.com/politicas-y-privacidad/ el
 * 22 dic 2026). Ajustes: numeración corrida (el original saltaba del 5 al 8), se quitaron envíos y
 * mensajería (la tienda nueva es solo recolección en el club) y se agregaron reservas, fecha de
 * nacimiento y carta responsiva de menores, que el sitio nuevo sí pide.
 * Pendiente del cliente: razón social, domicilio y plazos de conservación (ver ROADMAP).
 * Página pública: /privacidad (`club.privacyHref`).
 */
import type { LegalPart } from '@/features/legal/LegalPage';

export const PRIVACY_UPDATED = '22 de diciembre de 2026';

export const PRIVACY_INTRO =
  'En PCP Shooting valoramos la confianza de nuestros clientes y visitantes. Nos comprometemos a proteger la información personal que nos compartes y a usarla solo para ofrecerte una mejor experiencia de compra, servicio y atención. Al usar este sitio aceptas las prácticas descritas en estas políticas.';

export const PRIVACY: LegalPart[] = [
  {
    id: 'politicas',
    title: 'Políticas de privacidad',
    sections: [
      {
        id: 'responsable',
        title: 'Responsable del tratamiento de los datos',
        intro:
          'PCP Shooting es responsable del tratamiento y la protección de los datos personales que nos proporcionas a través de este sitio. Si tienes dudas sobre estas políticas, escríbenos por los canales oficiales que aparecen al final de esta página.',
      },
      {
        id: 'informacion',
        title: 'Información que recopilamos',
        intro: 'Recopilamos datos cuando:',
        items: [
          'Creas una cuenta en el sitio.',
          'Reservas una línea de tiro o te inscribes a un evento.',
          'Compras en la tienda o pides alimentos y bebidas.',
          'Contratas o renuevas una membresía.',
          'Solicitas una cotización o nos escribes por el formulario de contacto.',
          'Participas en promociones o dinámicas.',
        ],
        outro:
          'Los datos pueden incluir: nombre completo, correo electrónico, teléfono, fecha de nacimiento, datos de facturación, ciudad o estado, los datos de los participantes de tus reservas (incluidos menores de edad a tu cargo), la información de la carta responsiva que firma el tutor de un menor y la información necesaria para procesar tus pedidos. Nunca guardamos los datos de tu tarjeta: los pagos se procesan en plataformas de pago seguras.',
      },
      {
        id: 'uso',
        title: '¿Para qué utilizamos tu información?',
        items: [
          'Procesar y dar seguimiento a tus reservas, pedidos e inscripciones.',
          'Confirmar tu llegada al club y validar la carta responsiva de los menores.',
          'Responder tus solicitudes de información y darte atención al cliente.',
          'Enviarte promociones, solo si nos lo autorizas.',
          'Mejorar nuestros productos y servicios.',
          'Analizar el funcionamiento del sitio.',
        ],
      },
      {
        id: 'cookies',
        title: 'Cookies',
        intro: 'Usamos cookies y almacenamiento del navegador para:',
        items: [
          'Recordar tus preferencias y mantener tu sesión.',
          'Guardar tu carrito.',
          'Mejorar la navegación.',
          'Analizar estadísticas de uso.',
          'Recordar el idioma que eliges. Si cambias el sitio a inglés, la traducción automática la hace Google Translate: el texto de la página se envía a Google para traducirlo. En español no se usa.',
        ],
        outro: 'Puedes bloquearlas desde tu navegador, aunque algunas funciones del sitio podrían no funcionar correctamente.',
      },
      {
        id: 'compartir',
        title: 'Compartición de información',
        highlight: 'PCP Shooting no vende, renta ni comercializa tus datos personales.',
        intro: 'Solo compartimos información cuando es necesario con:',
        items: [
          'Plataformas de procesamiento de pagos.',
          'Proveedores tecnológicos que operan el sitio.',
          'Autoridades, cuando exista una obligación legal.',
        ],
        outro: 'Estos proveedores solo acceden a la información indispensable para prestar su servicio.',
      },
      {
        id: 'derechos',
        title: 'Derechos del usuario',
        intro: 'Como titular de tus datos, en cualquier momento puedes solicitar:',
        items: [
          'El acceso a tu información.',
          'La corrección de datos incorrectos.',
          'La eliminación de tus datos, cuando proceda.',
          'La oposición al uso de tus datos para ciertos fines, como las promociones.',
        ],
        outro: 'Para ejercer estos derechos, contáctanos por los canales oficiales que aparecen al final de esta página.',
      },
      {
        id: 'cambios',
        title: 'Cambios a estas políticas',
        intro:
          'Podemos modificar estas políticas para mejorar nuestros servicios o cumplir con cambios legales. Cualquier actualización se publicará en esta misma página con la fecha de la última modificación.',
      },
      {
        id: 'contacto',
        title: 'Contacto',
        intro:
          'Si tienes preguntas sobre estas políticas o sobre el tratamiento de tus datos personales, escríbenos. Con gusto atenderemos cualquier solicitud relacionada con tu privacidad.',
      },
    ],
  },
];

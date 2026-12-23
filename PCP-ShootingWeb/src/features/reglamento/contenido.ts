/**
 * Reglamento del campo de tiro y uso de rifles PCP (texto del cliente, tomado de
 * pcpshooting.com/reglamento-campo-de-tiro-y-uso-de-armas/ el 22 dic 2026; se corrigieron
 * ortografía y frases duplicadas). Para cambiarlo basta editar este archivo.
 * Página pública: /reglamento (`club.rulesHref`).
 */

import type { LegalPart } from '@/features/legal/LegalPage';

export const RULES_UPDATED = '22 de diciembre de 2026';

export const RULES: LegalPart[] = [
  {
    id: 'campo',
    eyebrow: 'Parte 1',
    title: 'Reglamento del campo',
    sections: [
      {
        id: 'objetivo',
        title: 'Objetivo',
        intro:
          'Promover la práctica segura, responsable y respetuosa del tiro con aire comprimido, el cuidado de las instalaciones y una sana convivencia deportiva entre todos los usuarios del club.',
      },
      {
        id: 'acceso',
        title: 'Acceso al campo',
        items: [
          'El acceso es únicamente dentro de los horarios establecidos por el club.',
          'Todo usuario debe registrarse antes de utilizar las instalaciones.',
          'Los visitantes deben ingresar acompañados de un socio autorizado cuando así se requiera.',
          'Cada usuario es responsable de las personas que invita.',
        ],
      },
      {
        id: 'instalaciones',
        title: 'Uso de las instalaciones',
        intro: 'Todos los usuarios deben:',
        items: [
          'Mantener limpias las áreas comunes.',
          'Depositar la basura en los lugares destinados para ello.',
          'Cuidar blancos, taludes y mobiliario.',
          'Reportar cualquier daño en las instalaciones.',
          'Respetar las áreas restringidas.',
        ],
        forbidden: [
          'Dañar intencionalmente las instalaciones.',
          'Modificar o alterar las instalaciones.',
          'Consumir bebidas alcohólicas o sustancias que afecten los reflejos durante la práctica.',
          'Realizar conductas que pongan en riesgo a otras personas.',
          'Presentarse en las instalaciones bajo el efecto del alcohol o de dichas sustancias.',
        ],
      },
      {
        id: 'seguridad',
        title: 'Seguridad en el campo',
        highlight: 'La seguridad es responsabilidad de cada participante.',
        items: [
          'Mantén siempre la boca del cañón apuntando en una dirección segura.',
          'Nunca apuntes un rifle hacia una persona, aunque creas que está descargado.',
          'Mantén el dedo fuera del gatillo hasta el momento de disparar.',
          'Dispara únicamente a los blancos autorizados.',
          'Antes de ir a los blancos, confirma que todos los rifles estén descargados y en condición segura.',
        ],
      },
      {
        id: 'practica',
        title: 'Durante la práctica',
        forbidden: [
          'Correr en el área de tiro.',
          'Distraer a los tiradores.',
          'Manipular un rifle mientras haya personas frente a la línea de tiro.',
          'Disparar fuera de las zonas designadas.',
          'Dejar un rifle cargado o presurizado sin supervisión.',
          'Usar el teléfono celular durante la práctica.',
          'Acudir al campo bajo el efecto del alcohol.',
          'El fuego cruzado.',
        ],
      },
      {
        id: 'menores',
        title: 'Menores de edad',
        intro: 'Los menores son bienvenidos siempre que la práctica sea responsable.',
        items: [
          'Deben estar acompañados en todo momento por su padre, madre, tutor o un adulto responsable autorizado.',
          'El adulto responsable responde por el comportamiento del menor y por el manejo seguro del equipo.',
          'Ningún menor puede usar un rifle sin la supervisión directa del adulto responsable.',
          'Antes de su actividad, su tutor debe firmar la carta responsiva de participación de menores.',
        ],
      },
      {
        id: 'convivencia',
        title: 'Convivencia',
        intro: 'Fomentamos el respeto, el compañerismo, la honestidad, el juego limpio y el apoyo a los nuevos integrantes.',
        forbidden: ['Agresiones verbales o físicas.', 'Conductas intimidatorias.', 'Discriminación.', 'Actitudes antideportivas.'],
      },
      {
        id: 'equipo',
        title: 'Cuidado del equipo',
        items: [
          'Cada usuario es responsable de su rifle, accesorios, municiones y pertenencias.',
          'El club no se hace responsable por pérdida, robo o daño ocasionado por descuido del propietario.',
        ],
      },
      {
        id: 'incumplimiento',
        title: 'Incumplimiento',
        intro: 'No respetar este reglamento puede tener como consecuencia:',
        items: ['Un llamado de atención.', 'La suspensión temporal del uso de las instalaciones.'],
      },
    ],
  },
  {
    id: 'rifles',
    eyebrow: 'Parte 2',
    title: 'Uso seguro de rifles PCP',
    sections: [
      {
        id: 'principios',
        title: 'Principios de seguridad',
        items: [
          'Trata todo rifle como si estuviera cargado.',
          'Nunca apuntes a una persona.',
          'Mantén el dedo fuera del gatillo hasta identificar el blanco.',
          'Dispara solo hacia un blanco seguro y con un respaldo adecuado.',
        ],
      },
      {
        id: 'transporte',
        title: 'Transporte',
        items: ['Transporta el rifle descargado y sin cargador colocado, dentro de su funda o estuche, al entrar y al salir del club.'],
      },
      {
        id: 'antes',
        title: 'Antes de utilizar el rifle',
        intro: 'Revisa:',
        items: [
          'El estado general del rifle.',
          'La presión del tanque.',
          'El funcionamiento del seguro (si aplica).',
          'El estado del cañón y que no tenga obstrucciones.',
        ],
      },
      {
        id: 'uso',
        title: 'Durante el uso',
        forbidden: [
          'Manipular el rifle fuera de las áreas de tiro.',
          'Apuntar a personas o a zonas no autorizadas.',
          'Disparar sin un blanco identificado.',
          'Prestar el rifle a personas sin experiencia sin la supervisión adecuada.',
          'Manipular el rifle cuando haya personas frente a la línea de tiro.',
        ],
      },
      {
        id: 'final',
        title: 'Al terminar la práctica',
        items: [
          'Retira el cargador.',
          'Confirma visualmente que no quede ningún proyectil en la recámara.',
          'Guarda el rifle descargado.',
          'Transpórtalo dentro de su funda.',
        ],
      },
      {
        id: 'aire',
        title: 'Llenado de aire',
        items: [
          'Usa solo equipo de llenado compatible y en buen estado.',
          'No excedas la presión máxima recomendada por el fabricante.',
          'Revisa mangueras y conexiones antes de cada llenado.',
          'No uses tanques con daños visibles.',
        ],
      },
      {
        id: 'mantenimiento',
        title: 'Mantenimiento',
        items: [
          'Todo mantenimiento se hace con el rifle descargado.',
          'No desarmes componentes presurizados mientras el sistema conserve presión.',
        ],
      },
      {
        id: 'responsabilidad',
        title: 'Responsabilidad del usuario',
        items: [
          'Usar el equipo correctamente.',
          'Mantener el rifle en condiciones seguras.',
          'Revisar los accesorios antes de cada sesión.',
          'Actuar con criterio en todo momento.',
        ],
      },
    ],
  },
];

export const RULES_WARNING = 'El incumplimiento de cualquiera de estas reglas será causa de retiro de las instalaciones.';
export const RULES_SLOGAN = 'Tu seguridad es la de todos · Respeta las reglas, disfruta el tiro';
export const RULES_LEGAL =
  'PCP Shooting cumple con la Ley Federal de Armas de Fuego y Explosivos. La actividad se limita a rifles de aire comprimido (PCP) de uso deportivo y recreativo, con una energía máxima de 140 joules.';

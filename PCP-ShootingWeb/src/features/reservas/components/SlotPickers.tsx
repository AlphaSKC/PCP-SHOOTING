import { useMemo } from 'react';
import { localeOf, tr, useLang } from '@/features/idioma/useLang';
import { cx } from '@/lib/format';
import type { DayAvailability, TimeSlot } from '../types';
import styles from './SlotPickers.module.css';

/** Fechas en el idioma elegido (en inglés: «Tue · Dec 29»). Van con translate="no": Google las traduce largas o mal. */
function useDayFormats() {
  const lang = useLang();
  return useMemo(() => {
    const loc = localeOf(lang);
    return {
      lang,
      dow: new Intl.DateTimeFormat(loc, { weekday: 'short', timeZone: 'UTC' }),
      dayMonth: new Intl.DateTimeFormat(loc, { day: 'numeric', month: 'short', timeZone: 'UTC' }),
      fullDay: new Intl.DateTimeFormat(loc, { weekday: 'long', day: 'numeric', month: 'long', timeZone: 'UTC' }),
    };
  }, [lang]);
}

const clean = (s: string) => s.replace('.', '');

/** Selector de día (MAR · 5 ene). En celular se desliza horizontalmente. */
export function DayPicker({
  days,
  value,
  onChange,
}: {
  days: DayAvailability[];
  value: string | null;
  onChange: (date: string) => void;
}) {
  const { lang, dow, dayMonth, fullDay } = useDayFormats();
  return (
    <div role="radiogroup" aria-label={lang === 'en' ? 'Day' : 'Día'} className={cx(styles.days, 'notranslate')} translate="no">
      {days.map((d) => {
        const date = new Date(d.date);
        const selected = d.date === value;
        const allFull = d.slots.every((s) => s.full);
        return (
          <button
            key={d.date}
            type="button"
            role="radio"
            aria-checked={selected}
            aria-label={`${fullDay.format(date)}${allFull ? (lang === 'en' ? ', no times available' : ', sin horarios disponibles') : ''}`}
            disabled={allFull}
            className={cx(styles.day, selected && styles.daySelected)}
            onClick={() => onChange(d.date)}
          >
            <span className={styles.dow}>{clean(dow.format(date))}</span>
            <span className={styles.date}>{clean(dayMonth.format(date))}</span>
          </button>
        );
      })}
    </div>
  );
}

/** Selector de hora; los no disponibles se muestran deshabilitados con su motivo ("13:00 · Lleno"). */
export function TimePicker({
  slots,
  value,
  onChange,
}: {
  slots: TimeSlot[];
  value: string | null;
  onChange: (time: string) => void;
}) {
  const lang = useLang();
  return (
    <div role="radiogroup" aria-label={lang === 'en' ? 'Time' : 'Hora'} className={cx(styles.times, 'notranslate')} translate="no">
      {slots.map((s) => {
        const selected = s.time === value;
        return (
          <button
            key={s.time}
            type="button"
            role="radio"
            aria-checked={selected}
            disabled={s.full}
            aria-label={s.full ? `${s.time}, ${tr(s.label ?? 'Lleno', lang).toLowerCase()}` : s.time}
            className={cx(styles.time, selected && styles.timeSelected, s.full && styles.timeFull)}
            onClick={() => onChange(s.time)}
          >
            {s.time}
            {s.full && <span className={styles.fullLabel}> · {tr(s.label ?? 'Lleno', lang)}</span>}
          </button>
        );
      })}
    </div>
  );
}

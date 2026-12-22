import { conUnita } from './formati'
import type { RigaMagazzino } from './tipi'

/** Arrotondata ai millesimi: per JavaScript 14,4 - 12 fa 2,4000000000000004, e un ordine da 2,4 non basterebbe. */
export const libera = (r: RigaMagazzino) => Math.round((r.giacenza - r.impegnata) * 1000) / 1000

/** Mancherebbe anche contando tutto quello che è in arrivo. */
export const scoperta = (r: RigaMagazzino) => libera(r) + r.inArrivo < 0

/**
 * Una frase solo quando le commesse chiedono più di quello che c'è. Dice se è ordinato, non se arriva in
 * tempo: per quello servono le date, e le guarda il semaforo.
 */
export function avvisoScorta(r: RigaMagazzino): string {
  const manca = -libera(r)
  if (manca <= 0) return ''
  const inizio = `${manca === 1 ? 'Manca' : 'Mancano'} ${conUnita(manca, r.unita)}`
  if (r.inArrivo >= manca) return `${inizio}, c’è già un ordine`
  if (r.inArrivo > 0) return `${inizio}, gli ordini coprono solo ${conUnita(r.inArrivo, r.unita)}`
  return `${inizio} e non c’è nessun ordine`
}

/** Cerca tutte le parole scritte, in qualsiasi ordine, nel codice o nella descrizione. */
export function cerca(righe: RigaMagazzino[], testo: string): RigaMagazzino[] {
  const parole = testo.toLowerCase().split(/\s+/).filter(Boolean)
  return righe.filter((r) => {
    const dove = `${r.articolo} ${r.descrizione}`.toLowerCase()
    return parole.every((parola) => dove.includes(parola))
  })
}

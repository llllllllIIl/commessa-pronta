const MS_AL_GIORNO = 24 * 60 * 60 * 1000

/**
 * new Date('2026-12-21') sarebbe mezzanotte UTC, cioè un altro giorno in certi
 * fusi orari. Qui la data è sempre quella del calendario locale.
 */
export function leggiData(testo: string): Date {
  const [anno, mese, giorno] = testo.split('-').map(Number)
  return new Date(anno, mese - 1, giorno)
}

export function scriviData(data: Date): string {
  const mese = String(data.getMonth() + 1).padStart(2, '0')
  const giorno = String(data.getDate()).padStart(2, '0')
  return `${data.getFullYear()}-${mese}-${giorno}`
}

export function aggiungiGiorni(data: Date, giorni: number): Date {
  return new Date(data.getFullYear(), data.getMonth(), data.getDate() + giorni)
}

/** Giorni di calendario tra due date. L'arrotondamento serve quando cambia l'ora legale. */
export function giorniTra(da: Date, a: Date): number {
  return Math.round((a.getTime() - da.getTime()) / MS_AL_GIORNO)
}

export function oggi(): Date {
  return aggiungiGiorni(new Date(), 0)
}

const formatoBreve = new Intl.DateTimeFormat('it-IT', { day: 'numeric', month: 'short' })
const formatoConGiorno = new Intl.DateTimeFormat('it-IT', { weekday: 'short', day: 'numeric', month: 'short' })

export const dataBreve = (testo: string) => formatoBreve.format(leggiData(testo))
export const dataConGiorno = (testo: string) => formatoConGiorno.format(leggiData(testo))

export function tra(giorni: number): string {
  if (giorni === 0) return 'oggi'
  if (giorni === 1) return 'domani'
  if (giorni === -1) return 'ieri'
  return giorni > 0 ? `tra ${giorni} giorni` : `${-giorni} giorni fa`
}

const formatoNumero = new Intl.NumberFormat('it-IT', { maximumFractionDigits: 3, useGrouping: 'always' })

export const numero = (valore: number) => formatoNumero.format(valore)
export const conUnita = (valore: number, unita: string) => `${numero(valore)} ${unita}`

/**
 * Legge una quantità scritta a mano: "12", "12,5" oppure "12.5".
 * "1.250" è ambiguo (milleduecentocinquanta o uno virgola venticinque?):
 * si rifiuta, perché un errore qui falserebbe il magazzino di mille volte.
 */
export function leggiQuantita(testo: string): number | null {
  const pulito = testo.trim()
  if (!/^\d+([.,]\d{1,3})?$/.test(pulito)) return null
  if (/^\d{1,3}\.\d{3}$/.test(pulito)) return null
  const valore = Number(pulito.replace(',', '.'))
  return valore > 0 ? valore : null
}

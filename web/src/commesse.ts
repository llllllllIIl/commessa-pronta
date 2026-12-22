import { aggiungiGiorni, giorniTra, leggiData } from './formati'
import type { Commessa, DettaglioCommessa, Motivo } from './tipi'

export const puoPartire = (c: Commessa) => c.stato === 'Aperta' && c.semaforo === 'Verde'

/** Il server manda un motivo per ogni articolo, anche per quelli già a posto. */
const mancanti = (c: Commessa) => c.motivi.filter((m) => m.manca > 0)

/** Il tratto di calendario disegnato accanto all'elenco, uguale per tutte le righe. */
export interface Asse {
  inizio: Date
  giorni: number
}

export function calcolaAsse(commesse: Commessa[], oggi: Date): Asse {
  const date = commesse.flatMap((c) => [c.consegna, ...mancanti(c).map((m) => m.arrivo)])
  const istanti = date.filter((d) => d !== null).map((d) => leggiData(d).getTime())
  const inizio = new Date(Math.min(oggi.getTime(), ...istanti))
  const fine = new Date(Math.max(oggi.getTime(), ...istanti))
  // Un giorno di margine a destra, e almeno una settimana per non dividere per zero.
  return { inizio, giorni: Math.max(7, giorniTra(inizio, fine) + 1) }
}

/** Posizione di una data sull'asse, in percentuale. */
export function posizione(data: Date, asse: Asse): number {
  return (giorniTra(asse.inizio, data) / asse.giorni) * 100
}

/** I lunedì da segnare in testa all'asse: al massimo sei, altrimenti le date si toccano. */
export function lunedi(asse: Asse): Date[] {
  const passo = Math.ceil(asse.giorni / 7 / 6) * 7
  const primo = (8 - asse.inizio.getDay()) % 7
  const date: Date[] = []
  for (let g = primo; g < asse.giorni; g += passo) date.push(aggiungiGiorni(asse.inizio, g))
  return date
}

export interface Quota {
  /** Giorni da oggi alla consegna: negativi se la consegna è passata. */
  giorni: number
  /** Quando arriva quello che manca, senza ripetere la stessa data. */
  arrivi: { data: Date; tardi: boolean }[]
  /** Perché la commessa non parte, in poche parole. Vuoto se non manca nulla. */
  nota: string
}

export function calcolaQuota(commessa: Commessa, oggi: Date): Quota {
  const consegna = leggiData(commessa.consegna)
  const motivi = mancanti(commessa)
  const date = motivi.map((m) => m.arrivo).filter((d) => d !== null)
  const arrivi = [...new Set(date)].sort().map((d) => ({
    data: leggiData(d),
    tardi: d > commessa.consegna,
  }))

  const senzaArrivo = motivi.length - date.length
  const ultimo = arrivi.at(-1)
  // Forse il materiale è già qui: è la prima cosa da guardare, prima di telefonare al fornitore.
  const ferma = motivi.find((m) => m.arrivo === null && m.bolla)?.bolla
  let nota = ''
  if (ferma) nota = `forse è arrivato: bolla ${ferma.numero}`
  else if (senzaArrivo === 1) nota = '1 articolo senza arrivo utile'
  else if (senzaArrivo > 1) nota = `${senzaArrivo} articoli senza arrivo utile`
  else if (ultimo?.tardi) nota = `il materiale arriva ${giorniTra(consegna, ultimo.data)} gg dopo la consegna`

  return { giorni: giorniTra(oggi, consegna), arrivi, nota }
}

export interface RigaMateriale {
  articolo: string
  descrizione: string
  unita: string
  serve: number
  pronta: number
  manca: number
  arrivo: string | null
  /** Quello che manca arriva entro la consegna. */
  inTempo: boolean
  testo: string
  bolla: Motivo['bolla']
}

/** Unisce i fabbisogni della commessa con i motivi del semaforo, articolo per articolo. */
export function righeMateriale(commessa: DettaglioCommessa): RigaMateriale[] {
  return commessa.fabbisogni.map((f) => {
    const motivo = commessa.motivi.find((m) => m.articolo === f.articolo)
    const arrivo = motivo?.arrivo ?? null
    return {
      articolo: f.articolo,
      descrizione: f.descrizione,
      unita: f.unita,
      serve: f.quantita,
      pronta: f.prelevata + f.assegnata,
      manca: motivo?.manca ?? 0,
      arrivo,
      inTempo: arrivo !== null && arrivo <= commessa.consegna,
      testo: motivo?.testo ?? '',
      bolla: motivo?.bolla ?? null,
    }
  })
}

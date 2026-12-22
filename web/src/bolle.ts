import { leggiQuantita, scriviData } from './formati'
import type { Azione, NuovaBolla, TipoEccezione } from './tipi'

/** Valore della tendina quando la bolla non riporta l'ordine: diverso da "non ho ancora scelto". */
export const SENZA_ORDINE = 'senza-ordine'

/** La bolla mentre la si scrive: tutto testo, come nelle caselle. */
export interface Bozza {
  numero: string
  fornitore: string
  data: string
  numeroOrdine: string
  righe: RigaBozza[]
}

export interface RigaBozza {
  codiceFornitore: string
  descrizione: string
  quantita: string
}

export const rigaVuota = (): RigaBozza => ({ codiceFornitore: '', descrizione: '', quantita: '' })

export const bozzaVuota = (oggi: Date): Bozza => ({
  numero: '',
  fornitore: '',
  data: scriviData(oggi),
  numeroOrdine: '',
  righe: [rigaVuota()],
})

/** Chiave = casella (per le righe "codice-0", "quantita-0"), valore = cosa correggere. */
export type Errori = Record<string, string>

const eVuota = (r: RigaBozza) => !r.codiceFornitore.trim() && !r.descrizione.trim() && !r.quantita.trim()

export function controllaBozza(bozza: Bozza, oggi: Date): Errori {
  const errori: Errori = {}
  if (!bozza.fornitore) errori.fornitore = 'Scegli il fornitore.'
  if (!bozza.numeroOrdine) errori.numeroOrdine = 'Scegli l’ordine, oppure indica che sulla bolla non c’è.'
  if (!bozza.numero.trim()) errori.numero = 'Scrivi il numero della bolla.'
  if (!bozza.data) errori.data = 'Scrivi la data della bolla.'
  else if (bozza.data > scriviData(oggi)) errori.data = 'La data è nel futuro: ricontrolla la bolla.'

  if (bozza.righe.every(eVuota)) errori['codice-0'] = 'Scrivi almeno una riga.'
  bozza.righe.forEach((riga, i) => {
    if (eVuota(riga)) return
    if (!riga.codiceFornitore.trim()) errori[`codice-${i}`] = 'Manca il codice del fornitore.'
    if (leggiQuantita(riga.quantita) === null)
      errori[`quantita-${i}`] = 'Scrivi un numero sopra lo zero, senza punti: 1250 oppure 12,5. Al massimo tre decimali.'
  })
  return errori
}

/** Da chiamare solo dopo controllaBozza. Le righe lasciate vuote non partono. */
export function daInviare(bozza: Bozza): NuovaBolla {
  return {
    numero: bozza.numero.trim(),
    fornitore: bozza.fornitore,
    data: bozza.data,
    numeroOrdine: bozza.numeroOrdine === SENZA_ORDINE ? '' : bozza.numeroOrdine,
    righe: bozza.righe
      .filter((riga) => !eVuota(riga))
      .map((riga) => ({
        codiceFornitore: riga.codiceFornitore.trim(),
        descrizione: riga.descrizione.trim(),
        quantita: leggiQuantita(riga.quantita)!,
      })),
  }
}

export const titoloEccezione: Record<TipoEccezione, string> = {
  ArticoloSconosciuto: 'Codice mai visto',
  NonOrdinato: 'Non è nell’ordine',
  QuantitaSuperiore: 'Più di quanto ordinato',
}

export interface Scelta {
  azione: Azione
  titolo: string
  effetto: string
}

const scarta: Scelta = {
  azione: 'Scarta',
  titolo: 'Scarta la riga',
  effetto: 'Il materiale non entra in magazzino: va reso o chiarito con il fornitore.',
}

/** Le strade possibili per ogni problema. Un codice sconosciuto non si può accettare: non si sa cosa sia. */
export function scelte(tipo: TipoEccezione): Scelta[] {
  const associa: Scelta = {
    azione: 'Associa',
    titolo: 'È un nostro articolo',
    effetto: 'Indica quale: la riga viene riscontrata di nuovo con quell’articolo.',
  }
  if (tipo === 'ArticoloSconosciuto') return [associa, scarta]
  if (tipo === 'NonOrdinato')
    return [
      { azione: 'Accetta', titolo: 'Tieni il materiale', effetto: 'Entra in magazzino anche se non era ordinato.' },
      { ...associa, titolo: 'È un altro articolo' },
      scarta,
    ]
  return [
    { azione: 'Accetta', titolo: 'Tieni tutto', effetto: 'Entra in magazzino tutta la quantità scritta sulla bolla.' },
    scarta,
  ]
}

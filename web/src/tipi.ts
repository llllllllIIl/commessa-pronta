// Le risposte del server, come scritte nel contratto delle API.
// Le date sono testo nel formato AAAA-MM-GG.

export type ColoreSemaforo = 'Verde' | 'Giallo' | 'Rosso'

/** Uno per ogni articolo della commessa, anche quando non manca niente (manca = 0). */
export interface Motivo {
  articolo: string
  descrizione: string
  manca: number
  unita: string
  arrivo: string | null
  testo: string
  /** Una bolla da controllare che forse porta già questo articolo. */
  bolla: { id: number; numero: string } | null
}

export interface Commessa {
  id: number
  numero: string
  cliente: string
  descrizione: string
  consegna: string
  stato: 'Aperta' | 'InLavorazione' | 'Chiusa'
  /** Il semaforo riguarda solo le commesse aperte. */
  semaforo: ColoreSemaforo | null
  motivi: Motivo[]
}

export interface Fabbisogno {
  articolo: string
  descrizione: string
  unita: string
  quantita: number
  prelevata: number
  assegnata: number
}

export interface DettaglioCommessa extends Commessa {
  fabbisogni: Fabbisogno[]
}

export interface RigaOrdine {
  articolo: string
  descrizione: string
  unita: string
  quantita: number
  ricevuta: number
  consegnaPrevista: string
  inRitardo: boolean
}

export interface Ordine {
  numero: string
  fornitore: string
  data: string
  righe: RigaOrdine[]
}

export type StatoBolla = 'DaControllare' | 'Registrata'
export type TipoEccezione = 'ArticoloSconosciuto' | 'NonOrdinato' | 'QuantitaSuperiore'
export type Azione = 'Accetta' | 'Scarta' | 'Associa'

export interface Bolla {
  id: number
  numero: string
  fornitore: string
  data: string
  /** Vuoto se sulla bolla non c'era. */
  numeroOrdine: string
  stato: StatoBolla
  /** Quante righe ha la bolla. */
  righe: number
  eccezioniAperte: number
}

export interface Eccezione {
  id: number
  tipo: TipoEccezione
  dettaglio: string
  risolta: boolean
  /** Nulla se l'eccezione si è chiusa da sola, risolvendo un'altra riga della stessa bolla. */
  risoluzione: string | null
}

export interface RigaBolla {
  id: number
  codiceFornitore: string
  descrizione: string
  quantita: number
  articolo: string | null
  unita: string | null
  eccezioni: Eccezione[]
}

export interface DettaglioBolla extends Omit<Bolla, 'righe' | 'eccezioniAperte'> {
  righe: RigaBolla[]
}

export interface NuovaBolla {
  numero: string
  fornitore: string
  data: string
  numeroOrdine: string
  righe: { codiceFornitore: string; descrizione: string; quantita: number }[]
}

export interface BollaCreata {
  id: number
  stato: StatoBolla
  eccezioni: Pick<Eccezione, 'id' | 'tipo' | 'dettaglio'>[]
}

export interface Risoluzione {
  azione: Azione
  articolo?: string
  ricordaCodice?: boolean
}

export interface RigaMagazzino {
  articolo: string
  descrizione: string
  unita: string
  giacenza: number
  impegnata: number
  inArrivo: number
}

export interface Articolo {
  codice: string
  descrizione: string
  unita: string
}

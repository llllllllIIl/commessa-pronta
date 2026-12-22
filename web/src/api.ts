import { useEffect, useState } from 'react'

export class ErroreApi extends Error {
  readonly stato: number

  constructor(messaggio: string, stato: number) {
    super(messaggio)
    this.stato = stato
  }
}

const SERVER_FERMO =
  'Il server non risponde. Controlla la rete e che Commessa Pronta sia acceso sul PC dell’ufficio, poi riprova.'

/** Trova la frase da mostrare in una risposta di errore (formato Problem Details). */
export function messaggioErrore(corpo: string, stato: number): string {
  try {
    const problema = JSON.parse(corpo)
    if (problema.errors) return Object.values(problema.errors).flat().join(' ')
    if (problema.detail) return problema.detail
    if (problema.title) return problema.title
  } catch {
    // Il corpo non è JSON: succede quando a rispondere è il proxy e non il server.
  }
  if (stato === 404) return 'Questa pagina non esiste più. Torna all’elenco e scegli di nuovo.'
  if (stato >= 500) return SERVER_FERMO
  return `Richiesta rifiutata dal server (codice ${stato}). Ricarica la pagina e riprova.`
}

export async function chiama<T>(metodo: 'GET' | 'POST', percorso: string, corpo?: unknown): Promise<T> {
  let risposta: Response
  let testo: string
  try {
    risposta = await fetch('/api' + percorso, {
      method: metodo,
      headers: corpo ? { 'Content-Type': 'application/json' } : undefined,
      body: corpo ? JSON.stringify(corpo) : undefined,
    })
    testo = await risposta.text()
  } catch {
    throw new ErroreApi(SERVER_FERMO, 0)
  }
  if (!risposta.ok) throw new ErroreApi(messaggioErrore(testo, risposta.status), risposta.status)
  // Le risposte 204 non hanno corpo.
  return (testo ? JSON.parse(testo) : undefined) as T
}

export interface Richiesta<T> {
  dati?: T
  errore?: string
  ricarica: () => void
}

/**
 * Legge un indirizzo dell'API e, se richiesto, lo rilegge ogni tot secondi.
 * Se una rilettura fallisce i dati precedenti restano: meglio dati vecchi con
 * un avviso che uno schermo vuoto in reparto.
 */
export function useDati<T>(percorso: string, ogniSecondi?: number): Richiesta<T> {
  const [dati, setDati] = useState<T>()
  const [errore, setErrore] = useState<string>()
  const [giro, setGiro] = useState(0)

  useEffect(() => {
    // Se intanto la schermata è cambiata, la risposta arrivata tardi va ignorata.
    let superata = false
    chiama<T>('GET', percorso).then(
      (nuovi) => {
        if (superata) return
        setDati(nuovi)
        setErrore(undefined)
      },
      (problema: Error) => {
        if (!superata) setErrore(problema.message)
      },
    )
    return () => {
      superata = true
    }
  }, [percorso, giro])

  useEffect(() => {
    if (!ogniSecondi) return
    const timer = setInterval(() => setGiro((n) => n + 1), ogniSecondi * 1000)
    return () => clearInterval(timer)
  }, [ogniSecondi])

  function ricarica() {
    setErrore(undefined)
    setGiro((n) => n + 1)
  }

  return { dati, errore, ricarica }
}

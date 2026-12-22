import type { ReactNode } from 'react'
import type { Richiesta } from '../api'

interface AvvisoProps {
  tipo: 'errore' | 'attenzione' | 'fatto' | 'vuoto'
  children: ReactNode
}

/** Un messaggio a tutta larghezza. Gli errori vengono letti subito da chi usa un lettore di schermo. */
export function Avviso({ tipo, children }: AvvisoProps) {
  return (
    <div className={`avviso ${tipo}`} role={tipo === 'errore' ? 'alert' : 'status'}>
      {children}
    </div>
  )
}

interface AttesaProps<T> {
  richiesta: Richiesta<T>
  /** Completa la frase "Carico ...". */
  cosa: string
  children: (dati: T) => ReactNode
}

/** Mostra caricamento, errore oppure i dati: ogni schermata passa da qui. */
export function Attesa<T>({ richiesta, cosa, children }: AttesaProps<T>) {
  const { dati, errore, ricarica } = richiesta

  const guasto = errore && (
    <Avviso tipo="errore">
      <p>
        {dati !== undefined && 'I dati qui sotto non sono aggiornati. '}
        {errore}
      </p>
      <button type="button" onClick={ricarica}>
        Riprova
      </button>
    </Avviso>
  )

  if (dati !== undefined)
    return (
      <>
        {guasto}
        {children(dati)}
      </>
    )
  return (
    guasto || (
      <p className="caricamento" role="status">
        Carico {cosa}…
      </p>
    )
  )
}

import type { ReactNode } from 'react'

interface CampoProps {
  id: string
  etichetta: string
  errore?: string
  children: ReactNode
}

/** Una casella come sulla bolla di carta: il nome in piccolo dentro il riquadro, sotto il valore. */
export function Campo({ id, etichetta, errore, children }: CampoProps) {
  return (
    <div className="campo">
      <label htmlFor={id}>{etichetta}</label>
      {children}
      {errore && (
        <span id={`${id}-errore`} className="errore">
          {errore}
        </span>
      )}
    </div>
  )
}

/** Gli attributi che legano la casella alla sua etichetta e al suo errore, anche per chi non vede lo schermo. */
export function legame(id: string, errore?: string) {
  return { id, 'aria-invalid': !!errore, 'aria-describedby': errore && `${id}-errore` }
}

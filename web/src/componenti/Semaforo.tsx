import type { ColoreSemaforo, Commessa } from '../tipi'

export const PAROLA: Record<ColoreSemaforo, string> = {
  Verde: 'Può partire',
  Giallo: 'In attesa',
  Rosso: 'Bloccata',
}

/** Cerchio, triangolo, quadrato: si distinguono anche senza vedere i colori. */
export function Forma({ colore }: { colore: ColoreSemaforo }) {
  return (
    <svg className="forma" viewBox="0 0 20 20" width="20" height="20" aria-hidden="true">
      {colore === 'Verde' && <circle cx="10" cy="10" r="8" />}
      {colore === 'Giallo' && <path d="M10 1.5 19 18H1z" />}
      {colore === 'Rosso' && <path d="M2.5 2.5h15v15h-15z" />}
    </svg>
  )
}

export function Semaforo({ commessa }: { commessa: Commessa }) {
  const { semaforo } = commessa
  if (!semaforo) return <span className="semaforo Nessuno">In lavorazione</span>
  return (
    <span className={`semaforo ${semaforo}`}>
      <Forma colore={semaforo} />
      {PAROLA[semaforo]}
    </span>
  )
}

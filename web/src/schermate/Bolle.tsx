import { useDati } from '../api'
import { Attesa, Avviso } from '../componenti/Attesa'
import { dataConGiorno } from '../formati'
import type { Bolla } from '../tipi'

const quante = (n: number, una: string, tante: string) => `${n} ${n === 1 ? una : tante}`

export function Bolle() {
  const richiesta = useDati<Bolla[]>('/bolle', 60)
  return (
    <>
      <div className="titolo">
        <h1>Bolle</h1>
        <a className="pulsante principale" href="#/bolle/nuova">
          Inserisci una bolla
        </a>
      </div>
      <Attesa richiesta={richiesta} cosa="le bolle">
        {(bolle) => {
          const daControllare = bolle.filter((b) => b.stato === 'DaControllare')
          const registrate = bolle.filter((b) => b.stato === 'Registrata')
          return (
            <>
              <h2>Da controllare</h2>
              {daControllare.length === 0 ? (
                <Avviso tipo="vuoto">
                  <p>Nessuna bolla da controllare. Quando arriva della merce, inserisci la sua bolla.</p>
                </Avviso>
              ) : (
                <ElencoBolle bolle={daControllare} />
              )}
              <h2>Registrate</h2>
              {registrate.length === 0 ? (
                <Avviso tipo="vuoto">
                  <p>Ancora nessuna bolla registrata.</p>
                </Avviso>
              ) : (
                <ElencoBolle bolle={registrate} />
              )}
            </>
          )
        }}
      </Attesa>
    </>
  )
}

function ElencoBolle({ bolle }: { bolle: Bolla[] }) {
  return (
    <ul className="bolle">
      {bolle.map((b) => (
        <li key={b.id}>
          <a href={`#/bolle/${b.id}`}>
            <strong className="numero">{b.numero}</strong>
            <span className="fornitore">{b.fornitore}</span>
            <span>{dataConGiorno(b.data)}</span>
            <span>{b.numeroOrdine ? `ordine ${b.numeroOrdine}` : 'senza ordine'}</span>
            <span className={b.eccezioniAperte > 0 ? 'da-risolvere' : undefined}>
              {b.eccezioniAperte > 0
                ? `${quante(b.eccezioniAperte, 'riga', 'righe')} da risolvere`
                : quante(b.righe, 'riga', 'righe')}
            </span>
          </a>
        </li>
      ))}
    </ul>
  )
}

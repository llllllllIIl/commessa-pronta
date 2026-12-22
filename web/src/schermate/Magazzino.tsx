import { useState } from 'react'
import { useDati } from '../api'
import { Attesa, Avviso } from '../componenti/Attesa'
import { numero } from '../formati'
import { avvisoScorta, cerca, libera, scoperta } from '../magazzino'
import type { RigaMagazzino } from '../tipi'

export function Magazzino() {
  const richiesta = useDati<RigaMagazzino[]>('/magazzino', 60)
  const [testo, setTesto] = useState('')
  const [soloMancanti, setSoloMancanti] = useState(false)

  return (
    <>
      <div className="titolo">
        <h1>Magazzino</h1>
        <input
          type="search"
          aria-label="Cerca per codice o descrizione"
          placeholder="Cerca, per esempio: lamiera 316"
          value={testo}
          onChange={(e) => setTesto(e.target.value)}
        />
        <label className="scelta">
          <input type="checkbox" checked={soloMancanti} onChange={(e) => setSoloMancanti(e.target.checked)} />
          <span>Solo quello che non basta</span>
        </label>
      </div>
      <Attesa richiesta={richiesta} cosa="il magazzino">
        {(tutte) => {
          const righe = cerca(tutte, testo).filter((r) => !soloMancanti || libera(r) < 0)
          if (tutte.length === 0)
            return (
              <Avviso tipo="vuoto">
                <p>Non c’è ancora nessun articolo. Compaiono qui quando vengono caricati nel programma.</p>
              </Avviso>
            )
          if (righe.length === 0)
            return (
              <Avviso tipo="vuoto">
                <p>
                  {testo
                    ? `Nessun articolo per «${testo}». Prova con una parte del codice o con una parola sola.`
                    : 'Le scorte bastano per tutte le commesse.'}
                </p>
                <button
                  type="button"
                  onClick={() => {
                    setTesto('')
                    setSoloMancanti(false)
                  }}
                >
                  Mostra tutti gli articoli
                </button>
              </Avviso>
            )
          return <Tabella righe={righe} />
        }}
      </Attesa>
    </>
  )
}

function Tabella({ righe }: { righe: RigaMagazzino[] }) {
  return (
    <table className="magazzino">
      <thead>
        <tr>
          <th>Articolo</th>
          <th className="n">Giacenza</th>
          <th className="n">Impegnata</th>
          <th className="n">Libera</th>
          <th className="n">In arrivo</th>
        </tr>
      </thead>
      <tbody>
        {righe.map((r) => (
          <tr key={r.articolo} className={libera(r) >= 0 ? undefined : scoperta(r) ? 'manca scoperta' : 'manca'}>
            <td>
              <strong>{r.descrizione}</strong>{' '}
              <span className="codice">
                {r.articolo} ({r.unita})
              </span>
              {avvisoScorta(r) && <span className="perche">{avvisoScorta(r)}</span>}
            </td>
            <td className="n">{numero(r.giacenza)}</td>
            <td className="n">{numero(r.impegnata)}</td>
            <td className="n">{numero(libera(r))}</td>
            <td className="n">{numero(r.inArrivo)}</td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}

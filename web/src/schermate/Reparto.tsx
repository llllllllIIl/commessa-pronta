import { useEffect, useRef, useState } from 'react'
import { chiama, useDati } from '../api'
import { Attesa, Avviso } from '../componenti/Attesa'
import { Semaforo } from '../componenti/Semaforo'
import { puoPartire } from '../commesse'
import { conUnita, dataConGiorno, giorniTra, leggiData, oggi, tra } from '../formati'
import type { Commessa, DettaglioCommessa } from '../tipi'

export function Reparto() {
  // Il tablet resta acceso tutto il giorno: l'elenco si aggiorna da solo.
  const richiesta = useDati<Commessa[]>('/commesse', 30)
  const [scelta, setScelta] = useState<Commessa>()
  const [avviata, setAvviata] = useState<string>()

  function chiudi(partita: boolean) {
    setAvviata(partita ? scelta?.numero : undefined)
    setScelta(undefined)
    // L'avviso è in cima: chi ha avviato l'ultimo lavoro dell'elenco altrimenti non lo vedrebbe.
    if (partita) window.scrollTo(0, 0)
    richiesta.ricarica()
  }

  return (
    <div className="reparto">
      <h1>Lavori che possono partire</h1>
      {avviata && (
        <Avviso tipo="fatto">
          <p>{avviata} avviata. Il materiale è stato scaricato dal magazzino.</p>
        </Avviso>
      )}
      <Attesa richiesta={richiesta} cosa="i lavori">
        {(commesse) => {
          const pronte = commesse.filter(puoPartire)
          if (pronte.length === 0)
            return (
              <Avviso tipo="vuoto">
                <p>Adesso nessun lavoro ha tutto il materiale. In Commesse vedi cosa manca e quando arriva.</p>
                <a className="pulsante" href="#/commesse">
                  Vai a Commesse
                </a>
              </Avviso>
            )
          return (
            <ul>
              {pronte.map((c) => (
                <li key={c.id}>
                  <Semaforo commessa={c} />
                  <div className="lavoro">
                    <h2>{c.numero}</h2>
                    <p className="descrizione">{c.descrizione}</p>
                    <p>{c.cliente}</p>
                    <p>
                      Consegna {dataConGiorno(c.consegna)}, {tra(giorniTra(oggi(), leggiData(c.consegna)))}
                    </p>
                  </div>
                  <button type="button" className="principale" aria-label={`Avvia ${c.numero}`} onClick={() => setScelta(c)}>
                    Avvia
                  </button>
                </li>
              ))}
            </ul>
          )
        }}
      </Attesa>
      {scelta && <Conferma commessa={scelta} chiudi={chiudi} />}
    </div>
  )
}

function Conferma({ commessa, chiudi }: { commessa: Commessa; chiudi: (partita: boolean) => void }) {
  const richiesta = useDati<DettaglioCommessa>(`/commesse/${commessa.id}`)
  const [invio, setInvio] = useState(false)
  const [errore, setErrore] = useState<string>()
  const finestra = useRef<HTMLDialogElement>(null)

  // showModal blocca il resto della pagina e tiene la tastiera dentro la finestra.
  useEffect(() => {
    finestra.current?.showModal()
  }, [])

  async function avvia() {
    // Con i guanti si tocca facilmente due volte: il secondo tocco trova il pulsante spento.
    setInvio(true)
    try {
      await chiama('POST', `/commesse/${commessa.id}/avvia`)
      chiudi(true)
    } catch (problema) {
      setErrore((problema as Error).message)
      setInvio(false)
    }
  }

  return (
    <dialog ref={finestra} className="conferma" aria-labelledby="titolo-conferma" onClose={() => chiudi(false)}>
      <h2 id="titolo-conferma">Avviare {commessa.numero}?</h2>
      <p>{commessa.descrizione}. Prendi dal magazzino:</p>
      <Attesa richiesta={richiesta} cosa="il materiale">
        {({ fabbisogni }) => (
          <ul>
            {fabbisogni.map((f) => (
              <li key={f.articolo}>
                <strong>{conUnita(f.quantita - f.prelevata, f.unita)}</strong>
                <span>
                  {f.descrizione} <span className="codice">{f.articolo}</span>
                </span>
              </li>
            ))}
          </ul>
        )}
      </Attesa>
      {errore && (
        <Avviso tipo="errore">
          <p>{errore}</p>
        </Avviso>
      )}
      <div className="scelte">
        {/* close() e non chiudi(): così il browser riporta la tastiera sul pulsante di partenza. */}
        <button type="button" onClick={() => finestra.current?.close()}>
          Non ancora
        </button>
        <button type="button" className="principale" disabled={!richiesta.dati || invio} onClick={avvia}>
          {invio ? 'Avvio in corso…' : 'Avvia'}
        </button>
      </div>
    </dialog>
  )
}

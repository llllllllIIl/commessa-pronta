import { useState, type FormEvent } from 'react'
import { chiama, ErroreApi, useDati } from '../api'
import { scelte, titoloEccezione } from '../bolle'
import { Attesa, Avviso } from '../componenti/Attesa'
import { Campo } from '../componenti/Campo'
import { conUnita, dataConGiorno, numero } from '../formati'
import type { Articolo, Azione, DettaglioBolla as Bolla, Eccezione, Risoluzione, RigaBolla } from '../tipi'

export function DettaglioBolla({ id }: { id: number }) {
  const richiesta = useDati<Bolla>(`/bolle/${id}`)
  return (
    <>
      <p>
        <a href="#/bolle">Tutte le bolle</a>
      </p>
      <Attesa richiesta={richiesta} cosa="la bolla">
        {(bolla) => <Documento bolla={bolla} ricarica={richiesta.ricarica} />}
      </Attesa>
    </>
  )
}

function Documento({ bolla, ricarica }: { bolla: Bolla; ricarica: () => void }) {
  const daRisolvere = bolla.righe.flatMap((r) => r.eccezioni).filter((e) => !e.risolta).length
  return (
    <>
      <h1>Bolla {bolla.numero}</h1>
      {bolla.stato === 'Registrata' ? (
        <Avviso tipo="fatto">
          <p>Registrata: il materiale accettato è in magazzino.</p>
        </Avviso>
      ) : (
        <Avviso tipo="attenzione">
          <p>
            {daRisolvere === 1 ? 'Una riga non torna' : `${daRisolvere} righe non tornano`} con l’ordine. Il materiale
            entra in magazzino quando {daRisolvere === 1 ? 'l’hai risolta' : 'le hai risolte tutte'}.
          </p>
        </Avviso>
      )}
      <div className="documento">
        <dl className="cartiglio">
          <div>
            <dt>Fornitore</dt>
            <dd>{bolla.fornitore}</dd>
          </div>
          <div>
            <dt>Bolla n.</dt>
            <dd>{bolla.numero}</dd>
          </div>
          <div>
            <dt>Del</dt>
            <dd>{dataConGiorno(bolla.data)}</dd>
          </div>
          <div>
            <dt>Ordine</dt>
            <dd>{bolla.numeroOrdine || 'non indicato'}</dd>
          </div>
        </dl>
        <ul className="righe">
          {bolla.righe.map((riga) => (
            <li key={riga.id}>
              <div className="riga">
                <span className="codice">{riga.codiceFornitore}</span>
                <strong>{riga.descrizione}</strong>
                <span className="n">{riga.unita ? conUnita(riga.quantita, riga.unita) : numero(riga.quantita)}</span>
                <span className="nostro">{riga.articolo ?? 'articolo da indicare'}</span>
              </div>
              {riga.eccezioni.map((e) =>
                e.risolta ? (
                  <p key={e.id} className="risolta">
                    {titoloEccezione[e.tipo]}:{' '}
                    {e.risoluzione ? `risolta con «${e.risoluzione}»` : 'a posto dopo la scelta su un’altra riga'}.
                  </p>
                ) : (
                  <Risolvi key={e.id} eccezione={e} riga={riga} dopo={ricarica} />
                ),
              )}
            </li>
          ))}
        </ul>
      </div>
    </>
  )
}

function Risolvi({ eccezione, riga, dopo }: { eccezione: Eccezione; riga: RigaBolla; dopo: () => void }) {
  const articoli = useDati<Articolo[]>('/articoli')
  const [azione, setAzione] = useState<Azione>()
  const [articolo, setArticolo] = useState('')
  // Un'associazione sbagliata si ripeterebbe su ogni bolla: si ricorda solo se lo si chiede apposta.
  const [ricorda, setRicorda] = useState(false)
  const [invio, setInvio] = useState(false)
  const [errore, setErrore] = useState<string>()

  async function conferma(evento: FormEvent) {
    evento.preventDefault()
    if (!azione) return setErrore('Scegli prima cosa fare con questa riga.')
    if (azione === 'Associa' && !articolo) return setErrore('Scegli a quale nostro articolo corrisponde.')

    const corpo: Risoluzione = azione === 'Associa' ? { azione, articolo, ricordaCodice: ricorda } : { azione }
    setInvio(true)
    try {
      await chiama('POST', `/eccezioni/${eccezione.id}/risolvi`, corpo)
      dopo()
    } catch (problema) {
      // 409: intanto l'ha risolta un'altra persona. Si rilegge la bolla, che dice come.
      if ((problema as ErroreApi).stato === 409) return dopo()
      setErrore((problema as Error).message)
      setInvio(false)
    }
  }

  return (
    <form className="risolvi" onSubmit={conferma}>
      <fieldset>
        <legend>{titoloEccezione[eccezione.tipo]}</legend>
        <p>{eccezione.dettaglio}</p>
        {scelte(eccezione.tipo).map((s) => (
          <div key={s.azione}>
            <label className="scelta">
              <input
                type="radio"
                name={`azione-${eccezione.id}`}
                checked={azione === s.azione}
                onChange={() => {
                  setAzione(s.azione)
                  setErrore(undefined)
                }}
              />
              <span>
                <strong>{s.titolo}.</strong> {s.effetto}
              </span>
            </label>
            {s.azione === 'Associa' && azione === 'Associa' && (
              <Attesa richiesta={articoli} cosa="gli articoli">
                {(elenco) => (
                  <div className="associa">
                    <Campo id={`articolo-${eccezione.id}`} etichetta="Nostro articolo">
                      <select
                        id={`articolo-${eccezione.id}`}
                        value={articolo}
                        onChange={(e) => setArticolo(e.target.value)}
                      >
                        <option value="">Scegli…</option>
                        {elenco.map((a) => (
                          <option key={a.codice} value={a.codice}>
                            {a.codice}, {a.descrizione} ({a.unita})
                          </option>
                        ))}
                      </select>
                    </Campo>
                    <label className="scelta">
                      <input type="checkbox" checked={ricorda} onChange={(e) => setRicorda(e.target.checked)} />
                      <span>D’ora in poi {riga.codiceFornitore} è sempre questo articolo</span>
                    </label>
                  </div>
                )}
              </Attesa>
            )}
          </div>
        ))}
        {errore && (
          <p className="errore" role="alert">
            {errore}
          </p>
        )}
        <button type="submit" className="principale" disabled={invio}>
          {invio ? 'Salvo…' : 'Conferma'}
        </button>
      </fieldset>
    </form>
  )
}

import { Fragment, useEffect, useRef, useState } from 'react'
import { useDati } from '../api'
import { Attesa, Avviso } from '../componenti/Attesa'
import { Quota, TestaQuote } from '../componenti/Quota'
import { Forma, PAROLA, Semaforo } from '../componenti/Semaforo'
import { calcolaAsse, righeMateriale } from '../commesse'
import { conUnita, dataBreve, dataConGiorno, oggi } from '../formati'
import type { ColoreSemaforo, Commessa, DettaglioCommessa } from '../tipi'

const COLORI: ColoreSemaforo[] = ['Verde', 'Giallo', 'Rosso']

type Filtro = ColoreSemaforo | 'Aperte' | 'InLavorazione'

function passa(commessa: Commessa, filtro: Filtro): boolean {
  if (filtro === 'InLavorazione') return commessa.stato === 'InLavorazione'
  return commessa.stato === 'Aperta' && (filtro === 'Aperte' || commessa.semaforo === filtro)
}

export function Commesse({ aperta }: { aperta: number }) {
  const richiesta = useDati<Commessa[]>('/commesse', 60)
  return (
    <>
      <h1 className="solo-lettore">Commesse</h1>
      <Attesa richiesta={richiesta} cosa="le commesse">
        {(commesse) => <Elenco commesse={commesse} aperta={aperta} />}
      </Attesa>
    </>
  )
}

function Elenco({ commesse, aperta }: { commesse: Commessa[]; aperta: number }) {
  const [filtro, setFiltro] = useState<Filtro>('Aperte')
  const visibili = commesse.filter((c) => passa(c, filtro))
  const giorno = oggi()
  // L'asse si calcola su tutte le commesse, così filtrando le linee non cambiano scala.
  const asse = calcolaAsse(commesse.filter((c) => c.stato !== 'Chiusa'), giorno)

  function pulsante(valore: Filtro, nome: string) {
    const quante = commesse.filter((c) => passa(c, valore)).length
    return (
      <button key={valore} type="button" className={valore} aria-pressed={filtro === valore} onClick={() => setFiltro(valore)}>
        {COLORI.includes(valore as ColoreSemaforo) && <Forma colore={valore as ColoreSemaforo} />}
        {nome} <b>{quante}</b>
      </button>
    )
  }

  return (
    <>
      <div className="filtri" role="group" aria-label="Quali commesse mostrare">
        {pulsante('Aperte', 'Aperte')}
        {COLORI.map((colore) => pulsante(colore, PAROLA[colore]))}
        {pulsante('InLavorazione', 'In lavorazione')}
      </div>

      {visibili.length === 0 ? (
        <Avviso tipo="vuoto">
          {filtro === 'Aperte' ? (
            <p>Non ci sono commesse aperte. Appena ne viene caricata una compare qui, in ordine di consegna.</p>
          ) : (
            <>
              <p>Nessuna commessa in questo stato.</p>
              <button type="button" onClick={() => setFiltro('Aperte')}>
                Mostra le aperte
              </button>
            </>
          )}
        </Avviso>
      ) : (
        <div className="commesse">
          <div className="commessa-riga intestazione">
            <span>Semaforo</span>
            <span>Numero</span>
            <span>Cliente e lavoro</span>
            <span>Consegna</span>
            <TestaQuote asse={asse} oggi={giorno} />
          </div>
          <ul>
            {visibili.map((c) => (
              <li key={c.id}>
                <button
                  type="button"
                  className="commessa-riga"
                  aria-expanded={c.id === aperta}
                  onClick={() => {
                    location.hash = c.id === aperta ? '#/commesse' : `#/commesse/${c.id}`
                  }}
                >
                  <Semaforo commessa={c} />
                  <strong className="numero">{c.numero}</strong>
                  <span className="lavoro">
                    <strong>{c.cliente}</strong>
                    <span>{c.descrizione}</span>
                  </span>
                  <span className="consegna">{dataConGiorno(c.consegna)}</span>
                  <Quota commessa={c} asse={asse} oggi={giorno} />
                </button>
                {c.id === aperta && <Materiale id={c.id} />}
              </li>
            ))}
          </ul>
          <p className="legenda">
            <svg viewBox="-7 -7 14 14" width="14" height="14" aria-hidden="true">
              <path className="rombo" d="m0-6 6 6-6 6-6-6z" />
            </svg>
            arriva il materiale che manca
          </p>
        </div>
      )}
    </>
  )
}

function Materiale({ id }: { id: number }) {
  const richiesta = useDati<DettaglioCommessa>(`/commesse/${id}`, 60)
  return (
    <div className="materiale">
      <Attesa richiesta={richiesta} cosa="il materiale">
        {(commessa) => <TabellaMateriale commessa={commessa} />}
      </Attesa>
    </div>
  )
}

function TabellaMateriale({ commessa }: { commessa: DettaglioCommessa }) {
  const tabella = useRef<HTMLTableElement>(null)

  // Se la riga toccata è in fondo allo schermo, il materiale si aprirebbe fuori dalla vista.
  useEffect(() => {
    tabella.current?.scrollIntoView({ block: 'nearest' })
  }, [])

  return (
    <table ref={tabella}>
      <caption>Materiale per {commessa.numero}</caption>
      <thead>
        <tr>
          <th>Articolo</th>
          <th className="n">Serve</th>
          <th className="n">Pronto</th>
          <th className="n">Manca</th>
          <th className="n">Arriva</th>
        </tr>
      </thead>
      <tbody>
        {righeMateriale(commessa).map((r) => (
          <Fragment key={r.articolo}>
            <tr className={r.manca === 0 ? undefined : r.inTempo ? 'manca' : 'manca scoperta'}>
              <td>
                <strong>{r.descrizione}</strong> <span className="codice">{r.articolo}</span>
              </td>
              <td className="n">{conUnita(r.serve, r.unita)}</td>
              <td className="n">{conUnita(r.pronta, r.unita)}</td>
              <td className="n">{r.manca > 0 ? conUnita(r.manca, r.unita) : ''}</td>
              <td className="n">{r.arrivo ? dataBreve(r.arrivo) : r.manca > 0 && 'nessuna data'}</td>
            </tr>
            {r.manca > 0 && (!r.inTempo || r.bolla) && (
              <tr className={r.inTempo ? undefined : 'scoperta'}>
                <td className="perche" colSpan={5}>
                  {!r.inTempo && r.testo}
                  {r.bolla && (
                    <a className="ferma" href={`#/bolle/${r.bolla.id}`}>
                      Forse è già arrivato: controlla la bolla {r.bolla.numero}
                    </a>
                  )}
                </td>
              </tr>
            )}
          </Fragment>
        ))}
      </tbody>
    </table>
  )
}

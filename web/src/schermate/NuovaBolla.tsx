import { useEffect, useRef, useState, type FormEvent } from 'react'
import { chiama, useDati } from '../api'
import {
  bozzaVuota, controllaBozza, daInviare, rigaVuota, SENZA_ORDINE, type Bozza, type Errori, type RigaBozza,
} from '../bolle'
import { Attesa, Avviso } from '../componenti/Attesa'
import { Campo, legame } from '../componenti/Campo'
import { conUnita, dataBreve, oggi } from '../formati'
import type { BollaCreata, Ordine } from '../tipi'

export function NuovaBolla() {
  // I fornitori non hanno un indirizzo loro nell'API: si ricavano dagli ordini.
  const richiesta = useDati<Ordine[]>('/ordini')
  return (
    <>
      <p>
        <a href="#/bolle">Tutte le bolle</a>
      </p>
      <h1>Inserisci una bolla</h1>
      <Attesa richiesta={richiesta} cosa="gli ordini">
        {(ordini) =>
          ordini.length === 0 ? (
            <Avviso tipo="vuoto">
              <p>Non c’è nessun ordine a un fornitore. Prima va registrato l’ordine, poi si può inserire la sua bolla.</p>
            </Avviso>
          ) : (
            <Modulo ordini={ordini} />
          )
        }
      </Attesa>
    </>
  )
}

function Modulo({ ordini }: { ordini: Ordine[] }) {
  const [bozza, setBozza] = useState(() => bozzaVuota(oggi()))
  const [errori, setErrori] = useState<Errori>({})
  const [rifiuto, setRifiuto] = useState<string>()
  const [invio, setInvio] = useState(false)
  const modulo = useRef<HTMLFormElement>(null)

  const fornitori = [...new Set(ordini.map((o) => o.fornitore))].sort()
  const suoiOrdini = ordini.filter((o) => o.fornitore === bozza.fornitore)
  const ordine = suoiOrdini.find((o) => o.numero === bozza.numeroOrdine)
  const attese = ordine?.righe.filter((r) => r.ricevuta < r.quantita) ?? []

  const cambia = (parte: Partial<Bozza>) => setBozza({ ...bozza, ...parte })
  const cambiaRiga = (indice: number, parte: Partial<RigaBozza>) =>
    cambia({ righe: bozza.righe.map((riga, i) => (i === indice ? { ...riga, ...parte } : riga)) })

  // Dopo un controllo fallito il cursore va sulla prima casella da correggere.
  useEffect(() => {
    modulo.current?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus()
  }, [errori])

  async function registra(evento: FormEvent) {
    evento.preventDefault()
    const trovati = controllaBozza(bozza, oggi())
    setErrori(trovati)
    setRifiuto(undefined)
    if (Object.keys(trovati).length > 0) return

    setInvio(true)
    try {
      const creata = await chiama<BollaCreata>('POST', '/bolle', daInviare(bozza))
      location.hash = `#/bolle/${creata.id}`
    } catch (problema) {
      setRifiuto((problema as Error).message)
      setInvio(false)
    }
  }

  return (
    <form ref={modulo} className="documento" onSubmit={registra} noValidate>
      <div className="cartiglio">
        <Campo id="fornitore" etichetta="Fornitore" errore={errori.fornitore}>
          <select
            {...legame('fornitore', errori.fornitore)}
            value={bozza.fornitore}
            onChange={(e) => cambia({ fornitore: e.target.value, numeroOrdine: '' })}
          >
            <option value="">Scegli…</option>
            {fornitori.map((f) => (
              <option key={f}>{f}</option>
            ))}
          </select>
        </Campo>
        <Campo id="numero" etichetta="Bolla n." errore={errori.numero}>
          <input
            {...legame('numero', errori.numero)}
            value={bozza.numero}
            onChange={(e) => cambia({ numero: e.target.value })}
          />
        </Campo>
        <Campo id="data" etichetta="Del" errore={errori.data}>
          <input
            {...legame('data', errori.data)}
            type="date"
            value={bozza.data}
            onChange={(e) => cambia({ data: e.target.value })}
          />
        </Campo>
        <Campo id="ordine" etichetta="Ordine" errore={errori.numeroOrdine}>
          <select
            {...legame('ordine', errori.numeroOrdine)}
            value={bozza.numeroOrdine}
            disabled={!bozza.fornitore}
            onChange={(e) => cambia({ numeroOrdine: e.target.value })}
          >
            <option value="">{bozza.fornitore ? 'Scegli…' : 'Prima il fornitore'}</option>
            {suoiOrdini.map((o) => (
              <option key={o.numero} value={o.numero}>
                {o.numero} del {dataBreve(o.data)}
              </option>
            ))}
            {bozza.fornitore && <option value={SENZA_ORDINE}>Non è scritto sulla bolla</option>}
          </select>
        </Campo>
      </div>

      {ordine && (
        <div className="attesi">
          <h2>Ancora da ricevere con {ordine.numero}</h2>
          {attese.length === 0 && <p>Niente: quest’ordine risulta già consegnato tutto. Ricontrolla il numero.</p>}
          <ul>
            {attese.map((r) => (
              <li key={r.articolo}>
                <strong>{conUnita(r.quantita - r.ricevuta, r.unita)}</strong> {r.descrizione}
                {r.inRitardo && ' (in ritardo)'}
              </li>
            ))}
          </ul>
        </div>
      )}

      <ol className="righe-nuove">
        {bozza.righe.map((riga, i) => (
          <li key={i}>
            <Campo id={`codice-${i}`} etichetta="Codice sulla bolla" errore={errori[`codice-${i}`]}>
              <input
                {...legame(`codice-${i}`, errori[`codice-${i}`])}
                value={riga.codiceFornitore}
                autoFocus={i > 0}
                onChange={(e) => cambiaRiga(i, { codiceFornitore: e.target.value })}
              />
            </Campo>
            <Campo id={`descrizione-${i}`} etichetta="Descrizione">
              <input
                id={`descrizione-${i}`}
                value={riga.descrizione}
                onChange={(e) => cambiaRiga(i, { descrizione: e.target.value })}
              />
            </Campo>
            <Campo id={`quantita-${i}`} etichetta="Quantità" errore={errori[`quantita-${i}`]}>
              <input
                {...legame(`quantita-${i}`, errori[`quantita-${i}`])}
                className="n"
                inputMode="decimal"
                value={riga.quantita}
                onChange={(e) => cambiaRiga(i, { quantita: e.target.value })}
              />
            </Campo>
            <button
              type="button"
              aria-label={`Togli la riga ${i + 1}`}
              disabled={bozza.righe.length === 1}
              onClick={() => cambia({ righe: bozza.righe.filter((_, altra) => altra !== i) })}
            >
              Togli
            </button>
          </li>
        ))}
      </ol>

      {rifiuto && (
        <Avviso tipo="errore">
          <p>{rifiuto}</p>
        </Avviso>
      )}
      <div className="scelte">
        <button type="button" onClick={() => cambia({ righe: [...bozza.righe, rigaVuota()] })}>
          Aggiungi una riga
        </button>
        <button type="submit" className="principale" disabled={invio}>
          {invio ? 'Registro…' : 'Registra la bolla'}
        </button>
      </div>
    </form>
  )
}

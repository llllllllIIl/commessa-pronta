import { calcolaQuota, lunedi, posizione, type Asse } from '../commesse'
import { dataBreve, leggiData, scriviData, tra } from '../formati'
import type { Commessa } from '../tipi'

const pct = (valore: number) => `${valore}%`

/** Le date in testa alla colonna delle quote. */
export function TestaQuote({ asse, oggi }: { asse: Asse; oggi: Date }) {
  const xOggi = posizione(oggi, asse)
  return (
    <svg className="quota testa" aria-hidden="true">
      {lunedi(asse)
        .map((data) => ({ data, x: posizione(data, asse) }))
        // Le date troppo vicine a "oggi" gli finirebbero sopra.
        .filter(({ x }) => Math.abs(x - xOggi) > 9 && x < 93)
        .map(({ data, x }) => (
          <g key={x}>
            <text x={pct(x)} y="14" textAnchor="middle">
              {dataBreve(scriviData(data))}
            </text>
            <line x1={pct(x)} x2={pct(x)} y1="20" y2="26" />
          </g>
        ))}
      <text className="oggi" x={pct(xOggi)} y="14" textAnchor={xOggi < 5 ? 'start' : 'middle'}>
        oggi
      </text>
      <line className="oggi" x1={pct(xOggi)} x2={pct(xOggi)} y1="18" y2="26" />
    </svg>
  )
}

/**
 * La commessa come una quota di disegno tecnico: la linea va da oggi alla
 * consegna, il rombo segna quando arriva il materiale che manca. Se il rombo
 * cade oltre la freccia, il materiale arriva tardi.
 */
export function Quota({ commessa, asse, oggi }: { commessa: Commessa; asse: Asse; oggi: Date }) {
  const { giorni, arrivi, nota } = calcolaQuota(commessa, oggi)
  const xOggi = posizione(oggi, asse)
  const xConsegna = posizione(leggiData(commessa.consegna), asse)
  const [da, a] = giorni < 0 ? [xConsegna, xOggi] : [xOggi, xConsegna]
  const ultimoArrivo = arrivi.at(-1)
  // Come nei disegni: se la quota è stretta la misura va fuori, e se è strettissima anche le frecce.
  const stretta = a - da < 14
  const verso = a - da < 5 ? -1 : 1
  const fine = ultimoArrivo?.tardi ? posizione(ultimoArrivo.data, asse) : a
  const misura = giorni < 0 ? `in ritardo di ${-giorni} gg` : giorni === 0 ? 'oggi' : `${giorni} gg`

  const descrizione = [
    `Consegna ${tra(giorni)}`,
    ultimoArrivo && `ultimo arrivo previsto il ${dataBreve(scriviData(ultimoArrivo.data))}`,
    nota,
  ]

  return (
    <svg className={giorni < 0 ? 'quota ritardo' : 'quota'} role="img" aria-label={descrizione.filter(Boolean).join(', ')}>
      <line className="oggi" x1={pct(xOggi)} x2={pct(xOggi)} y1="0" y2="100%" />
      <line x1={pct(xConsegna)} x2={pct(xConsegna)} y1="6" y2="32" />
      <line x1={pct(da)} x2={pct(a)} y1="26" y2="26" />
      {a > da && (
        <>
          <svg x={pct(da)} y="26" overflow="visible">
            <path d="m0 0 9-3.5v7z" transform={`scale(${verso} 1)`} />
          </svg>
          <svg x={pct(a)} y="26" overflow="visible">
            <path d="m0 0-9-3.5v7z" transform={`scale(${verso} 1)`} />
          </svg>
        </>
      )}
      {stretta ? (
        <text className="misura" x={pct(fine)} dx="15" y="30">
          {misura}
        </text>
      ) : (
        <text className="misura" x={pct((da + a) / 2)} y="18" textAnchor="middle">
          {misura}
        </text>
      )}
      {ultimoArrivo?.tardi && <line className="tardi" x1={pct(a)} x2={pct(fine)} y1="26" y2="26" />}
      {arrivi.map(({ data, tardi }) => (
        <svg key={data.getTime()} x={pct(posizione(data, asse))} y="26" overflow="visible">
          <path className={tardi ? 'rombo tardi' : 'rombo'} d="m0-6 6 6-6 6-6-6z" />
        </svg>
      ))}
      <text className="nota" x={pct(xOggi)} dx="6" y="48">
        {nota}
      </text>
    </svg>
  )
}

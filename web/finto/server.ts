// Server finto: stesse risposte del contratto, dati in memoria, nessuna regola vera.
// Riscontro, semaforo e giacenze li calcola solo il server in C#: qui avviare una
// commessa o registrare una bolla non cambia il magazzino.
import type { IncomingMessage } from 'node:http'
import type { Plugin } from 'vite'
import type { Bolla, BollaCreata, DettaglioBolla, NuovaBolla, Risoluzione } from '../src/tipi'
import { creaDati, eccezione } from './dati.ts'

export interface Risposta {
  stato: number
  corpo?: unknown
}

let dati = creaDati()

export function ripristina() {
  dati = creaDati()
}

const problema = (stato: number, detail: string): Risposta => ({ stato, corpo: { status: stato, detail } })
const aperte = (b: DettaglioBolla) => b.righe.flatMap((r) => r.eccezioni).filter((e) => !e.risolta)

function riassunto(b: DettaglioBolla): Bolla {
  return { ...b, righe: b.righe.length, eccezioniAperte: aperte(b).length }
}

export function rispondi(metodo: string, percorso: string, corpo?: unknown): Risposta {
  const [risorsa, id, azione] = percorso.replace(/^\/api\//, '').split('?')[0].split('/')
  const richiesta = [metodo, risorsa, id && ':id', azione].filter(Boolean).join(' ')

  switch (richiesta) {
    case 'GET commesse':
      return { stato: 200, corpo: dati.commesse.map(({ fabbisogni: _, ...commessa }) => commessa) }
    case 'GET commesse :id': {
      const commessa = dati.commesse.find((c) => c.id === Number(id))
      return commessa ? { stato: 200, corpo: commessa } : problema(404, 'Questa commessa non esiste.')
    }
    case 'POST commesse :id avvia':
      return avvia(Number(id))
    case 'GET ordini':
      return { stato: 200, corpo: dati.ordini }
    case 'GET bolle':
      return { stato: 200, corpo: dati.bolle.map(riassunto) }
    case 'GET bolle :id': {
      const bolla = dati.bolle.find((b) => b.id === Number(id))
      return bolla ? { stato: 200, corpo: bolla } : problema(404, 'Questa bolla non esiste.')
    }
    case 'POST bolle':
      return registra(corpo as NuovaBolla)
    case 'POST eccezioni :id risolvi':
      return risolvi(Number(id), corpo as Risoluzione)
    case 'GET magazzino':
      return { stato: 200, corpo: dati.magazzino }
    case 'GET articoli':
      return { stato: 200, corpo: dati.articoli }
    case 'POST demo :id':
      ripristina()
      return { stato: 204 }
    default:
      return problema(404, 'Indirizzo sconosciuto.')
  }
}

function avvia(id: number): Risposta {
  const commessa = dati.commesse.find((c) => c.id === id)
  if (commessa?.semaforo !== 'Verde')
    return problema(409, 'La commessa non può più partire: il materiale non è completo.')
  commessa.stato = 'InLavorazione'
  commessa.semaforo = null
  return { stato: 204 }
}

function registra(nuova: NuovaBolla): Risposta {
  if (dati.bolle.some((b) => b.fornitore === nuova.fornitore && b.numero === nuova.numero))
    return problema(409, `La bolla ${nuova.numero} di ${nuova.fornitore} è già registrata.`)

  const id = Math.max(...dati.bolle.map((b) => b.id)) + 1
  const conosciute = dati.bolle.flatMap((b) => b.righe)
  const bolla: DettaglioBolla = {
    ...nuova,
    id,
    stato: 'Registrata',
    righe: nuova.righe.map((riga, i) => {
      const articolo = conosciute.find((r) => r.codiceFornitore === riga.codiceFornitore)?.articolo ?? null
      const dettaglio = `Il codice ${riga.codiceFornitore} di questo fornitore non è collegato a nessun articolo.`
      return {
        ...riga,
        id: id * 10 + i,
        articolo,
        unita: dati.articoli.find((a) => a.codice === articolo)?.unita ?? null,
        eccezioni: articolo ? [] : [eccezione(id * 10 + i, 'ArticoloSconosciuto', dettaglio)],
      }
    }),
  }
  if (aperte(bolla).length > 0) bolla.stato = 'DaControllare'
  dati.bolle.unshift(bolla)
  const creata: BollaCreata = { id, stato: bolla.stato, eccezioni: aperte(bolla) }
  return { stato: 201, corpo: creata }
}

function risolvi(id: number, scelta: Risoluzione): Risposta {
  for (const bolla of dati.bolle)
    for (const riga of bolla.righe)
      for (const e of riga.eccezioni)
        if (e.id === id) {
          if (e.risolta) return problema(409, 'Questa riga è già stata risolta.')
          e.risolta = true
          e.risoluzione = scelta.azione
          riga.articolo = scelta.articolo ?? riga.articolo
          if (aperte(bolla).length === 0) bolla.stato = 'Registrata'
          return { stato: 204 }
        }
  return problema(404, 'Questa eccezione non esiste.')
}

async function leggiCorpo(richiesta: IncomingMessage): Promise<unknown> {
  let testo = ''
  for await (const pezzo of richiesta) testo += pezzo
  return testo ? JSON.parse(testo) : undefined
}

/** Collega le risposte finte al server di sviluppo di Vite. */
export function serverFinto(): Plugin {
  return {
    name: 'server-finto',
    configureServer(server) {
      server.middlewares.use(async (richiesta, risposta, avanti) => {
        if (!richiesta.url?.startsWith('/api/')) return avanti()
        const { stato, corpo } = rispondi(richiesta.method!, richiesta.url, await leggiCorpo(richiesta))
        risposta.statusCode = stato
        risposta.setHeader('Content-Type', 'application/json')
        risposta.end(corpo === undefined ? undefined : JSON.stringify(corpo))
      })
    },
  }
}

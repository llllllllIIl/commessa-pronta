// @vitest-environment jsdom
// Le schermate intere, con il server finto al posto della rete.
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { ripristina, rispondi } from '../../finto/server'
import { App } from '../App'

const inviate = vi.fn()

beforeEach(() => {
  ripristina()
  inviate.mockClear()
  vi.stubGlobal('scrollTo', () => {})
  // jsdom non disegna la pagina, quindi non ha né lo scorrimento né le finestre.
  Element.prototype.scrollIntoView = () => {}
  HTMLDialogElement.prototype.showModal = function () {
    this.open = true
  }
  vi.stubGlobal('fetch', async (url: string, opzioni: RequestInit) => {
    const inviato = opzioni.body && JSON.parse(opzioni.body as string)
    if (opzioni.method === 'POST') inviate(url, inviato || undefined)
    const { stato, corpo } = rispondi(opzioni.method!, url, inviato)
    return new Response(corpo === undefined ? null : JSON.stringify(corpo), { status: stato })
  })
})

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
})

function apri(rotta: string) {
  location.hash = `#/${rotta}`
  render(<App />)
}

test('commesse: il semaforo ha sempre la parola, e toccando si vede cosa manca', async () => {
  apri('commesse')
  const riga = await screen.findByRole('button', { name: /C26-104/ })
  expect(riga.textContent).toContain('Bloccata')
  fireEvent.click(riga)
  const tabella = await screen.findByRole('table', { name: 'Materiale per C26-104' })
  expect(tabella.textContent).toContain('dopo la consegna della commessa')
})

test('commesse: se la merce forse è in una bolla ferma, c’è il collegamento per controllarla', async () => {
  const { fetch } = globalThis
  vi.stubGlobal('fetch', async (url: string, opzioni: RequestInit) => {
    const risposta = await fetch(url, opzioni)
    if (url !== '/api/commesse/104') return risposta
    const commessa = await risposta.json()
    commessa.motivi[0].bolla = { id: 11, numero: '1187' }
    return new Response(JSON.stringify(commessa))
  })
  apri('commesse/104')
  const collegamento = await screen.findByRole('link', { name: 'Forse è già arrivato: controlla la bolla 1187' })
  expect(collegamento.getAttribute('href')).toBe('#/bolle/11')
})

test('commesse: il filtro mostra solo quelle che possono partire', async () => {
  apri('commesse')
  const filtri = await screen.findByRole('group', { name: 'Quali commesse mostrare' })
  fireEvent.click(within(filtri).getByRole('button', { name: /Può partire/ }))
  expect(screen.getAllByRole('listitem')).toHaveLength(4)
})

test('reparto: si avvia solo dopo la conferma, e il lavoro esce dall’elenco', async () => {
  apri('reparto')
  fireEvent.click(await screen.findByRole('button', { name: 'Avvia C26-103' }))
  const finestra = await screen.findByRole('dialog')
  await within(finestra).findByText('12 m')
  expect(inviate).not.toHaveBeenCalled()

  const scorri = vi.fn()
  vi.stubGlobal('scrollTo', scorri)
  fireEvent.click(within(finestra).getByRole('button', { name: 'Avvia' }))
  await screen.findByText(/C26-103 avviata/)
  expect(scorri).toHaveBeenCalledWith(0, 0) // l'avviso è in cima alla pagina
  expect(inviate).toHaveBeenCalledExactlyOnceWith('/api/commesse/103/avvia', undefined)
  await waitFor(() => expect(screen.queryByRole('button', { name: 'Avvia C26-103' })).toBeNull())
})

test('reparto: se intanto il materiale è finito, la finestra lo dice e resta aperta', async () => {
  apri('reparto')
  fireEvent.click(await screen.findByRole('button', { name: 'Avvia C26-103' }))
  const finestra = await screen.findByRole('dialog')
  await within(finestra).findByText('12 m')
  rispondi('POST', '/api/commesse/103/avvia') // un altro tablet arriva prima
  fireEvent.click(within(finestra).getByRole('button', { name: 'Avvia' }))
  expect((await within(finestra).findByRole('alert')).textContent).toContain('non può più partire')
})

test('bolle: con un codice sconosciuto si associa l’articolo e la bolla si registra', async () => {
  apri('bolle/11')
  fireEvent.click(await screen.findByRole('button', { name: 'Conferma' }))
  expect(screen.getByRole('alert').textContent).toContain('Scegli prima cosa fare')

  fireEvent.click(screen.getByRole('radio', { name: /È un nostro articolo/ }))
  fireEvent.change(await screen.findByLabelText('Nostro articolo'), { target: { value: 'DAD-M8' } })
  const ricorda: HTMLInputElement = screen.getByRole('checkbox', { name: /D’ora in poi/ })
  expect(ricorda.checked).toBe(false)
  fireEvent.click(ricorda)
  fireEvent.click(screen.getByRole('button', { name: 'Conferma' }))
  await screen.findByText(/^Registrata/)
  expect(inviate).toHaveBeenCalledExactlyOnceWith('/api/eccezioni/111/risolvi', {
    azione: 'Associa', articolo: 'DAD-M8', ricordaCodice: true,
  })
})

test('bolle: se intanto l’ha risolta un’altra persona, la pagina si aggiorna e dice come', async () => {
  apri('bolle/11')
  fireEvent.click(await screen.findByRole('radio', { name: /Scarta la riga/ }))
  rispondi('POST', '/api/eccezioni/111/risolvi', { azione: 'Associa', articolo: 'DAD-M8' })
  fireEvent.click(screen.getByRole('button', { name: 'Conferma' }))
  await screen.findByText(/risolta con «Associa»/)
  expect(screen.queryByRole('button', { name: 'Conferma' })).toBeNull()
})

test('bolle: un codice già conosciuto cambia significato solo se lo si chiede', async () => {
  apri('bolle/10')
  fireEvent.click(await screen.findByRole('radio', { name: /È un altro articolo/ }))
  const ricorda: HTMLInputElement = await screen.findByRole('checkbox', { name: /D’ora in poi/ })
  expect(ricorda.checked).toBe(false)
})

test('nuova bolla: gli errori fermano l’invio, un doppione viene spiegato', async () => {
  apri('bolle/nuova')
  fireEvent.click(await screen.findByRole('button', { name: 'Registra la bolla' }))
  expect(document.activeElement).toBe(screen.getByLabelText('Fornitore'))
  expect(inviate).not.toHaveBeenCalled()

  const scrivi = (casella: string, value: string) => fireEvent.change(screen.getByLabelText(casella), { target: { value } })
  scrivi('Fornitore', 'Tubi Valfredda Srl')
  scrivi('Ordine', 'OF26-233')
  scrivi('Bolla n.', '2291')
  scrivi('Codice sulla bolla', 'TQ40402')
  scrivi('Quantità', '12,5')
  fireEvent.click(screen.getByRole('button', { name: 'Registra la bolla' }))
  expect((await screen.findByRole('alert')).textContent).toContain('è già registrata')

  scrivi('Bolla n.', '2299')
  fireEvent.click(screen.getByRole('button', { name: 'Registra la bolla' }))
  await screen.findByRole('heading', { name: 'Bolla 2299' })
  expect(inviate.mock.lastCall![1].righe).toEqual([{ codiceFornitore: 'TQ40402', descrizione: '', quantita: 12.5 }])
})

test('server fermo: si dice cosa fare e Riprova riporta i dati', async () => {
  const buona = fetch
  vi.stubGlobal('fetch', () => Promise.reject(new TypeError('Failed to fetch')))
  apri('magazzino')
  expect((await screen.findByRole('alert')).textContent).toContain('Il server non risponde')
  vi.stubGlobal('fetch', buona)
  fireEvent.click(screen.getByRole('button', { name: 'Riprova' }))
  await screen.findByRole('table')
})

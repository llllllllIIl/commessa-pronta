import { afterEach, expect, test, vi } from 'vitest'
import { chiama, messaggioErrore } from '../api'

afterEach(() => vi.unstubAllGlobals())

test('dal formato Problem Details si prende la frase più precisa', () => {
  expect(messaggioErrore('{"title":"Conflitto","detail":"Bolla già inserita."}', 409)).toBe('Bolla già inserita.')
  expect(messaggioErrore('{"title":"Dati non validi","errors":{"numero":["Manca il numero."]}}', 400)).toBe('Manca il numero.')
  expect(messaggioErrore('{"title":"Non trovato"}', 404)).toBe('Non trovato')
})

test('se risponde il proxy e non il server, si dice che il server è fermo', () => {
  expect(messaggioErrore('', 502)).toMatch(/^Il server non risponde/)
})

test('la rete caduta diventa un messaggio, non un’eccezione del browser', async () => {
  vi.stubGlobal('fetch', () => Promise.reject(new TypeError('Failed to fetch')))
  await expect(chiama('GET', '/commesse')).rejects.toThrow(/^Il server non risponde/)
})

test('una risposta senza corpo va bene', async () => {
  vi.stubGlobal('fetch', async () => new Response(null, { status: 204 }))
  await expect(chiama('POST', '/commesse/1/avvia')).resolves.toBeUndefined()
})

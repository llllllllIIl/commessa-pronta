import { expect, test } from 'vitest'
import { bozzaVuota, controllaBozza, daInviare, rigaVuota, scelte, SENZA_ORDINE, type Bozza } from '../bolle'
import { leggiData } from '../formati'

const oggi = leggiData('2026-12-21')

const buona: Bozza = {
  numero: ' 2291 ',
  fornitore: 'Tubi Valfredda Srl',
  data: '2026-12-21',
  numeroOrdine: 'OF26-233',
  righe: [{ codiceFornitore: ' TQ40402 ', descrizione: '', quantita: '12,5' }, rigaVuota()],
}

test('una bolla vuota dice tutto quello che manca', () => {
  expect(Object.keys(controllaBozza(bozzaVuota(oggi), oggi)).sort()).toEqual(['codice-0', 'fornitore', 'numero', 'numeroOrdine'])
})

test('una bolla giusta passa e parte senza spazi e senza righe vuote', () => {
  expect(controllaBozza(buona, oggi)).toEqual({})
  expect(daInviare(buona)).toEqual({
    numero: '2291',
    fornitore: 'Tubi Valfredda Srl',
    data: '2026-12-21',
    numeroOrdine: 'OF26-233',
    righe: [{ codiceFornitore: 'TQ40402', descrizione: '', quantita: 12.5 }],
  })
})

test('l’errore di quantità indica la riga giusta', () => {
  const righe = [buona.righe[0], { codiceFornitore: 'X', descrizione: '', quantita: '1.250' }]
  expect(Object.keys(controllaBozza({ ...buona, righe }, oggi))).toEqual(['quantita-1'])
})

test('una data futura è un errore di battitura', () => {
  expect(controllaBozza({ ...buona, data: '2027-12-21' }, oggi)).toHaveProperty('data')
})

test('la bolla senza ordine si può registrare, ma va detto', () => {
  const bozza = { ...buona, numeroOrdine: SENZA_ORDINE }
  expect(controllaBozza(bozza, oggi)).toEqual({})
  expect(daInviare(bozza).numeroOrdine).toBe('')
})

test('un codice sconosciuto non si può accettare', () => {
  expect(scelte('ArticoloSconosciuto').map((s) => s.azione)).toEqual(['Associa', 'Scarta'])
  expect(scelte('NonOrdinato').map((s) => s.azione)).toEqual(['Accetta', 'Associa', 'Scarta'])
  expect(scelte('QuantitaSuperiore').map((s) => s.azione)).toEqual(['Accetta', 'Scarta'])
})

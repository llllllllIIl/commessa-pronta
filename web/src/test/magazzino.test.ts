import { expect, test } from 'vitest'
import { avvisoScorta, cerca, scoperta } from '../magazzino'
import type { RigaMagazzino } from '../tipi'

function riga(giacenza: number, impegnata: number, inArrivo: number): RigaMagazzino {
  return { articolo: 'LAM-316-20', descrizione: 'Lamiera AISI 316L sp. 2 mm', unita: 'pz', giacenza, impegnata, inArrivo }
}

test.each([
  [riga(5, 5, 0), '', false],
  [riga(5, 8, 3), 'Mancano 3 pz, c’è già un ordine', false],
  [riga(5, 8, 1), 'Mancano 3 pz, gli ordini coprono solo 1 pz', true],
  [riga(5, 8, 0), 'Mancano 3 pz e non c’è nessun ordine', true],
  [riga(5, 6, 0), 'Manca 1 pz e non c’è nessun ordine', true],
  [riga(12, 14.4, 2.4), 'Mancano 2,4 pz, c’è già un ordine', false], // in virgola mobile 14,4 - 12 supera 2,4
])('avviso di scorta %#', (r, avviso, manca) => {
  expect(avvisoScorta(r)).toBe(avviso)
  expect(scoperta(r)).toBe(manca)
})

test('la ricerca guarda codice e descrizione, senza badare all’ordine delle parole', () => {
  const righe = [riga(1, 0, 0)]
  expect(cerca(righe, '316 lamiera')).toHaveLength(1)
  expect(cerca(righe, 'lam-316')).toHaveLength(1)
  expect(cerca(righe, 'lamiera 304')).toHaveLength(0)
  expect(cerca(righe, '  ')).toHaveLength(1)
})

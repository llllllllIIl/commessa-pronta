import { describe, expect, test } from 'vitest'
import { calcolaAsse, calcolaQuota, lunedi, posizione, puoPartire, righeMateriale } from '../commesse'
import { leggiData, scriviData } from '../formati'
import type { Commessa, Motivo } from '../tipi'

const oggi = leggiData('2026-12-21') // un lunedì

function motivo(articolo: string, manca: number, arrivo: string | null, bolla: Motivo['bolla'] = null): Motivo {
  return { articolo, descrizione: articolo, manca, unita: 'pz', arrivo, testo: `testo ${articolo}`, bolla }
}

function commessa(numero: string, consegna: string, motivi: Motivo[] = []): Commessa {
  return { id: 1, numero, cliente: '', descrizione: '', consegna, stato: 'Aperta', semaforo: 'Verde', motivi }
}

test('in reparto vanno solo le commesse aperte e verdi', () => {
  const verde = commessa('C26-001', '2027-01-10')
  expect(puoPartire(verde)).toBe(true)
  expect(puoPartire({ ...verde, semaforo: 'Giallo' })).toBe(false)
  expect(puoPartire({ ...verde, stato: 'InLavorazione', semaforo: null })).toBe(false)
})

describe('quota', () => {
  test('gli articoli già a posto non contano tra quelli senza arrivo', () => {
    const quota = calcolaQuota(commessa('C26-001', '2026-12-30', [motivo('A', 0, null), motivo('B', 0, null)]), oggi)
    expect(quota).toEqual({ giorni: 9, arrivi: [], nota: '' })
  })

  test('gli arrivi in tempo si segnano una volta per data', () => {
    const motivi = [motivo('A', 2, '2026-12-28'), motivo('B', 1, '2026-12-28'), motivo('C', 1, '2026-12-23')]
    const { arrivi, nota } = calcolaQuota(commessa('C26-001', '2026-12-30', motivi), oggi)
    expect(arrivi.map((a) => [scriviData(a.data), a.tardi])).toEqual([['2026-12-23', false], ['2026-12-28', false]])
    expect(nota).toBe('')
  })

  test('un arrivo dopo la consegna dice di quanti giorni', () => {
    const { arrivi, nota } = calcolaQuota(commessa('C26-001', '2026-12-30', [motivo('A', 2, '2027-01-04')]), oggi)
    expect(arrivi[0].tardi).toBe(true)
    expect(nota).toBe('il materiale arriva 5 gg dopo la consegna')
  })

  test('un articolo senza arrivo conta più di uno in ritardo', () => {
    const motivi = [motivo('A', 2, '2027-01-04'), motivo('B', 1, null)]
    expect(calcolaQuota(commessa('C26-001', '2026-12-18', motivi), oggi)).toMatchObject({
      giorni: -3,
      nota: '1 articolo senza arrivo utile',
    })
  })
})

test('una bolla ferma si dice prima di tutto, ma solo se l’articolo non ha un arrivo', () => {
  const bolla = { id: 9, numero: 'LC-1622' }
  const nota = (...motivi: Motivo[]) => calcolaQuota(commessa('C26-001', '2026-12-30', motivi), oggi).nota
  expect(nota(motivo('A', 2, null), motivo('B', 3, null, bolla))).toBe('forse è arrivato: bolla LC-1622')
  expect(nota(motivo('A', 2, '2026-12-28', bolla))).toBe('')
})

describe('asse', () => {
  test('comprende le consegne passate e gli arrivi oltre l’ultima consegna', () => {
    const asse = calcolaAsse([commessa('1', '2026-12-19'), commessa('2', '2027-01-02', [motivo('A', 1, '2027-01-07')])], oggi)
    expect(scriviData(asse.inizio)).toBe('2026-12-19')
    expect(asse.giorni).toBe(20)
    expect(posizione(oggi, asse)).toBe(10)
  })

  test('senza commesse resta valido', () => {
    expect(calcolaAsse([], oggi)).toEqual({ inizio: oggi, giorni: 7 })
  })

  test('segna i lunedì, diradandoli se il periodo è lungo', () => {
    const corto = lunedi({ inizio: leggiData('2026-12-19'), giorni: 20 })
    expect(corto.map(scriviData)).toEqual(['2026-12-21', '2026-12-28', '2027-01-04'])
    const lungo = lunedi({ inizio: oggi, giorni: 120 })
    expect(lungo.length).toBeLessThanOrEqual(6)
    expect(lungo.every((d) => d.getDay() === 1)).toBe(true)
  })
})

test('il materiale unisce fabbisogni e motivi dello stesso articolo', () => {
  const fabbisogno = { descrizione: '', unita: 'pz', quantita: 5, prelevata: 1 }
  const righe = righeMateriale({
    ...commessa('C26-001', '2026-12-30', [motivo('A', 0, null), motivo('B', 2, '2026-12-28')]),
    fabbisogni: [
      { ...fabbisogno, articolo: 'B', assegnata: 2 },
      { ...fabbisogno, articolo: 'A', assegnata: 4 },
    ],
  })
  expect(righe[0]).toMatchObject({ articolo: 'B', serve: 5, pronta: 3, manca: 2, inTempo: true, testo: 'testo B' })
  expect(righe[1]).toMatchObject({ articolo: 'A', serve: 5, pronta: 5, manca: 0, inTempo: false })
})

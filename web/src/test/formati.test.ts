import { describe, expect, test } from 'vitest'
import { aggiungiGiorni, conUnita, giorniTra, leggiData, leggiQuantita, scriviData, tra } from '../formati'

describe('date', () => {
  test('la data letta resta lo stesso giorno del calendario', () => {
    const data = leggiData('2026-12-21')
    expect([data.getFullYear(), data.getMonth(), data.getDate(), data.getHours()]).toEqual([2026, 11, 21, 0])
    expect(scriviData(data)).toBe('2026-12-21')
  })

  test('i giorni si contano giusti anche a cavallo dell’ora legale e dell’anno', () => {
    expect(giorniTra(leggiData('2027-03-27'), leggiData('2027-03-29'))).toBe(2)
    expect(giorniTra(leggiData('2026-10-24'), leggiData('2026-10-26'))).toBe(2)
    expect(scriviData(aggiungiGiorni(leggiData('2026-12-30'), 3))).toBe('2027-01-02')
  })

  test('i giorni si dicono a parole', () => {
    expect([-3, -1, 0, 1, 9].map(tra)).toEqual(['3 giorni fa', 'ieri', 'oggi', 'domani', 'tra 9 giorni'])
  })
})

describe('quantità scritte a mano', () => {
  test.each([
    ['12', 12],
    [' 12,5 ', 12.5],
    ['12.5', 12.5],
    ['0,125', 0.125],
    ['1250', 1250],
  ])('%s vale %d', (testo, valore) => {
    expect(leggiQuantita(testo)).toBe(valore)
  })

  test.each(['', '0', '-3', '1.250', '1.250,5', '12 pz', '1,2345'])('«%s» si rifiuta', (testo) => {
    expect(leggiQuantita(testo)).toBeNull()
  })

  test('le quantità si mostrano all’italiana', () => {
    expect(conUnita(1250.5, 'kg')).toBe('1.250,5 kg')
  })
})

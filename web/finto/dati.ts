// Dati inventati per lavorare alle schermate senza il server vero.
// Le date sono in giorni da oggi, così le schermate restano sensate nel tempo.
import { aggiungiGiorni, conUnita, dataBreve, oggi, scriviData } from '../src/formati.ts'
import type {
  Articolo, ColoreSemaforo, DettaglioBolla, DettaglioCommessa, Eccezione, Ordine, RigaMagazzino, TipoEccezione,
} from '../src/tipi'

const fra = (giorni: number) => scriviData(aggiungiGiorni(oggi(), giorni))

const articoli: Articolo[] = [
  ['LAM-304-10', 'Lamiera AISI 304 2B 1500×3000 sp. 1 mm', 'pz'],
  ['LAM-304-15', 'Lamiera AISI 304 2B 1500×3000 sp. 1,5 mm', 'pz'],
  ['LAM-304-20', 'Lamiera AISI 304 2B 1500×3000 sp. 2 mm', 'pz'],
  ['LAM-316-20', 'Lamiera AISI 316L 2B 1500×3000 sp. 2 mm', 'pz'],
  ['LAM-316-30', 'Lamiera AISI 316L 2B 1500×3000 sp. 3 mm', 'pz'],
  ['TUB-304-40', 'Tubo quadro AISI 304 40×40×2', 'm'],
  ['TUB-304-48', 'Tubo tondo AISI 304 Ø 48,3×2', 'm'],
  ['TUB-316-33', 'Tubo tondo AISI 316L Ø 33,7×2', 'm'],
  ['PIA-304-30', 'Piatto AISI 304 30×5', 'm'],
  ['VIT-M8-20', 'Vite TE M8×20 inox A2', 'pz'],
  ['DAD-M8', 'Dado M8 inox A2', 'pz'],
  ['PIE-M12', 'Piedino regolabile M12', 'pz'],
  ['CER-316', 'Cerniera AISI 316 80 mm', 'pz'],
  ['GUA-EPDM-10', 'Guarnizione EPDM 10×5', 'm'],
  ['GUA-DN40', 'Guarnizione silicone DN40', 'pz'],
  ['FIL-308', 'Filo TIG 308L Ø 1,6', 'kg'],
].map(([codice, descrizione, unita]) => ({ codice, descrizione, unita }))

const trova = (codice: string) => articoli.find((a) => a.codice === codice)!

/** [articolo, quantità che serve, quantità pronta, fra quanti giorni arriva il resto (null = mai)] */
type Serve = [string, number, number, (number | null)?]

function commessa(id: number, cliente: string, descrizione: string, consegna: number, serve: Serve[]): DettaglioCommessa {
  let semaforo: ColoreSemaforo = 'Verde'
  const motivi = serve.map(([codice, quantita, pronta, giorni = null]) => {
    const { descrizione, unita } = trova(codice)
    const manca = quantita - pronta
    const arrivo = manca === 0 || giorni === null ? null : fra(giorni)
    let testo = `Disponibile: ${conUnita(quantita, unita)} a magazzino.`
    if (manca > 0 && arrivo && arrivo <= fra(consegna)) {
      if (semaforo === 'Verde') semaforo = 'Giallo'
      testo = `Mancano ${conUnita(manca, unita)}, in arrivo entro il ${dataBreve(arrivo)}.`
    } else if (manca > 0) {
      semaforo = 'Rosso'
      testo = `Mancano ${conUnita(manca, unita)}: ${
        arrivo ? `l'ordine arriva il ${dataBreve(arrivo)}, dopo la consegna della commessa` : 'nessun ordine in arrivo'
      }.`
    }
    return { articolo: codice, descrizione, unita, manca, arrivo, testo, bolla: null }
  })
  return {
    id, numero: `C26-${String(id).padStart(3, '0')}`, cliente, descrizione, consegna: fra(consegna),
    stato: 'Aperta', semaforo, motivi,
    fabbisogni: serve.map(([codice, quantita, pronta]) => ({
      articolo: codice, descrizione: trova(codice).descrizione, unita: trova(codice).unita,
      quantita, prelevata: 0, assegnata: pronta,
    })),
  }
}

const commesse = (): DettaglioCommessa[] => [
  commessa(101, 'Caseificio Tre Fossi', 'Vasca di raccolta siero 800 l', -2, [['LAM-316-20', 3, 1], ['TUB-316-33', 6, 6]]),
  commessa(98, 'Cantina Borgo Secco', 'Passerella con parapetto', 1, [['TUB-304-40', 36, 36], ['PIA-304-30', 18, 18], ['VIT-M8-20', 64, 64], ['DAD-M8', 64, 64]]),
  commessa(103, 'Pasticceria Zefiro', 'Tavolo da lavoro con alzatina', 3, [['LAM-304-15', 2, 2], ['TUB-304-40', 12, 12], ['PIE-M12', 4, 4]]),
  commessa(99, 'Birrificio Lupo Grigio', 'Basamento per tre fermentatori', 4, [['TUB-304-40', 48, 20, 2], ['PIE-M12', 12, 12]]),
  commessa(104, 'Conserve Orto Lungo', 'Tramoggia di carico', 6, [['LAM-304-20', 4, 0, 11], ['CER-316', 2, 2]]),
  commessa(105, 'Salumificio Val Storta', 'Carrello portateglie, 6 pezzi', 8, [['TUB-304-40', 54, 0, 2], ['VIT-M8-20', 96, 30, 5]]),
  commessa(106, 'Laboratorio Nivale', 'Lavello a due vasche su misura', 9, [['LAM-304-15', 2, 2], ['GUA-DN40', 2, 2], ['FIL-308', 0.8, 0.8]]),
  commessa(107, 'Cantina Borgo Secco', 'Scala alla marinara 4,2 m', 12, [['TUB-304-48', 22, 22], ['PIA-304-30', 9.5, 9.5]]),
  commessa(102, 'Panificio Due Ponti', 'Cappa aspirante 2400×1200', 14, [['LAM-304-10', 5, 1, 9], ['VIT-M8-20', 40, 0, 5]]),
  commessa(108, 'Caseificio Tre Fossi', 'Carter motore per agitatore', 16, [['LAM-316-20', 1, 0], ['CER-316', 4, 0], ['GUA-EPDM-10', 3, 3]]),
  commessa(109, 'Gelateria Quarto Inverno', 'Bancone espositivo', 20, [['LAM-304-15', 4, 1, 9], ['TUB-304-40', 30, 0, 2]]),
  commessa(110, 'Conserve Orto Lungo', 'Nastro di cernita, struttura', 24, [['TUB-304-40', 72, 0, 28], ['PIE-M12', 8, 0, 13]]),
  commessa(111, 'Birrificio Lupo Grigio', 'Collettore DN40 a sei vie', 27, [['TUB-316-33', 14, 8, 13], ['GUA-DN40', 12, 12]]),
  commessa(112, 'Laboratorio Nivale', 'Armadio per prodotti chimici', 34, [['LAM-316-30', 6, 0], ['CER-316', 6, 0]]),
  { ...commessa(96, 'Salumificio Val Storta', 'Griglie di scolo, 8 pezzi', 2, [['PIA-304-30', 40, 40]]), stato: 'InLavorazione', semaforo: null },
  { ...commessa(97, 'Panificio Due Ponti', 'Paraspigoli 1500 mm, 20 pezzi', 5, [['LAM-304-10', 2, 2]]), stato: 'InLavorazione', semaforo: null },
]

function ordine(numero: string, fornitore: string, giorni: number, righe: [string, number, number, number][]): Ordine {
  return {
    numero, fornitore, data: fra(giorni),
    righe: righe.map(([codice, quantita, ricevuta, consegna]) => ({
      articolo: codice, descrizione: trova(codice).descrizione, unita: trova(codice).unita, quantita, ricevuta,
      consegnaPrevista: fra(consegna), inRitardo: consegna < 0 && ricevuta < quantita,
    })),
  }
}

const ordini = (): Ordine[] => [
  ordine('OF26-231', 'Acciai Torrescura Srl', -20, [['LAM-304-10', 10, 0, 9], ['LAM-304-15', 8, 0, 9], ['LAM-304-20', 6, 0, 11]]),
  ordine('OF26-228', 'Acciai Torrescura Srl', -26, [['LAM-316-20', 4, 0, -3]]),
  ordine('OF26-233', 'Tubi Valfredda Srl', -14, [['TUB-304-40', 150, 48, 2], ['TUB-316-33', 12, 0, 13]]),
  ordine('OF26-236', 'Bulloneria Stellone Snc', -9, [['VIT-M8-20', 500, 0, 5], ['DAD-M8', 500, 200, 5]]),
  ordine('OF26-238', 'Bulloneria Stellone Snc', -6, [['PIE-M12', 40, 0, 13]]),
  ordine('OF26-234', 'Guarnizioni Lunardo Srl', -12, [['GUA-EPDM-10', 50, 25, 6], ['GUA-DN40', 40, 0, 6]]),
]

type RigaFinta = [string, string, number, string | null, [TipoEccezione, string]?]

function bolla(id: number, numero: string, fornitore: string, giorni: number, numeroOrdine: string, righe: RigaFinta[]): DettaglioBolla {
  return {
    id, numero, fornitore, data: fra(giorni), numeroOrdine,
    stato: righe.some((r) => r[4]) ? 'DaControllare' : 'Registrata',
    righe: righe.map(([codiceFornitore, descrizione, quantita, articolo, problema], i) => ({
      id: id * 10 + i, codiceFornitore, descrizione, quantita, articolo,
      unita: articolo && trova(articolo).unita,
      eccezioni: problema ? [eccezione(id * 10 + i, ...problema)] : [],
    })),
  }
}

export function eccezione(id: number, tipo: TipoEccezione, dettaglio: string): Eccezione {
  return { id, tipo, dettaglio, risolta: false, risoluzione: null }
}

const bolle = (): DettaglioBolla[] => [
  bolla(12, '2291', 'Tubi Valfredda Srl', 0, 'OF26-233', [
    ['TQ40402', 'TUBO QUADRO 40X40X2 304 SAT.', 48, 'TUB-304-40'],
    ['TT33/316', 'TUBO TONDO 33,7X2 316L', 18, 'TUB-316-33', ['QuantitaSuperiore', 'Sulla bolla ci sono 18 m, da ricevere ne restano 12.']],
    ['TT60/304', 'TUBO TONDO 60,3X2 304', 6, null, ['ArticoloSconosciuto', 'Il codice TT60/304 di questo fornitore non è collegato a nessun articolo.']],
  ]),
  bolla(11, '884/B', 'Bulloneria Stellone Snc', -1, 'OF26-236', [
    ['DM8A2', 'DADO M8 A2 UNI 5588', 200, 'DAD-M8'],
    ['RM8A2', 'ROSETTA M8 A2 UNI 6592', 200, null, ['ArticoloSconosciuto', 'Il codice RM8A2 di questo fornitore non è collegato a nessun articolo.']],
  ]),
  bolla(10, '1057', 'Guarnizioni Lunardo Srl', -4, 'OF26-234', [
    ['E1005', 'PROFILO EPDM 10X5 NERO', 25, 'GUA-EPDM-10'],
    ['CER80', 'CERNIERA 80 MM 316', 4, 'CER-316', ['NonOrdinato', 'CER-316 non è nell’ordine OF26-234.']],
  ]),
  bolla(9, '2264', 'Tubi Valfredda Srl', -6, 'OF26-233', [['TQ40402', 'TUBO QUADRO 40X40X2 304 SAT.', 48, 'TUB-304-40']]),
  bolla(8, 'A-5530', 'Acciai Torrescura Srl', -8, 'OF26-219', [
    ['304 2B 1,5', 'LAMIERA 304 2B 1500X3000X1,5', 5, 'LAM-304-15'],
    ['316L 2B 2', 'LAMIERA 316L 2B 1500X3000X2', 1, 'LAM-316-20'],
  ]),
  bolla(7, '861/B', 'Bulloneria Stellone Snc', -13, 'OF26-221', [['PRM12', 'PIEDINO REG. M12', 16, 'PIE-M12']]),
]

const magazzino: RigaMagazzino[] = (
  [
    ['LAM-304-10', 1, 5, 10], ['LAM-304-15', 5, 8, 8], ['LAM-304-20', 0, 4, 6], ['LAM-316-20', 1, 4, 4],
    ['LAM-316-30', 0, 6, 0], ['TUB-304-40', 68, 252, 102], ['TUB-304-48', 31.5, 22, 0], ['TUB-316-33', 14, 20, 12],
    ['PIA-304-30', 44, 27.5, 0], ['VIT-M8-20', 94, 200, 500], ['DAD-M8', 1240, 64, 300], ['PIE-M12', 16, 24, 40],
    ['CER-316', 2, 12, 0], ['GUA-EPDM-10', 28, 3, 25], ['GUA-DN40', 14, 14, 40], ['FIL-308', 6.4, 0.8, 0],
  ] as [string, number, number, number][]
).map(([codice, giacenza, impegnata, inArrivo]) => ({
  articolo: codice, descrizione: trova(codice).descrizione, unita: trova(codice).unita, giacenza, impegnata, inArrivo,
}))

/** Una copia nuova dei dati, da modificare liberamente. */
export const creaDati = () => ({ articoli, commesse: commesse(), ordini: ordini(), bolle: bolle(), magazzino })

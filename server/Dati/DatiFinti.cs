using CommessaPronta.Regole;
using Microsoft.EntityFrameworkCore;

namespace CommessaPronta.Dati;

/// <summary>
/// I dati della demo: azienda, clienti e fornitori sono inventati. Le date sono giorni contati da oggi,
/// cosi' tra un mese ci sono ancora commesse in consegna e ordini in ritardo.
/// </summary>
public static class DatiFinti
{
    private const string Montelvo = "Acciai Montelvo Srl";
    private const string Corvalta = "Lamiere Corvalta Spa";
    private const string Rivaldo = "Tubificio Rivaldo Spa";
    private const string Sanzeno = "Viteria Sanzeno Srl";
    private const string Belfiume = "Guarnizioni Belfiume Snc";
    private const string Ostregna = "Forniture Ostregna Srl";

    // Codice, descrizione, unita', giacenza iniziale, fornitore abituale e suo codice
    private static readonly (string Codice, string Descrizione, UnitaMisura Unita, decimal Giacenza, string Fornitore, string CodiceFornitore)[] Articoli =
    [
        ("LAM-304-10", "Lamiera AISI 304 2B 1000x2000 sp. 1,0", UnitaMisura.pz, 4, Montelvo, "AM304-1020-10"),
        ("LAM-304-15", "Lamiera AISI 304 2B 1000x2000 sp. 1,5", UnitaMisura.pz, 6, Montelvo, "AM304-1020-15"),
        ("LAM-304-20", "Lamiera AISI 304 2B 1250x2500 sp. 2,0", UnitaMisura.pz, 2, Montelvo, "AM304-1225-20"),
        ("LAM-304-30", "Lamiera AISI 304 2B 1250x2500 sp. 3,0", UnitaMisura.pz, 1, Montelvo, "AM304-1225-30"),
        ("LAM-304-50", "Lamiera AISI 304 1D 1500x3000 sp. 5,0", UnitaMisura.pz, 2, Montelvo, "AM304-1530-50"),
        ("LAM-304-F8", "Lamiera forata AISI 304 R8 T12 sp. 1,5", UnitaMisura.pz, 1, Corvalta, "FOR304R8T12"),
        ("LAM-316-15", "Lamiera AISI 316L 2B 1000x2000 sp. 1,5", UnitaMisura.pz, 6, Corvalta, "316L15X1020"),
        ("LAM-316-20", "Lamiera AISI 316L 2B 1250x2500 sp. 2,0", UnitaMisura.pz, 3, Corvalta, "316L20X1225"),
        ("LAM-316-30", "Lamiera AISI 316L 2B 1250x2500 sp. 3,0", UnitaMisura.pz, 0, Corvalta, "316L30X1225"),
        ("TUB-T33", "Tubo tondo AISI 304 33,7x2", UnitaMisura.m, 36, Rivaldo, "TR-T337-304"),
        ("TUB-T42", "Tubo tondo AISI 304 42,4x2", UnitaMisura.m, 48, Rivaldo, "TR-T424-304"),
        ("TUB-T42-316", "Tubo tondo AISI 316L 42,4x2", UnitaMisura.m, 12, Rivaldo, "TR-T424-316"),
        ("TUB-T48", "Tubo tondo AISI 304 48,3x2", UnitaMisura.m, 18, Rivaldo, "TR-T483-304"),
        ("TUB-Q30", "Tubo quadro AISI 304 30x30x1,5", UnitaMisura.m, 36, Rivaldo, "TR-Q3015"),
        ("TUB-Q40", "Tubo quadro AISI 304 40x40x2", UnitaMisura.m, 42, Rivaldo, "TR-Q4020"),
        ("TUB-R60", "Tubo rettangolare AISI 304 60x30x2", UnitaMisura.m, 24, Rivaldo, "TR-R6030"),
        ("PIA-40", "Piatto AISI 304 40x5", UnitaMisura.m, 30, Rivaldo, "TR-P4005"),
        ("TON-12", "Tondo pieno AISI 304 diam. 12", UnitaMisura.m, 24, Rivaldo, "TR-B12"),
        ("CUR-42", "Curva 90° a saldare AISI 304 42,4x2", UnitaMisura.pz, 4, Ostregna, "OS-C90-424"),
        ("FLA-32", "Flangia piana AISI 304 DN 32 PN 16", UnitaMisura.pz, 8, Ostregna, "OS-FP-32"),
        ("FIL-308-16", "Bacchette TIG ER308L diam. 1,6", UnitaMisura.kg, 2.5m, Ostregna, "OS-TIG308-16"),
        ("VIT-M6-16", "Vite TE M6x16 A2", UnitaMisura.pz, 300, Sanzeno, "933A2-0616"),
        ("VIT-M8-20", "Vite TE M8x20 A2", UnitaMisura.pz, 250, Sanzeno, "933A2-0820"),
        ("VIT-M8-40", "Vite TE M8x40 A4", UnitaMisura.pz, 300, Sanzeno, "933A4-0840"),
        ("VIT-M10-30", "Vite TE M10x30 A2", UnitaMisura.pz, 240, Sanzeno, "933A2-1030"),
        ("DAD-M8", "Dado autobloccante M8 A2", UnitaMisura.pz, 400, Sanzeno, "985A2-08"),
        ("RON-M8", "Rondella piana M8 A2", UnitaMisura.pz, 200, Sanzeno, "125A2-08"),
        ("PIE-M10", "Piedino regolabile inox M10 diam. 80", UnitaMisura.pz, 4, Sanzeno, "PR80-M10"),
        ("GUA-EPDM-10", "Guarnizione EPDM a U per bordo 10 mm", UnitaMisura.m, 10, Belfiume, "GB/EP-U10"),
        ("GUA-CLAMP-40", "Guarnizione clamp in silicone DN 40", UnitaMisura.pz, 0, Belfiume, "GB/CL-S40"),
    ];

    // Giorni alla consegna, stato, cliente, lavoro, materiale. Accanto a quelle aperte, il semaforo atteso.
    private static readonly (int Consegna, StatoCommessa Stato, string Cliente, string Descrizione, (string Articolo, decimal Quantita)[] Materiale)[] Commesse =
    [
        (-18, StatoCommessa.Chiusa, "Caseificio Valdoro", "Tavolo di sgocciolamento", [("LAM-304-15", 4), ("TUB-Q40", 12), ("PIE-M10", 4)]),
        (3, StatoCommessa.InLavorazione, "Birrificio Tre Ruote", "Basamento per pompa di travaso", [("TUB-Q40", 18), ("LAM-304-30", 2), ("PIE-M10", 4), ("VIT-M8-20", 40)]),
        (5, StatoCommessa.InLavorazione, "Cantina Poggioalto", "Passerella di ispezione serbatoi", [("LAM-304-F8", 3), ("TUB-T42", 24), ("TUB-Q40", 12)]),
        // Verde
        (4, StatoCommessa.Aperta, "Pasticceria Lume", "Banco di lavoro 2400x700", [("LAM-304-15", 3), ("TUB-Q40", 14.4m), ("PIE-M10", 4), ("VIT-M6-16", 60)]),
        // Verde
        (6, StatoCommessa.Aperta, "Molino Santelmo", "Tramoggia da 300 litri", [("LAM-304-20", 4), ("FLA-32", 2), ("FIL-308-16", 1.5m)]),
        // Rosso: ordine in ritardo. La bolla e' arrivata ma ha un codice sconosciuto: associandolo diventa verde.
        (7, StatoCommessa.Aperta, "Conserve Altariva", "Vasca di lavaggio verdure", [("LAM-316-20", 6), ("GUA-EPDM-10", 8.5m)]),
        // Giallo
        (9, StatoCommessa.Aperta, "Cantina Poggioalto", "Collettore di travaso DN 40", [("TUB-T42-316", 18), ("GUA-CLAMP-40", 6)]),
        // Verde
        (10, StatoCommessa.Aperta, "Birrificio Tre Ruote", "Scala a quattro gradini", [("LAM-304-30", 1), ("TUB-T33", 15), ("VIT-M8-20", 48), ("DAD-M8", 48), ("RON-M8", 96)]),
        // Rosso: nessun ordine
        (12, StatoCommessa.Aperta, "Vivai Roncalto", "Carrelli porta vasi", [("TON-12", 30), ("TUB-Q30", 24)]),
        // Giallo
        (14, StatoCommessa.Aperta, "Caseificio Valdoro", "Carter di protezione nastro", [("LAM-304-10", 20), ("VIT-M6-16", 120)]),
        // Verde
        (16, StatoCommessa.Aperta, "Pasticceria Lume", "Mensole e paraschizzi", [("LAM-304-15", 5), ("VIT-M6-16", 80)]),
        // Rosso: il materiale arriva dopo la consegna
        (18, StatoCommessa.Aperta, "Molino Santelmo", "Canale di scarico farine", [("LAM-304-50", 5), ("TUB-T48", 6)]),
        // Giallo
        (21, StatoCommessa.Aperta, "Conserve Altariva", "Telaio per etichettatrice", [("TUB-R60", 40), ("PIA-40", 10)]),
        // Rosso: il tubo lo prendono prima i carrelli porta vasi
        (25, StatoCommessa.Aperta, "Vivai Roncalto", "Cancello scorrevole", [("TUB-Q30", 48), ("PIA-40", 6)]),
    ];

    // Numero progressivo, fornitore, giorno dell'ordine, righe con giorno di consegna previsto
    private static readonly (int Numero, string Fornitore, int Data, (string Articolo, decimal Quantita, int Consegna)[] Righe)[] Ordini =
    [
        (101, Montelvo, -75, [("LAM-304-10", 10, -60), ("LAM-304-15", 12, -60)]),
        (102, Rivaldo, -70, [("TUB-Q40", 36, -55), ("TUB-Q30", 24, -55)]),
        (103, Sanzeno, -62, [("VIT-M6-16", 500, -50), ("VIT-M8-20", 400, -50), ("DAD-M8", 500, -50), ("RON-M8", 1000, -50)]),
        (104, Belfiume, -55, [("GUA-EPDM-10", 25, -42), ("GUA-CLAMP-40", 20, -42)]),
        (105, Ostregna, -48, [("FIL-308-16", 10, -38), ("CUR-42", 12, -38)]),
        (106, Corvalta, -40, [("LAM-316-15", 8, -21), ("LAM-304-F8", 6, 3)]),
        (107, Montelvo, -32, [("LAM-304-20", 10, -15), ("LAM-304-30", 4, -15)]),
        (108, Sanzeno, -28, [("PIE-M10", 40, -12)]),
        (109, Rivaldo, -25, [("TUB-T33", 24, 2)]),
        (110, Corvalta, -20, [("LAM-316-20", 6, -2)]),
        (111, Sanzeno, -18, [("VIT-M8-40", 200, 1), ("DAD-M8", 300, 1)]),
        (112, Rivaldo, -15, [("TUB-T42-316", 12, 5)]),
        (113, Ostregna, -14, [("CUR-42", 10, 2), ("FLA-32", 8, 2)]),
        (114, Montelvo, -12, [("LAM-304-10", 10, 8)]),
        (115, Rivaldo, -10, [("TUB-R60", 30, 12)]),
        (116, Montelvo, -9, [("LAM-304-50", 4, 24)]),
        (117, Rivaldo, -7, [("TUB-Q30", 6, 15)]),
        (118, Belfiume, -6, [("GUA-EPDM-10", 50, 9)]),
        (119, Corvalta, -4, [("LAM-316-30", 4, 20)]),
        (120, Ostregna, -2, [("FIL-308-16", 15.5m, 11)]),
    ];

    // Numero, ordine, giorno, righe con il codice scritto dal fornitore. Le ultime quattro hanno eccezioni.
    private static readonly (string Numero, int Ordine, int Data, (string Codice, decimal Quantita)[] Righe)[] Bolle =
    [
        ("2208", 101, -61, [("AM304-1020-10", 10), ("AM304-1020-15", 12)]),
        ("R/3391", 102, -56, [("TR-Q4020", 36), ("TR-Q3015", 24)]),
        ("71540", 103, -50, [("933A2-0616", 500), ("933A2-0820", 400), ("985A2-08", 500), ("125A2-08", 1000)]),
        ("412", 104, -43, [("GB/EP-U10", 25), ("GB/CL-S40", 20)]),
        ("DDT-0877", 105, -38, [("OS-TIG308-16", 10), ("OS-C90-424", 12)]),
        ("LC-1504", 106, -22, [("316L15X1020", 8), ("FOR304R8T12", 4)]),
        ("2371", 107, -16, [("AM304-1225-20", 10), ("AM304-1225-30", 4)]),
        ("72016", 108, -13, [("PR80-M10", 24)]),
        // ArticoloSconosciuto: il fornitore ha cambiato codice alla LAM-316-20
        ("LC-1622", 110, -1, [("316L2B-20-1225", 6)]),
        // NonOrdinato: le viti M10x30 non sono nell'ordine
        ("72233", 111, -1, [("933A4-0840", 200), ("985A2-08", 300), ("933A2-1030", 100)]),
        // QuantitaSuperiore: ordinati 12 metri, arrivati 18
        ("R/3578", 112, 0, [("TR-T424-316", 18)]),
        // Due eccezioni: curve in piu' e un codice sconosciuto
        ("DDT-0963", 113, -2, [("OS-C90-424", 12), ("OS-FLG-DN32", 8)]),
    ];

    // I due codici che la demo non conosce: la descrizione e' l'indizio per associarli all'articolo giusto.
    private static readonly Dictionary<string, string> CodiciSconosciuti = new()
    {
        ["316L2B-20-1225"] = "Lamiera inox 316L 2B 2,0x1250x2500",
        ["OS-FLG-DN32"] = "Flangia inox DN32 PN16",
    };

    /// <summary>Cancella tutto e rimette i dati iniziali, in una transazione: chi legge vede il prima o il dopo.</summary>
    public static async Task Ripristina(Archivio db, DateOnly oggi)
    {
        await using var transazione = await db.Database.BeginTransactionAsync();
        await Svuota(db);
        await Inserisci(db, oggi);
        await transazione.CommitAsync();
    }

    /// <summary>Prima le tabelle che puntano ad altre, altrimenti le chiavi esterne lo impediscono.</summary>
    public static async Task Svuota(Archivio db)
    {
        await db.Movimenti.ExecuteDeleteAsync();
        await db.Eccezioni.ExecuteDeleteAsync();
        await db.RigheBolla.ExecuteDeleteAsync();
        await db.Bolle.ExecuteDeleteAsync();
        await db.RigheOrdine.ExecuteDeleteAsync();
        await db.OrdiniFornitore.ExecuteDeleteAsync();
        await db.Fabbisogni.ExecuteDeleteAsync();
        await db.Commesse.ExecuteDeleteAsync();
        await db.CodiciFornitore.ExecuteDeleteAsync();
        await db.Fornitori.ExecuteDeleteAsync();
        await db.Articoli.ExecuteDeleteAsync();
    }

    private static async Task Inserisci(Archivio db, DateOnly oggi)
    {
        var anno = oggi.ToString("yy");
        var fornitori = Articoli.Select(a => a.Fornitore).Distinct()
            .ToDictionary(nome => nome, nome => new Fornitore { RagioneSociale = nome });
        var articoli = Articoli
            .ToDictionary(a => a.Codice, a => new Articolo { Codice = a.Codice, Descrizione = a.Descrizione, UnitaMisura = a.Unita });

        db.Articoli.AddRange(articoli.Values);
        db.CodiciFornitore.AddRange(Articoli.Select(a => new CodiceArticoloFornitore
        {
            Fornitore = fornitori[a.Fornitore], CodiceFornitore = a.CodiceFornitore, Articolo = articoli[a.Codice],
        }));
        db.Movimenti.AddRange(Articoli.Where(a => a.Giacenza > 0).Select(a => new Movimento
        {
            Articolo = articoli[a.Codice], Quantita = a.Giacenza, Causale = Causale.GiacenzaIniziale,
            Riferimento = "Inventario", Quando = Mattina(Giorno(oggi, -90)),
        }));

        for (var i = 0; i < Commesse.Length; i++)
        {
            var c = Commesse[i];
            var numero = $"C{anno}-{i + 1:000}";
            var avviata = c.Stato != StatoCommessa.Aperta;
            db.Commesse.Add(new Commessa
            {
                Numero = numero, Cliente = c.Cliente, Descrizione = c.Descrizione,
                Consegna = Giorno(oggi, c.Consegna), Stato = c.Stato,
                Fabbisogni = c.Materiale.Select(m => new Fabbisogno
                {
                    Articolo = articoli[m.Articolo], Quantita = m.Quantita, Prelevata = avviata ? m.Quantita : 0,
                }).ToList(),
            });
            if (avviata)
                db.Movimenti.AddRange(c.Materiale.Select(m => new Movimento
                {
                    Articolo = articoli[m.Articolo], Quantita = -m.Quantita, Causale = Causale.Prelievo,
                    Riferimento = $"Commessa {numero}", Quando = Mattina(Giorno(oggi, Math.Min(c.Consegna, 0) - 7)),
                }));
        }

        var ordini = Ordini.ToDictionary(o => o.Numero, o => new OrdineFornitore
        {
            Numero = $"F{anno}-{o.Numero}", Fornitore = fornitori[o.Fornitore], Data = Giorno(oggi, o.Data),
            Righe = o.Righe.Select(r => new RigaOrdine
            {
                Articolo = articoli[r.Articolo], Quantita = r.Quantita, ConsegnaPrevista = Giorno(oggi, r.Consegna),
            }).ToList(),
        });
        db.OrdiniFornitore.AddRange(ordini.Values);
        await db.SaveChangesAsync(); // da qui gli articoli hanno un Id, che serve al riscontro

        // Le bolle passano dal riscontro vero: quantita' ricevute, movimenti ed eccezioni nascono dalle regole.
        foreach (var b in Bolle)
        {
            var ordine = ordini[b.Ordine];
            var codici = Articoli.Where(a => a.Fornitore == ordine.Fornitore.RagioneSociale)
                .ToDictionary(a => a.CodiceFornitore, a => articoli[a.Codice]);
            var bolla = new Bolla
            {
                Numero = b.Numero, Fornitore = ordine.Fornitore, Data = Giorno(oggi, b.Data), NumeroOrdine = ordine.Numero,
                Righe = b.Righe.Select(r => new RigaBolla
                {
                    CodiceFornitore = r.Codice, Quantita = r.Quantita,
                    Descrizione = codici.GetValueOrDefault(r.Codice)?.Descrizione ?? CodiciSconosciuti[r.Codice],
                }).ToList(),
            };
            db.Bolle.Add(bolla);

            var movimenti = Riscontro.Esegui(bolla, ordine, codici);
            movimenti.ForEach(m => m.Quando = Mattina(bolla.Data));
            db.Movimenti.AddRange(movimenti);
        }
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Conta i giorni da oggi ed evita sabati e domeniche: le date future slittano al lunedi', quelle passate
    /// tornano al venerdi', cosi' una data passata resta passata.
    /// </summary>
    private static DateOnly Giorno(DateOnly oggi, int giorni)
    {
        var data = oggi.AddDays(giorni);
        while (giorni != 0 && data.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            data = data.AddDays(Math.Sign(giorni));
        return data;
    }

    private static DateTime Mattina(DateOnly giorno) => giorno.ToDateTime(new TimeOnly(8, 0), DateTimeKind.Utc);
}

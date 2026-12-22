using CommessaPronta.Dati;

namespace CommessaPronta.Test;

/// <summary>Pochi dati, uguali per tutti i test: due articoli e un fornitore che li chiama a modo suo.</summary>
public static class Esempi
{
    public static readonly DateOnly Oggi = DateOnly.FromDateTime(DateTime.Today);

    public static Articolo Lamiera() => new() { Id = 1, Codice = "LAMIERA", Descrizione = "Lamiera 2 mm", UnitaMisura = UnitaMisura.pz };
    public static Articolo Tubo() => new() { Id = 2, Codice = "TUBO", Descrizione = "Tubo 40x40", UnitaMisura = UnitaMisura.m };

    public static Commessa Commessa(string numero, int consegnaTraGiorni, params (Articolo Articolo, decimal Quantita)[] materiale) => new()
    {
        Id = numero.GetHashCode(), Numero = numero, Cliente = "Cliente", Descrizione = "Lavoro",
        Consegna = Oggi.AddDays(consegnaTraGiorni),
        Fabbisogni = materiale
            .Select(m => new Fabbisogno { Articolo = m.Articolo, ArticoloId = m.Articolo.Id, Quantita = m.Quantita }).ToList(),
    };

    public static OrdineFornitore Ordine(string numero, params (Articolo Articolo, decimal Quantita, int ArrivoTraGiorni)[] righe)
    {
        var ordine = new OrdineFornitore { Numero = numero, Data = Oggi.AddDays(-20) };
        ordine.Righe.AddRange(righe.Select(r => new RigaOrdine
        {
            Ordine = ordine, Articolo = r.Articolo, ArticoloId = r.Articolo.Id,
            Quantita = r.Quantita, ConsegnaPrevista = Oggi.AddDays(r.ArrivoTraGiorni),
        }));
        return ordine;
    }

    /// <summary>
    /// Nel database: 10 lamiere e 12,5 metri di tubo ordinati a «Ferro Srl» con l'ordine ORD-1, in arrivo tra
    /// 5 giorni; la commessa C-1 che li usa tutti, in consegna tra 10. Magazzino vuoto.
    /// </summary>
    public static async Task Inserisci(Archivio db)
    {
        await DatiFinti.Svuota(db);
        var (lamiera, tubo) = (Lamiera(), Tubo());
        lamiera.Id = tubo.Id = 0; // gli Id li assegna il database
        var ferro = new Fornitore { RagioneSociale = "Ferro Srl" };
        var ordine = Ordine("ORD-1", (lamiera, 10, 5), (tubo, 12.5m, 5));
        ordine.Fornitore = ferro;
        var commessa = Commessa("C-1", 10, (lamiera, 10), (tubo, 12.5m));
        commessa.Id = 0;

        db.AddRange(ordine, commessa,
            new Fornitore { RagioneSociale = "Altro Fornitore Spa" },
            new CodiceArticoloFornitore { Fornitore = ferro, CodiceFornitore = "FE-LAM", Articolo = lamiera },
            new CodiceArticoloFornitore { Fornitore = ferro, CodiceFornitore = "FE-TUB", Articolo = tubo });
        await db.SaveChangesAsync();
    }
}

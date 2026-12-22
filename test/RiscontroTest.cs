using CommessaPronta.Dati;
using CommessaPronta.Regole;
using static CommessaPronta.Test.Esempi;

namespace CommessaPronta.Test;

public class RiscontroTest
{
    private static readonly Articolo L = Lamiera();
    private static readonly Articolo T = Tubo();
    private static readonly Dictionary<string, Articolo> Codici = new() { ["FE-LAM"] = L, ["FE-TUB"] = T };

    private readonly OrdineFornitore ordine = Ordine("ORD-1", (L, 10, 5));

    private static Bolla Bolla(params (string Codice, decimal Quantita)[] righe) => new()
    {
        Numero = "1", Data = Oggi, NumeroOrdine = "ORD-1",
        Righe = righe.Select(r => new RigaBolla { CodiceFornitore = r.Codice, Descrizione = "", Quantita = r.Quantita }).ToList(),
    };

    private static void Risolvi(Bolla bolla, Azione azione)
    {
        var eccezione = bolla.Righe.SelectMany(r => r.Eccezioni).Single(e => !e.Risolta);
        eccezione.Risolta = true;
        eccezione.Risoluzione = azione;
    }

    [Fact]
    public void Una_bolla_giusta_si_registra_da_sola()
    {
        var bolla = Bolla(("FE-LAM", 10));

        var movimento = Assert.Single(Riscontro.Esegui(bolla, ordine, Codici));

        Assert.Equal(StatoBolla.Registrata, bolla.Stato);
        Assert.Equal(10, ordine.Righe[0].QuantitaRicevuta);
        Assert.Equal((L, 10m, Causale.Carico), (movimento.Articolo, movimento.Quantita, movimento.Causale));
    }

    [Fact]
    public void Una_consegna_parziale_e_normale()
    {
        Riscontro.Esegui(Bolla(("FE-LAM", 4)), ordine, Codici);
        var seconda = Bolla(("FE-LAM", 6));
        Riscontro.Esegui(seconda, ordine, Codici);

        Assert.Equal(StatoBolla.Registrata, seconda.Stato);
        Assert.Equal(10, ordine.Righe[0].QuantitaRicevuta);
    }

    [Theory]
    [InlineData("CODICE-MAI-VISTO", 1, TipoEccezione.ArticoloSconosciuto)]
    [InlineData("FE-TUB", 1, TipoEccezione.NonOrdinato)]
    [InlineData("FE-LAM", 10.001, TipoEccezione.QuantitaSuperiore)]
    public void Quello_che_non_torna_ferma_la_bolla(string codice, decimal quantita, TipoEccezione atteso)
    {
        var bolla = Bolla((codice, quantita));

        Assert.Empty(Riscontro.Esegui(bolla, ordine, Codici));

        Assert.Equal(StatoBolla.DaControllare, bolla.Stato);
        Assert.Equal(atteso, Assert.Single(bolla.Righe[0].Eccezioni).Tipo);
        Assert.Equal(0, ordine.Righe[0].QuantitaRicevuta);
    }

    [Fact]
    public void Se_l_ordine_non_esiste_ogni_riga_e_non_ordinata()
    {
        var bolla = Bolla(("FE-LAM", 1), ("FE-TUB", 1));

        Riscontro.Esegui(bolla, ordine: null, Codici);

        Assert.All(bolla.Righe, r => Assert.Equal(TipoEccezione.NonOrdinato, Assert.Single(r.Eccezioni).Tipo));
    }

    [Fact]
    public void Due_righe_con_lo_stesso_articolo_si_sommano()
    {
        var bolla = Bolla(("FE-LAM", 6), ("FE-LAM", 6));

        Riscontro.Esegui(bolla, ordine, Codici);

        Assert.Empty(bolla.Righe[0].Eccezioni);
        Assert.Equal("LAMIERA: arrivati 6 pz, da ricevere 4 pz.", Assert.Single(bolla.Righe[1].Eccezioni).Dettaglio);
    }

    [Fact]
    public void Accetta_carica_tutto_quello_che_e_arrivato()
    {
        var bolla = Bolla(("FE-LAM", 12));
        Riscontro.Esegui(bolla, ordine, Codici);
        Risolvi(bolla, Azione.Accetta);

        Assert.Equal(12, Assert.Single(Riscontro.Esegui(bolla, ordine, Codici)).Quantita);
        Assert.Equal(12, ordine.Righe[0].QuantitaRicevuta);
    }

    [Fact]
    public void Scarta_lascia_fuori_la_riga_e_carica_le_altre()
    {
        var bolla = Bolla(("FE-LAM", 3), ("FE-TUB", 5));
        Riscontro.Esegui(bolla, ordine, Codici);
        Risolvi(bolla, Azione.Scarta);

        Assert.Equal(L, Assert.Single(Riscontro.Esegui(bolla, ordine, Codici)).Articolo);
        Assert.Equal(StatoBolla.Registrata, bolla.Stato);
    }

    [Fact]
    public void Scartando_la_riga_in_piu_l_altra_torna_a_posto_da_sola()
    {
        // Dodici lamiere su dieci: finche' la prima riga conta, per la seconda non resta niente da ricevere.
        var bolla = Bolla(("FE-LAM", 12), ("FE-LAM", 4));
        Riscontro.Esegui(bolla, ordine, Codici);
        Assert.Equal("LAMIERA: arrivati 4 pz, da ricevere 0 pz.", bolla.Righe[1].Eccezioni[0].Dettaglio);

        (bolla.Righe[0].Eccezioni[0].Risolta, bolla.Righe[0].Eccezioni[0].Risoluzione) = (true, Azione.Scarta);

        Assert.Equal(4, Assert.Single(Riscontro.Esegui(bolla, ordine, Codici)).Quantita);
        var chiusa = Assert.Single(bolla.Righe[1].Eccezioni);
        Assert.Equal((true, null), (chiusa.Risolta, chiusa.Risoluzione));
        Assert.Equal(StatoBolla.Registrata, bolla.Stato);
    }

    [Fact]
    public void Dopo_Associa_la_riga_si_ricontrolla()
    {
        var bolla = Bolla(("CODICE-MAI-VISTO", 11));
        Riscontro.Esegui(bolla, ordine, Codici);
        bolla.Righe[0].Articolo = L;
        Risolvi(bolla, Azione.Associa);

        Assert.Empty(Riscontro.Esegui(bolla, ordine, Codici));

        Assert.Equal([TipoEccezione.ArticoloSconosciuto, TipoEccezione.QuantitaSuperiore], bolla.Righe[0].Eccezioni.Select(e => e.Tipo));
        Assert.Equal(StatoBolla.DaControllare, bolla.Stato);
    }

    [Fact]
    public void Una_riga_buona_si_ricontrolla_se_intanto_e_arrivata_un_altra_bolla()
    {
        var ferma = Bolla(("FE-LAM", 10), ("CODICE-MAI-VISTO", 1));
        Riscontro.Esegui(ferma, ordine, Codici);
        Riscontro.Esegui(Bolla(("FE-LAM", 10)), ordine, Codici);
        Risolvi(ferma, Azione.Scarta);

        Assert.Empty(Riscontro.Esegui(ferma, ordine, Codici));

        Assert.Equal(TipoEccezione.QuantitaSuperiore, Assert.Single(ferma.Righe[0].Eccezioni).Tipo);
        Assert.Equal(10, ordine.Righe[0].QuantitaRicevuta);
    }
}

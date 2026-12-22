using CommessaPronta.Dati;
using CommessaPronta.Regole;

namespace CommessaPronta.Test;

public class BolleFermeTest
{
    private static readonly Articolo Lamiera = Esempi.Lamiera(), Tubo = Esempi.Tubo();
    private readonly OrdineFornitore ordine = Esempi.Ordine("ORD-1", (Lamiera, 10, -2), (Tubo, 6, 5));

    private static Bolla Bolla(int id, string numeroOrdine, params Articolo?[] articoli) => new()
    {
        Id = id, Numero = $"B-{id}", NumeroOrdine = numeroOrdine, Data = Esempi.Oggi,
        Righe = articoli.Select(a => new RigaBolla { CodiceFornitore = "X", Descrizione = "", ArticoloId = a?.Id }).ToList(),
    };

    private string? Trova(Articolo articolo, params Bolla[] ferme) => BolleFerme.Cerca(articolo.Id, ferme, ordine.Righe)?.Numero;

    [Fact]
    public void Un_codice_sconosciuto_dello_stesso_ordine_puo_essere_l_articolo_che_manca() =>
        Assert.Equal("B-1", Trova(Lamiera, Bolla(1, "ORD-1", (Articolo?)null)));

    [Fact]
    public void Una_riga_riconosciuta_vale_solo_per_il_suo_articolo()
    {
        var bolla = Bolla(1, "ORD-1", Tubo);
        Assert.Equal("B-1", Trova(Tubo, bolla));
        Assert.Null(Trova(Lamiera, bolla));
    }

    [Fact]
    public void Una_bolla_di_un_altro_ordine_o_senza_ordine_non_c_entra() =>
        Assert.Null(Trova(Lamiera, Bolla(1, "ORD-2", Lamiera), Bolla(2, "", Lamiera)));

    [Fact]
    public void Lo_stesso_numero_d_ordine_di_un_altro_fornitore_non_c_entra()
    {
        var bolla = Bolla(1, "ORD-1", Lamiera);
        bolla.FornitoreId = 99;
        Assert.Null(Trova(Lamiera, bolla));
    }

    [Fact]
    public void Se_l_articolo_e_gia_arrivato_tutto_la_bolla_non_serve()
    {
        ordine.Righe[0].QuantitaRicevuta = 10;
        Assert.Null(Trova(Lamiera, Bolla(1, "ORD-1", Lamiera)));
    }

    [Fact]
    public void Una_riga_scartata_non_porta_materiale()
    {
        var bolla = Bolla(1, "ORD-1", Lamiera);
        bolla.Righe[0].Eccezioni.Add(new Eccezione { Dettaglio = "", Risolta = true, Risoluzione = Azione.Scarta });
        Assert.Null(Trova(Lamiera, bolla));
    }

    [Fact]
    public void Tra_due_bolle_si_guarda_prima_la_piu_vecchia()
    {
        var vecchia = Bolla(2, "ORD-1", Lamiera);
        vecchia.Data = Esempi.Oggi.AddDays(-1);
        Assert.Equal("B-2", Trova(Lamiera, Bolla(1, "ORD-1", Lamiera), vecchia));
    }
}

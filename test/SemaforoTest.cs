using CommessaPronta.Dati;
using CommessaPronta.Regole;
using static CommessaPronta.Test.Esempi;

namespace CommessaPronta.Test;

public class SemaforoTest
{
    private static readonly Articolo L = Lamiera();
    private static readonly Articolo T = Tubo();

    private static Esito Calcola(Commessa commessa, decimal giacenza, params OrdineFornitore[] ordini) =>
        Calcola([commessa], giacenza, ordini)[commessa.Id];

    private static Dictionary<int, Esito> Calcola(Commessa[] commesse, decimal giacenza, params OrdineFornitore[] ordini) =>
        Semaforo.Calcola(commesse, new() { [L.Id] = giacenza }, ordini.SelectMany(o => o.Righe), Oggi);

    [Fact]
    public void Verde_se_la_giacenza_copre_tutto()
    {
        var esito = Calcola(Commessa("C-1", 10, (L, 5)), giacenza: 5);

        Assert.Equal(Colore.Verde, esito.Semaforo);
        Assert.Equal(5, esito.Assegnate[L.Id]);
        Assert.Equal("Disponibile: 5 pz a magazzino.", Assert.Single(esito.Motivi).Testo);
    }

    [Theory]
    [InlineData(5, Colore.Giallo)]   // arriva prima della consegna
    [InlineData(10, Colore.Giallo)]  // arriva il giorno stesso
    [InlineData(11, Colore.Rosso)]   // arriva il giorno dopo
    [InlineData(0, Colore.Giallo)]   // previsto oggi: non e' ancora in ritardo
    [InlineData(-1, Colore.Rosso)]   // previsto ieri: in ritardo, non ci si puo' contare
    public void Quello_che_manca_deve_arrivare_in_tempo(int arrivoTraGiorni, Colore atteso)
    {
        var esito = Calcola(Commessa("C-1", 10, (L, 5)), giacenza: 2, Ordine("ORD-1", (L, 3, arrivoTraGiorni)));

        Assert.Equal(atteso, esito.Semaforo);
        Assert.Equal(3, esito.Motivi[0].Manca);
    }

    [Fact]
    public void Il_giallo_dice_quando_arriva_l_ultimo_pezzo_che_serve()
    {
        var esito = Calcola(Commessa("C-1", 10, (L, 5)), giacenza: 0,
            Ordine("ORD-2", (L, 4, 7)), Ordine("ORD-1", (L, 2, 3)), Ordine("ORD-3", (L, 9, 9)));

        Assert.Equal(Colore.Giallo, esito.Semaforo);
        Assert.Equal(Oggi.AddDays(7), esito.Motivi[0].Arrivo);
    }

    [Fact]
    public void Un_arrivo_che_copre_solo_una_parte_non_basta()
    {
        var esito = Calcola(Commessa("C-1", 10, (L, 5)), giacenza: 1, Ordine("ORD-1", (L, 3, 5)));

        Assert.Equal(Colore.Rosso, esito.Semaforo);
        Assert.Equal("Mancano 4 pz, di cui 1 pz senza un arrivo utile: gli arrivi previsti non bastano per tutte le commesse.",
            esito.Motivi[0].Testo);
    }

    [Fact]
    public void Quello_che_e_gia_stato_ricevuto_non_e_piu_in_arrivo()
    {
        var ordine = Ordine("ORD-1", (L, 5, 3));
        ordine.Righe[0].QuantitaRicevuta = 4;

        Assert.Equal(Colore.Rosso, Calcola(Commessa("C-1", 10, (L, 5)), giacenza: 0, ordine).Semaforo);
    }

    [Theory]
    [InlineData(15, 3)] // un ordine solo, che basta
    [InlineData(20, 1)] // il primo ne porta uno: gli altri due arrivano con il secondo ordine
    public void Se_arriva_dopo_la_consegna_conta_il_giorno_dell_ultimo_pezzo(int atteso, decimal nelPrimoOrdine)
    {
        var esito = Calcola(Commessa("C-1", 10, (L, 3)), giacenza: 0,
            Ordine("ORD-1", (L, nelPrimoOrdine, 15)), Ordine("ORD-2", (L, 5, 20)));

        Assert.Equal(Colore.Rosso, esito.Semaforo);
        Assert.Equal(Oggi.AddDays(atteso), esito.Motivi[0].Arrivo);
    }

    [Fact]
    public void Se_neanche_dopo_la_consegna_arriva_tutto_non_si_promette_una_data()
    {
        var esito = Calcola(Commessa("C-1", 10, (L, 3)), giacenza: 0, Ordine("ORD-1", (L, 1, 15)));

        Assert.Null(esito.Motivi[0].Arrivo);
        Assert.EndsWith("non bastano per tutte le commesse.", esito.Motivi[0].Testo);
    }

    [Theory]
    [InlineData(4, true)]
    [InlineData(5, false)] // arrivato tutto: la data passata non conta piu'
    public void E_in_ritardo_solo_un_ordine_che_aspetta_ancora_qualcosa(decimal ricevuta, bool atteso)
    {
        var riga = Ordine("ORD-1", (L, 5, -1)).Righe[0];
        riga.QuantitaRicevuta = ricevuta;

        Assert.Equal(atteso, riga.InRitardo(Oggi));
    }

    [Fact]
    public void Il_materiale_gia_prelevato_non_serve_piu()
    {
        var commessa = Commessa("C-1", 10, (T, 14.4m));
        commessa.Fabbisogni[0].Prelevata = 12;

        Assert.Equal("Mancano 2,4 m: nessun ordine in arrivo.", Calcola(commessa, giacenza: 0).Motivi[0].Testo);
    }

    [Fact]
    public void Basta_un_articolo_rosso_per_fermare_la_commessa_e_il_motivo_c_e_per_ogni_articolo()
    {
        var esito = Calcola(Commessa("C-1", 10, (L, 5), (T, 2.5m)), giacenza: 5);

        Assert.Equal(Colore.Rosso, esito.Semaforo);
        Assert.Equal(["LAMIERA", "TUBO"], esito.Motivi.Select(m => m.Articolo));
        Assert.Equal("Mancano 2,5 m: nessun ordine in arrivo.", esito.Motivi[1].Testo);
    }

    [Fact]
    public void La_commessa_piu_urgente_prende_il_materiale_prima()
    {
        var tranquilla = Commessa("C-1", 20, (L, 5));
        var urgente = Commessa("C-2", 3, (L, 5));

        var esiti = Calcola([tranquilla, urgente], giacenza: 7);

        Assert.Equal(Colore.Verde, esiti[urgente.Id].Semaforo);
        Assert.Equal(Colore.Rosso, esiti[tranquilla.Id].Semaforo);
        Assert.Equal(3, esiti[tranquilla.Id].Motivi[0].Manca);
    }

    [Fact]
    public void La_priorita_vale_anche_per_gli_arrivi()
    {
        var tranquilla = Commessa("C-1", 20, (L, 5));
        var urgente = Commessa("C-2", 10, (L, 5));

        var esiti = Calcola([tranquilla, urgente], giacenza: 0, Ordine("ORD-1", (L, 5, 3)));

        Assert.Equal(Colore.Giallo, esiti[urgente.Id].Semaforo);
        Assert.Equal(Colore.Rosso, esiti[tranquilla.Id].Semaforo);
    }

    [Fact]
    public void A_parita_di_consegna_decide_il_numero()
    {
        var seconda = Commessa("C-2", 10, (L, 5));
        var prima = Commessa("C-1", 10, (L, 5));

        var esiti = Calcola([seconda, prima], giacenza: 5);

        Assert.Equal(Colore.Verde, esiti[prima.Id].Semaforo);
        Assert.Equal(Colore.Rosso, esiti[seconda.Id].Semaforo);
    }

    [Fact]
    public void Una_commessa_gia_in_lavorazione_non_impegna_altro_materiale()
    {
        var inLavorazione = Commessa("C-1", 1, (L, 5));
        inLavorazione.Stato = StatoCommessa.InLavorazione;
        var aperta = Commessa("C-2", 10, (L, 5));

        var esiti = Calcola([inLavorazione, aperta], giacenza: 5);

        Assert.Equal(Colore.Verde, esiti[aperta.Id].Semaforo);
        Assert.False(esiti.ContainsKey(inLavorazione.Id));
    }
}

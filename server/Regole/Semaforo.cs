using CommessaPronta.Dati;

namespace CommessaPronta.Regole;

public enum Colore { Verde, Giallo, Rosso }

/// <param name="Bolla">Una bolla da controllare che forse porta già questo articolo: vedi BolleFerme.cs.</param>
public record Motivo(
    string Articolo, string Descrizione, decimal Manca, UnitaMisura Unita, DateOnly? Arrivo, string Testo,
    BollaFerma? Bolla = null);

/// <param name="Assegnate">Per ogni articolo (Id), la giacenza messa da parte per questa commessa.</param>
public record Esito(Colore Semaforo, List<Motivo> Motivi, Dictionary<int, decimal> Assegnate);

/// <summary>Dice quali commesse aperte possono partire. Non legge il database: riceve i dati gia' caricati.</summary>
public static class Semaforo
{
    /// <returns>L'esito di ogni commessa aperta, per Id.</returns>
    public static Dictionary<int, Esito> Calcola(
        IEnumerable<Commessa> commesse, Dictionary<int, decimal> giacenze, IEnumerable<RigaOrdine> righeOrdine, DateOnly oggi)
    {
        // Copie di lavoro: scalano man mano che il materiale viene assegnato.
        var libera = new Dictionary<int, decimal>(giacenze);
        var inArrivo = righeOrdine.Where(r => r.DaRicevere > 0).ToDictionary(r => r, r => r.DaRicevere);
        var esiti = new Dictionary<int, Esito>();

        // L'ordine del ciclo e' la priorita': chi consegna prima prende il materiale prima.
        var aperte = commesse.Where(c => c.Stato == StatoCommessa.Aperta)
            .OrderBy(c => c.Consegna).ThenBy(c => c.Numero, StringComparer.Ordinal);

        foreach (var commessa in aperte)
        {
            var colore = Colore.Verde;
            var motivi = new List<Motivo>();
            var assegnate = new Dictionary<int, decimal>();

            foreach (var fabbisogno in commessa.Fabbisogni)
            {
                var articolo = fabbisogno.Articolo;

                // 1. Si prende dalla giacenza quello che c'e'.
                var serve = fabbisogno.Quantita - fabbisogno.Prelevata;
                var disponibile = libera.GetValueOrDefault(articolo.Id);
                var assegnata = Math.Min(serve, disponibile);
                libera[articolo.Id] = disponibile - assegnata;
                assegnate[articolo.Id] = assegnata;
                var manca = serve - assegnata;

                // 2. Il resto si cerca negli arrivi utili: non in ritardo ed entro la consegna, dal piu' vicino.
                var arrivi = inArrivo.Keys.Where(r => r.ArticoloId == articolo.Id).OrderBy(r => r.ConsegnaPrevista).ToList();
                var scoperta = manca;
                DateOnly? arrivo = null;
                foreach (var riga in arrivi.Where(r => !r.InRitardo(oggi) && r.ConsegnaPrevista <= commessa.Consegna))
                {
                    var presa = Math.Min(scoperta, inArrivo[riga]);
                    if (presa == 0) continue;
                    inArrivo[riga] -= presa;
                    scoperta -= presa;
                    arrivo = riga.ConsegnaPrevista;
                }

                // 3. Colore e motivo dell'articolo. Per la commessa vale il peggiore.
                var coloreArticolo = Colore.Verde;
                var testo = $"Disponibile: {Testo.Quantita(serve, articolo)} a magazzino.";
                if (scoperta > 0)
                {
                    coloreArticolo = Colore.Rosso;
                    (arrivo, testo) = SpiegaRosso(commessa, articolo, manca, scoperta, arrivi, oggi);
                }
                else if (manca > 0)
                {
                    coloreArticolo = Colore.Giallo;
                    testo = $"{Testo.Manca(manca, articolo)}, in arrivo entro il {Testo.Data(arrivo!.Value)}.";
                }

                motivi.Add(new Motivo(articolo.Codice, articolo.Descrizione, manca, articolo.UnitaMisura, arrivo, testo));
                if (coloreArticolo > colore) colore = coloreArticolo;
            }

            esiti[commessa.Id] = new Esito(colore, motivi, assegnate);
        }
        return esiti;
    }

    private static (DateOnly? Arrivo, string Testo) SpiegaRosso(
        Commessa commessa, Articolo articolo, decimal manca, decimal scoperta, List<RigaOrdine> arrivi, DateOnly oggi)
    {
        var inizio = Testo.Manca(manca, articolo);
        if (scoperta < manca)
            inizio += $", di cui {Testo.Quantita(scoperta, articolo)} senza un arrivo utile";

        if (arrivi.Count == 0)
            return (null, $"{inizio}: nessun ordine in arrivo.");

        if (arrivi.FirstOrDefault(r => r.InRitardo(oggi)) is { } ritardo)
            return (null, $"{inizio}: l'ordine {ritardo.Ordine.Numero} è in ritardo, " +
                          $"era previsto il {Testo.Data(ritardo.ConsegnaPrevista)}.");

        // Dopo la consegna conta il giorno in cui arriva l'ultimo pezzo che manca, non il primo arrivo.
        var restano = scoperta;
        foreach (var tardi in arrivi.Where(r => r.ConsegnaPrevista > commessa.Consegna))
        {
            restano -= tardi.DaRicevere;
            if (restano <= 0)
                return (tardi.ConsegnaPrevista, $"{inizio}: l'ordine {tardi.Ordine.Numero} arriva " +
                                                $"il {Testo.Data(tardi.ConsegnaPrevista)}, dopo la consegna della commessa.");
        }

        return (null, $"{inizio}: gli arrivi previsti non bastano per tutte le commesse.");
    }
}

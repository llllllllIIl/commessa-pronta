using CommessaPronta.Dati;
using CommessaPronta.Regole;
using Microsoft.EntityFrameworkCore;

namespace CommessaPronta.Api;

public static class CommesseApi
{
    public static void Mappa(RouteGroupBuilder api)
    {
        api.MapGet("/commesse", Elenco);
        api.MapGet("/commesse/{id:int}", Dettaglio);
        api.MapPost("/commesse/{id:int}/avvia", Avvia);
    }

    private static async Task<IResult> Elenco(Archivio db)
    {
        var (commesse, esiti) = await LeggiConSemaforo(db);
        return Results.Ok(commesse.Select(c =>
        {
            // Solo le commesse aperte hanno un semaforo: le altre hanno gia' il loro materiale.
            var esito = esiti.GetValueOrDefault(c.Id);
            return new
            {
                c.Id, c.Numero, c.Cliente, c.Descrizione, c.Consegna, c.Stato,
                esito?.Semaforo,
                Motivi = esito?.Motivi ?? [],
            };
        }));
    }

    private static async Task<IResult> Dettaglio(int id, Archivio db)
    {
        // Si calcolano tutte: il semaforo di una commessa dipende da quelle piu' urgenti.
        var (commesse, esiti) = await LeggiConSemaforo(db);
        var commessa = commesse.FirstOrDefault(c => c.Id == id);
        if (commessa is null) return Errore.NonTrovato("Commessa non trovata.");

        var esito = esiti.GetValueOrDefault(id);
        return Results.Ok(new
        {
            commessa.Id, commessa.Numero, commessa.Cliente, commessa.Descrizione, commessa.Consegna, commessa.Stato,
            esito?.Semaforo,
            Motivi = esito?.Motivi ?? [],
            Fabbisogni = commessa.Fabbisogni.Select(f => new
            {
                Articolo = f.Articolo.Codice,
                f.Articolo.Descrizione,
                Unita = f.Articolo.UnitaMisura,
                f.Quantita,
                f.Prelevata,
                Assegnata = esito?.Assegnate[f.ArticoloId] ?? 0,
            }),
        });
    }

    /// <summary>Mette la commessa in lavorazione e scarica il materiale dal magazzino.</summary>
    private static async Task<IResult> Avvia(int id, Archivio db)
    {
        var (commesse, esiti) = await LeggiConSemaforo(db);
        var commessa = commesse.FirstOrDefault(c => c.Id == id);
        if (commessa is null) return Errore.NonTrovato("Commessa non trovata.");
        if (commessa.Stato != StatoCommessa.Aperta)
            return Errore.Conflitto($"La commessa {commessa.Numero} è già stata avviata.");

        var esito = esiti[id];
        if (esito.Semaforo != Colore.Verde)
            return Errore.Conflitto($"La commessa {commessa.Numero} non può partire. " +
                                    string.Join(" ", esito.Motivi.Where(m => m.Manca > 0).Select(m => $"{m.Articolo}: {m.Testo}")));

        commessa.Stato = StatoCommessa.InLavorazione;
        foreach (var fabbisogno in commessa.Fabbisogni.Where(f => f.Quantita > f.Prelevata))
        {
            db.Movimenti.Add(new Movimento
            {
                ArticoloId = fabbisogno.ArticoloId,
                Quantita = fabbisogno.Prelevata - fabbisogno.Quantita,
                Causale = Causale.Prelievo,
                Riferimento = $"Commessa {commessa.Numero}",
            });
            fabbisogno.Prelevata = fabbisogno.Quantita;
        }

        // Un solo SaveChanges e' una sola transazione: stato, prelievi e movimenti si salvano insieme o per niente.
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<(List<Commessa>, Dictionary<int, Esito>)> LeggiConSemaforo(Archivio db)
    {
        // Le commesse vanno lette prima delle giacenze. Se in mezzo qualcuno ne avvia una, qui risulta ancora
        // aperta e con meno materiale: al peggio esce un rosso di troppo, mai un verde sbagliato.
        var commesse = await db.Commesse
            .Include(c => c.Fabbisogni.OrderBy(f => f.Id)).ThenInclude(f => f.Articolo)
            .ToListAsync();
        var giacenze = await db.LeggiGiacenze();
        var righeOrdine = await db.RigheOrdine.Include(r => r.Ordine).ToListAsync();

        var ferme = await db.Bolle.Where(b => b.Stato == StatoBolla.DaControllare && b.NumeroOrdine != "")
            .Include(b => b.Righe).ThenInclude(r => r.Eccezioni)
            .AsSplitQuery() // due elenchi uno dentro l'altro: con una query sola le righe si ripeterebbero
            .ToListAsync();

        var esiti = Semaforo.Calcola(commesse, giacenze, righeOrdine, DateOnly.FromDateTime(DateTime.Today));
        foreach (var commessa in commesse.Where(c => esiti.ContainsKey(c.Id)))
        {
            // Il semaforo scrive un motivo per ogni fabbisogno, nello stesso ordine.
            var motivi = esiti[commessa.Id].Motivi;
            for (var i = 0; i < motivi.Count; i++)
                if (motivi[i].Manca > 0)
                    motivi[i] = motivi[i] with { Bolla = BolleFerme.Cerca(commessa.Fabbisogni[i].ArticoloId, ferme, righeOrdine) };
        }

        var ordinate = commesse.OrderBy(c => c.Consegna).ThenBy(c => c.Numero, StringComparer.Ordinal).ToList();
        return (ordinate, esiti);
    }
}

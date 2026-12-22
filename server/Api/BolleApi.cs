using CommessaPronta.Dati;
using CommessaPronta.Regole;
using Microsoft.EntityFrameworkCore;

namespace CommessaPronta.Api;

// I campi sono tutti facoltativi per C#: cosi' chi ne dimentica uno riceve un messaggio che dice quale.
public record NuovaBolla(string? Numero, string? Fornitore, DateOnly? Data, string? NumeroOrdine, List<NuovaRiga?>? Righe);
public record NuovaRiga(string? CodiceFornitore, string? Descrizione, decimal? Quantita);
public record Risoluzione(Azione? Azione, string? Articolo, bool RicordaCodice = false);

public static class BolleApi
{
    private const int MassimoRighe = 200;
    private const int MassimoCaratteri = 200; // la lunghezza delle colonne in Archivio.cs

    public static void Mappa(RouteGroupBuilder api)
    {
        api.MapGet("/bolle", Elenco);
        api.MapGet("/bolle/{id:int}", Dettaglio);
        api.MapPost("/bolle", Ricevi);
        api.MapPost("/eccezioni/{id:int}/risolvi", Risolvi);
    }

    private static async Task<IResult> Elenco(Archivio db, StatoBolla? stato) =>
        Results.Ok(await db.Bolle
            .Where(b => stato == null || b.Stato == stato)
            .OrderByDescending(b => b.Data).ThenByDescending(b => b.Id)
            .Select(b => new
            {
                b.Id, b.Numero, Fornitore = b.Fornitore.RagioneSociale, b.Data, b.NumeroOrdine, b.Stato,
                Righe = b.Righe.Count,
                EccezioniAperte = b.Righe.SelectMany(r => r.Eccezioni).Count(e => !e.Risolta),
            })
            .ToListAsync());

    private static async Task<IResult> Dettaglio(int id, Archivio db)
    {
        var bolla = await LeggiBolla(db, id);
        if (bolla is null) return Errore.NonTrovato("Bolla non trovata.");

        return Results.Ok(new
        {
            bolla.Id, bolla.Numero, Fornitore = bolla.Fornitore.RagioneSociale, bolla.Data, bolla.NumeroOrdine, bolla.Stato,
            Righe = bolla.Righe.Select(r => new
            {
                r.Id, r.CodiceFornitore, r.Descrizione, r.Quantita,
                Articolo = r.Articolo?.Codice,
                Unita = r.Articolo?.UnitaMisura,
                Eccezioni = r.Eccezioni.Select(e => new { e.Id, e.Tipo, e.Dettaglio, e.Risolta, e.Risoluzione }),
            }),
        });
    }

    private static async Task<IResult> Ricevi(NuovaBolla dati, Archivio db)
    {
        if (CercaErrore(dati) is { } errore) return Errore.NonValido(errore);

        // SQL Server ignora le maiuscole nei confronti e SQLite no: i codici si salvano sempre maiuscoli,
        // e il nome del fornitore si confronta in C#.
        var numero = Codice(dati.Numero);
        var data = dati.Data!.Value;
        var fornitori = await db.Fornitori.ToListAsync();
        var fornitore = fornitori.FirstOrDefault(f =>
            f.RagioneSociale.Equals(dati.Fornitore!.Trim(), StringComparison.OrdinalIgnoreCase));
        if (fornitore is null) return Errore.NonValido($"Il fornitore «{dati.Fornitore!.Trim()}» non è in anagrafica.");

        if (await db.Bolle.AnyAsync(b => b.FornitoreId == fornitore.Id && b.Numero == numero && b.Anno == data.Year))
            return Errore.Conflitto($"La bolla {numero} di {fornitore.RagioneSociale} è già stata inserita.");

        var bolla = new Bolla
        {
            Numero = numero,
            Fornitore = fornitore,
            Data = data,
            NumeroOrdine = Codice(dati.NumeroOrdine),
            Righe = dati.Righe!.Select(r => new RigaBolla
            {
                CodiceFornitore = Codice(r!.CodiceFornitore),
                Descrizione = r.Descrizione?.Trim() ?? "",
                Quantita = r.Quantita!.Value,
            }).ToList(),
        };
        db.Bolle.Add(bolla);
        await RiscontraESalva(db, bolla);

        return Results.Created($"/api/bolle/{bolla.Id}", new
        {
            bolla.Id,
            bolla.Stato,
            Eccezioni = bolla.Righe.SelectMany(r => r.Eccezioni).Select(e => new { e.Id, e.Tipo, e.Dettaglio }),
        });
    }

    private static async Task<IResult> Risolvi(int id, Risoluzione scelta, Archivio db)
    {
        var bollaId = await db.Eccezioni.Where(e => e.Id == id).Select(e => (int?)e.RigaBolla.BollaId).FirstOrDefaultAsync();
        if (bollaId is null) return Errore.NonTrovato("Eccezione non trovata.");

        var bolla = (await LeggiBolla(db, bollaId.Value))!;
        var riga = bolla.Righe.First(r => r.Eccezioni.Any(e => e.Id == id));
        var eccezione = riga.Eccezioni.First(e => e.Id == id);
        if (eccezione.Risolta) return Errore.Conflitto("Questa eccezione è già stata risolta.");

        switch (scelta.Azione)
        {
            case null:
                return Errore.NonValido("Indica l'azione: Accetta, Scarta oppure Associa.");

            case Azione.Accetta when riga.Articolo is null:
                return Errore.NonValido("Non si può accettare un articolo sconosciuto: usa Associa e indica quale articolo è.");

            case Azione.Associa:
                var codice = Codice(scelta.Articolo);
                var articolo = await db.Articoli.FirstOrDefaultAsync(a => a.Codice == codice);
                if (articolo is null) return Errore.NonValido("Per associare serve il codice di un articolo esistente.");
                riga.Articolo = articolo;
                if (scelta.RicordaCodice)
                {
                    await RicordaCodice(db, bolla.Fornitore, riga.CodiceFornitore, articolo);
                    // Vale da subito, anche per le altre righe ferme di questa bolla con lo stesso codice.
                    foreach (var altra in bolla.Righe.Where(r => r.HaEccezioniAperte && r.CodiceFornitore == riga.CodiceFornitore))
                        altra.Articolo = articolo;
                }
                break;
        }

        eccezione.Risolta = true;
        eccezione.Risoluzione = scelta.Azione;
        bolla.Versione++;
        await RiscontraESalva(db, bolla);
        return Results.NoContent();
    }

    private static async Task RiscontraESalva(Archivio db, Bolla bolla)
    {
        var ordine = await db.OrdiniFornitore.Include(o => o.Righe)
            .FirstOrDefaultAsync(o => o.Numero == bolla.NumeroOrdine && o.FornitoreId == bolla.Fornitore.Id);
        var articoliPerCodice = await db.CodiciFornitore.Include(c => c.Articolo)
            .Where(c => c.FornitoreId == bolla.Fornitore.Id)
            .ToDictionaryAsync(c => c.CodiceFornitore, c => c.Articolo);

        db.Movimenti.AddRange(Riscontro.Esegui(bolla, ordine, articoliPerCodice));

        // Un solo SaveChanges e' una sola transazione: bolla, eccezioni, quantita' ricevute e movimenti
        // si salvano insieme o per niente.
        await db.SaveChangesAsync();
    }

    private static async Task RicordaCodice(Archivio db, Fornitore fornitore, string codiceFornitore, Articolo articolo)
    {
        var noto = await db.CodiciFornitore.FindAsync(fornitore.Id, codiceFornitore);
        if (noto is null)
            db.CodiciFornitore.Add(new CodiceArticoloFornitore
                { Fornitore = fornitore, CodiceFornitore = codiceFornitore, Articolo = articolo });
        else
            noto.Articolo = articolo;
    }

    private static Task<Bolla?> LeggiBolla(Archivio db, int id) =>
        db.Bolle
            .Include(b => b.Fornitore)
            .Include(b => b.Righe.OrderBy(r => r.Id)).ThenInclude(r => r.Articolo)
            .Include(b => b.Righe).ThenInclude(r => r.Eccezioni.OrderBy(e => e.Id))
            .AsSplitQuery() // due elenchi annidati: due query piccole invece di una con le righe ripetute
            .FirstOrDefaultAsync(b => b.Id == id);

    private static string Codice(string? testo) => testo?.Trim().ToUpperInvariant() ?? "";

    private static string? CercaErrore(NuovaBolla dati)
    {
        if (string.IsNullOrWhiteSpace(dati.Numero)) return "Manca il numero della bolla.";
        if (string.IsNullOrWhiteSpace(dati.Fornitore)) return "Manca il fornitore.";
        if (dati.Data is null) return "Manca la data della bolla.";
        if (dati.Righe is null || dati.Righe.Count == 0) return "La bolla non ha righe.";
        if (dati.Righe.Count > MassimoRighe) return $"La bolla ha più di {MassimoRighe} righe.";
        if (TroppoLungo(dati.Numero) || TroppoLungo(dati.NumeroOrdine)) return $"I numeri possono avere al massimo {MassimoCaratteri} caratteri.";

        for (var i = 0; i < dati.Righe.Count; i++)
        {
            var riga = dati.Righe[i];
            if (string.IsNullOrWhiteSpace(riga?.CodiceFornitore)) return $"Riga {i + 1}: manca il codice del fornitore.";
            if (TroppoLungo(riga.CodiceFornitore) || TroppoLungo(riga.Descrizione)) return $"Riga {i + 1}: testo più lungo di {MassimoCaratteri} caratteri.";
            if (riga.Quantita is not (> 0 and <= 1_000_000)) return $"Riga {i + 1}: la quantità deve essere maggiore di zero e al massimo 1000000.";
            if (decimal.Round(riga.Quantita.Value, 3) != riga.Quantita) return $"Riga {i + 1}: la quantità può avere al massimo tre decimali.";
        }
        return null;
    }

    private static bool TroppoLungo(string? testo) => testo?.Length > MassimoCaratteri;
}

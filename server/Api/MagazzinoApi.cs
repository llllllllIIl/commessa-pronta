using CommessaPronta.Dati;
using Microsoft.EntityFrameworkCore;

namespace CommessaPronta.Api;

public static class MagazzinoApi
{
    public static void Mappa(RouteGroupBuilder api)
    {
        api.MapGet("/magazzino", async (Archivio db) => await Magazzino.Leggi(db));
        api.MapGet("/articoli", Articoli);
        api.MapGet("/ordini", Ordini);
    }

    private static async Task<IResult> Articoli(Archivio db) =>
        Results.Ok(await db.Articoli.OrderBy(a => a.Codice)
            .Select(a => new { a.Codice, a.Descrizione, Unita = a.UnitaMisura })
            .ToListAsync());

    private static async Task<IResult> Ordini(Archivio db)
    {
        var oggi = DateOnly.FromDateTime(DateTime.Today);
        var ordini = await db.OrdiniFornitore
            .Include(o => o.Fornitore)
            .Include(o => o.Righe.OrderBy(r => r.Id)).ThenInclude(r => r.Articolo)
            .OrderByDescending(o => o.Data).ThenByDescending(o => o.Id)
            .ToListAsync();

        return Results.Ok(ordini.Select(o => new
        {
            o.Numero,
            Fornitore = o.Fornitore.RagioneSociale,
            o.Data,
            Righe = o.Righe.Select(r => new
            {
                Articolo = r.Articolo.Codice,
                r.Articolo.Descrizione,
                Unita = r.Articolo.UnitaMisura,
                r.Quantita,
                Ricevuta = r.QuantitaRicevuta,
                r.ConsegnaPrevista,
                InRitardo = r.InRitardo(oggi),
            }),
        }));
    }
}

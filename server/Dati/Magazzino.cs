using Microsoft.EntityFrameworkCore;

namespace CommessaPronta.Dati;

public record RigaMagazzino(
    string Articolo, string Descrizione, string Unita, decimal Giacenza, decimal Impegnata, decimal InArrivo);

public static class Magazzino
{
    // Tre sottoquery e non tre JOIN: unendo movimenti, fabbisogni e righe d'ordine nella stessa SELECT
    // ogni movimento si ripeterebbe per ogni fabbisogno, e le somme verrebbero gonfiate.
    // Usa solo SQL comune a SQLite e SQL Server. Le quantita' sono in millesimi (vedi InMillesimi).
    private const string Query = """
        SELECT a.Codice AS Articolo,
               a.Descrizione,
               a.UnitaMisura AS Unita,
               COALESCE((SELECT SUM(m.Quantita)
                         FROM Movimenti m
                         WHERE m.ArticoloId = a.Id), 0) AS Giacenza,
               COALESCE((SELECT SUM(f.Quantita - f.Prelevata)
                         FROM Fabbisogni f
                         JOIN Commesse c ON c.Id = f.CommessaId
                         WHERE f.ArticoloId = a.Id AND c.Stato = 'Aperta'), 0) AS Impegnata,
               COALESCE((SELECT SUM(r.Quantita - r.QuantitaRicevuta)
                         FROM RigheOrdine r
                         WHERE r.ArticoloId = a.Id AND r.Quantita > r.QuantitaRicevuta), 0) AS InArrivo
        FROM Articoli a
        ORDER BY a.Codice
        """;

    private record RigaInMillesimi(
        string Articolo, string Descrizione, string Unita, long Giacenza, long Impegnata, long InArrivo);

    public static async Task<List<RigaMagazzino>> Leggi(Archivio db)
    {
        var righe = await db.Database.SqlQueryRaw<RigaInMillesimi>(Query).ToListAsync();
        return righe
            .Select(r => new RigaMagazzino(r.Articolo, r.Descrizione, r.Unita,
                r.Giacenza / 1000m, r.Impegnata / 1000m, r.InArrivo / 1000m))
            .ToList();
    }
}

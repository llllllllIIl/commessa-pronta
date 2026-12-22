using CommessaPronta.Dati;
using Microsoft.EntityFrameworkCore;

namespace CommessaPronta.Test;

/// <summary>Quello che deve garantire il database, uguale su SQLite e su SQL Server.</summary>
public class ArchivioTest(ServerDiProva server) : IClassFixture<ServerDiProva>, IAsyncLifetime
{
    public Task InitializeAsync() => server.Con(Esempi.Inserisci);
    public Task DisposeAsync() => Task.CompletedTask;

    private static Bolla NuovaBolla(Archivio db, string numero, DateOnly data) => new()
    {
        Numero = numero, Data = data, NumeroOrdine = "ORD-1", Fornitore = db.Fornitori.Single(f => f.RagioneSociale == "Ferro Srl"),
        Righe = [new RigaBolla { CodiceFornitore = "FE-LAM", Descrizione = "", Quantita = 10 }],
    };

    [Fact]
    public async Task I_test_girano_sul_database_richiesto()
    {
        // Cosi' in GitHub Actions il secondo giro non puo' passare per sbaglio su SQLite.
        var atteso = string.IsNullOrEmpty(Environment.GetEnvironmentVariable("COMMESSA_SQLSERVER")) ? "Sqlite" : "SqlServer";

        Assert.EndsWith(atteso, await server.Con(db => Task.FromResult(db.Database.ProviderName!)));
    }

    [Fact]
    public async Task Le_somme_dei_decimali_sono_esatte()
    {
        await server.Con(async db =>
        {
            var tubo = await db.Articoli.SingleAsync(a => a.Codice == "TUBO");
            for (var i = 0; i < 10; i++)
                db.Movimenti.Add(new Movimento { Articolo = tubo, Quantita = 0.1m, Riferimento = "prova" });
            db.Movimenti.Add(new Movimento { Articolo = tubo, Quantita = -0.999m, Riferimento = "prova" });
            await db.SaveChangesAsync();

            // Con numeri in virgola mobile il risultato sarebbe 0,00099999...
            Assert.Equal(0.001m, (await db.LeggiGiacenze())[tubo.Id]);
            Assert.Equal(0.001m, (await Magazzino.Leggi(db)).Single(r => r.Articolo == "TUBO").Giacenza);
        });
    }

    [Fact]
    public async Task Il_database_ordina_le_quantita_come_numeri_e_non_come_testo()
    {
        var quantita = await server.Con(async db =>
        {
            var tubo = await db.Articoli.SingleAsync(a => a.Codice == "TUBO");
            db.Movimenti.AddRange(new[] { 10m, 9m, 2.5m, 100m }
                .Select(q => new Movimento { Articolo = tubo, Quantita = q, Riferimento = "prova" }));
            await db.SaveChangesAsync();
            return await db.Movimenti.Where(m => m.Quantita > 2.4m).OrderBy(m => m.Quantita).Select(m => m.Quantita).ToListAsync();
        });

        Assert.Equal([2.5m, 9m, 10m, 100m], quantita);
    }

    [Fact]
    public async Task Lo_stesso_numero_di_bolla_e_ammesso_solo_in_un_anno_diverso()
    {
        await server.Con(async db =>
        {
            db.Bolle.Add(NuovaBolla(db, "1", new DateOnly(2026, 12, 31)));
            db.Bolle.Add(NuovaBolla(db, "1", new DateOnly(2027, 1, 1)));
            await db.SaveChangesAsync();
        });

        await server.Con(async db =>
        {
            db.Bolle.Add(NuovaBolla(db, "1", new DateOnly(2026, 1, 1)));
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        });
    }

    [Fact]
    public async Task La_query_del_magazzino_non_moltiplica_le_righe()
    {
        await server.Con(async db =>
        {
            // Piu' movimenti, piu' commesse e piu' ordini sullo stesso articolo: con tre JOIN le somme si gonfierebbero.
            var lamiera = await db.Articoli.SingleAsync(a => a.Codice == "LAMIERA");
            db.Movimenti.Add(new Movimento { Articolo = lamiera, Quantita = 5, Riferimento = "prova" });
            db.Movimenti.Add(new Movimento { Articolo = lamiera, Quantita = -2, Riferimento = "prova" });
            var altra = Esempi.Commessa("C-2", 12, (lamiera, 4));
            altra.Id = 0;
            var chiusa = Esempi.Commessa("C-3", 1, (lamiera, 100));
            (chiusa.Id, chiusa.Stato) = (0, StatoCommessa.Chiusa);
            var ordine = Esempi.Ordine("ORD-2", (lamiera, 7, 8));
            ordine.Fornitore = await db.Fornitori.FirstAsync();
            ordine.Righe[0].QuantitaRicevuta = 1;
            db.AddRange(altra, chiusa, ordine);
            await db.SaveChangesAsync();

            var riga = (await Magazzino.Leggi(db)).Single(r => r.Articolo == "LAMIERA");

            Assert.Equal(new RigaMagazzino("LAMIERA", "Lamiera 2 mm", "pz", Giacenza: 3, Impegnata: 14, InArrivo: 16), riga);
        });
    }
}

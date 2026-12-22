using System.Net;
using System.Net.Http.Json;
using CommessaPronta.Dati;
using Microsoft.EntityFrameworkCore;

namespace CommessaPronta.Test;

public class TransazioneTest(ServerDiProva server) : IClassFixture<ServerDiProva>
{
    [Fact]
    public async Task Se_il_database_si_rompe_a_meta_non_resta_niente()
    {
        var client = server.CreateClient();
        await server.Con(Esempi.Inserisci);
        await server.Con(async db =>
        {
            foreach (var (codice, quantita, causale) in new[] { ("LAMIERA", 10m, Causale.GiacenzaIniziale), ("TUBO", 12.5m, Causale.Carico) })
                db.Movimenti.Add(new Movimento
                {
                    Articolo = await db.Articoli.SingleAsync(a => a.Codice == codice), Quantita = quantita, Causale = causale, Riferimento = "prova",
                });
            await db.SaveChangesAsync();
            // Il guasto: da qui due movimenti con la stessa causale non possono stare insieme, quindi chi ne
            // scrive due si ferma quando il resto (bolla, quantita' ricevute, stato) e' gia' stato scritto.
            await db.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX Guasto ON Movimenti (Causale)");
        });
        var commessa = await server.Con(db => db.Commesse.Select(c => c.Id).SingleAsync());

        var bolla = await client.PostAsJsonAsync("/api/bolle", new
        {
            numero = "1", fornitore = "Ferro Srl", data = Esempi.Oggi, numeroOrdine = "ORD-1",
            righe = new[] { new { codiceFornitore = "FE-LAM", quantita = 1 }, new { codiceFornitore = "FE-TUB", quantita = 1 } },
        });
        var avvio = await client.PostAsync($"/api/commesse/{commessa}/avvia", null);

        Assert.Equal((HttpStatusCode.InternalServerError, HttpStatusCode.InternalServerError), (bolla.StatusCode, avvio.StatusCode));
        await server.Con(async db =>
        {
            Assert.Equal(0, await db.Bolle.CountAsync());
            Assert.Equal(0, await db.RigheBolla.CountAsync());
            Assert.All(await db.RigheOrdine.ToListAsync(), r => Assert.Equal(0, r.QuantitaRicevuta));
            Assert.Equal(StatoCommessa.Aperta, (await db.Commesse.SingleAsync()).Stato);
            Assert.All(await db.Fabbisogni.ToListAsync(), f => Assert.Equal(0, f.Prelevata));
            Assert.Equal(2, await db.Movimenti.CountAsync());
        });
    }
}

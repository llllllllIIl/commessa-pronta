using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using CommessaPronta.Dati;
using CommessaPronta.Regole;
using Microsoft.EntityFrameworkCore;

namespace CommessaPronta.Test;

public class DatiFintiTest(ServerDiProva server) : IClassFixture<ServerDiProva>
{
    // Le date saltano i fine settimana: la demo deve reggere qualunque giorno della settimana la si avvii.
    public static TheoryData<int> SetteGiorni => [0, 1, 2, 3, 4, 5, 6];

    [Theory]
    [MemberData(nameof(SetteGiorni))]
    public async Task La_demo_ha_i_numeri_promessi_in_qualunque_giorno(int traGiorni)
    {
        var oggi = Esempi.Oggi.AddDays(traGiorni);
        await server.Con(async db =>
        {
            await DatiFinti.Ripristina(db, oggi);

            Assert.Equal((30, 6, 14, 20, 12), (await db.Articoli.CountAsync(), await db.Fornitori.CountAsync(),
                await db.Commesse.CountAsync(), await db.OrdiniFornitore.CountAsync(), await db.Bolle.CountAsync()));
            Assert.Equal(4, await db.Bolle.CountAsync(b => b.Stato == StatoBolla.DaControllare));

            var commesse = await db.Commesse.Include(c => c.Fabbisogni).ThenInclude(f => f.Articolo).ToListAsync();
            var esiti = Semaforo.Calcola(commesse, await db.LeggiGiacenze(), await db.RigheOrdine.Include(r => r.Ordine).ToListAsync(), oggi);
            Assert.Equal((4, 3, 4), (Conta(Colore.Verde), Conta(Colore.Giallo), Conta(Colore.Rosso)));
            Assert.All((await db.LeggiGiacenze()).Values, giacenza => Assert.True(giacenza >= 0));

            int Conta(Colore colore) => esiti.Values.Count(e => e.Semaforo == colore);
        });
    }

    [Fact]
    public async Task La_vasca_bloccata_porta_alla_bolla_che_la_sblocca()
    {
        await server.Con(db => DatiFinti.Ripristina(db, Esempi.Oggi));

        var commesse = (await server.CreateClient().GetFromJsonAsync<JsonNode>("/api/commesse"))!.AsArray();

        var vasca = commesse.Single(c => c!["descrizione"]!.ToString().StartsWith("Vasca di lavaggio"))!;
        Assert.Equal("Rosso", vasca["semaforo"]!.ToString());
        var bolle = vasca["motivi"]!.AsArray().Where(m => m!["bolla"] is not null).Select(m => m!["bolla"]!["numero"]!.ToString());
        Assert.Equal(["LC-1622"], bolle);
    }

    [Fact]
    public async Task Ripristina_rimette_i_dati_iniziali()
    {
        var client = server.CreateClient();
        await server.Con(db => DatiFinti.Svuota(db));

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/api/demo/ripristina", null)).StatusCode);

        Assert.Equal(14, await server.Con(db => db.Commesse.CountAsync()));
    }
}

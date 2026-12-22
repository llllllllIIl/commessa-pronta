using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;

namespace CommessaPronta.Test;

/// <summary>Due persone fanno la stessa cosa nello stesso momento.</summary>
public class ConcorrenzaTest(ServerDiProva server) : IClassFixture<ServerDiProva>, IAsyncLifetime
{
    private readonly HttpClient client = server.CreateClient();

    public Task InitializeAsync() => server.Con(Esempi.Inserisci);
    public Task DisposeAsync() => Task.CompletedTask;

    private Task<HttpResponseMessage> InviaBolla(string numero, params (string Codice, decimal Quantita)[] righe) =>
        client.PostAsJsonAsync("/api/bolle", new
        {
            numero, fornitore = "Ferro Srl", data = Esempi.Oggi, numeroOrdine = "ORD-1",
            righe = righe.Select(r => new { codiceFornitore = r.Codice, quantita = r.Quantita }),
        });

    private static async Task<HttpStatusCode[]> Insieme(int quante, Func<int, Task<HttpResponseMessage>> richiesta) =>
        (await Task.WhenAll(Enumerable.Range(0, quante).Select(richiesta))).Select(r => r.StatusCode).ToArray();

    [Theory]
    [InlineData("FE-LAM", 2)]
    [InlineData("MAI-VISTO", 0)] // resta da controllare e non tocca l'ordine: la ferma solo l'indice unico
    public async Task La_stessa_bolla_inviata_otto_volte_insieme_entra_una_volta_sola(string codice, decimal ricevuta)
    {
        var risposte = await Insieme(8, _ => InviaBolla("1", (codice, 2)));

        Assert.Equal(1, risposte.Count(r => r == HttpStatusCode.Created));
        Assert.Equal(7, risposte.Count(r => r == HttpStatusCode.Conflict));
        Assert.Equal(1, await server.Con(db => db.Bolle.CountAsync()));
        Assert.Equal(ricevuta, await server.Con(db => db.RigheOrdine.Where(r => r.Articolo.Codice == "LAMIERA").Select(r => r.QuantitaRicevuta).SingleAsync()));
    }

    [Fact]
    public async Task Tre_bolle_diverse_sullo_stesso_ordine_si_sommano_tutte()
    {
        var risposte = await Insieme(3, i => InviaBolla($"{i}", ("FE-LAM", 3)));

        Assert.All(risposte, r => Assert.Equal(HttpStatusCode.Created, r));
        Assert.Equal(9, await server.Con(db => db.RigheOrdine.Where(r => r.Articolo.Codice == "LAMIERA").Select(r => r.QuantitaRicevuta).SingleAsync()));
    }

    [Fact]
    public async Task Avviare_otto_volte_insieme_preleva_il_materiale_una_volta_sola()
    {
        await InviaBolla("1", ("FE-LAM", 10), ("FE-TUB", 12.5m));
        var id = await server.Con(db => db.Commesse.Select(c => c.Id).SingleAsync());

        var risposte = await Insieme(8, _ => client.PostAsync($"/api/commesse/{id}/avvia", null));

        Assert.Equal(1, risposte.Count(r => r == HttpStatusCode.NoContent));
        Assert.Equal(7, risposte.Count(r => r == HttpStatusCode.Conflict));
        Assert.All((await server.Con(db => db.LeggiGiacenze())).Values, giacenza => Assert.Equal(0, giacenza));
    }

    [Fact]
    public async Task Due_eccezioni_della_stessa_bolla_risolte_insieme_registrano_la_bolla()
    {
        // Senza il campo Versione ognuno dei due vedrebbe ancora aperta l'eccezione dell'altro
        // e la bolla resterebbe da controllare per sempre. Si ripete perche' dipende dai tempi.
        for (var giro = 0; giro < 5; giro++)
        {
            var risposta = await InviaBolla($"{giro}", ("MAI-VISTO-1", 1), ("MAI-VISTO-2", 1));
            var bolla = (await risposta.Content.ReadFromJsonAsync<JsonNode>())!;

            var risposte = await Insieme(2, i =>
                client.PostAsJsonAsync($"/api/eccezioni/{bolla["eccezioni"]![i]!["id"]}/risolvi", new { azione = "Scarta" }));

            Assert.All(risposte, r => Assert.Equal(HttpStatusCode.NoContent, r));
            Assert.Equal("Registrata", (await client.GetFromJsonAsync<JsonNode>($"/api/bolle/{bolla["id"]}"))!["stato"]!.ToString());
        }
    }
}

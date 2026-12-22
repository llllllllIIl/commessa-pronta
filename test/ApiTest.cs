using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;

namespace CommessaPronta.Test;

/// <summary>Richieste HTTP vere al server, con i dati di Esempi.Inserisci.</summary>
public class ApiTest(ServerDiProva server) : IClassFixture<ServerDiProva>, IAsyncLifetime
{
    private readonly HttpClient client = server.CreateClient();

    public Task InitializeAsync() => server.Con(Esempi.Inserisci);
    public Task DisposeAsync() => Task.CompletedTask;

    private static object Bolla(string numero, params object[] righe) =>
        new { numero, fornitore = "Ferro Srl", data = Esempi.Oggi, numeroOrdine = "ORD-1", righe };

    private static object Riga(string codiceFornitore, decimal quantita) =>
        new { codiceFornitore, descrizione = "come scritto in bolla", quantita };

    private async Task<JsonNode> Leggi(string percorso) => (await client.GetFromJsonAsync<JsonNode>(percorso))!;

    private async Task<JsonNode> Invia(object bolla)
    {
        var risposta = await client.PostAsJsonAsync("/api/bolle", bolla);
        Assert.Equal(HttpStatusCode.Created, risposta.StatusCode);
        return (await risposta.Content.ReadFromJsonAsync<JsonNode>())!;
    }

    private Task<HttpResponseMessage> Risolvi(JsonNode bolla, object scelta) =>
        client.PostAsJsonAsync($"/api/eccezioni/{bolla["eccezioni"]![0]!["id"]}/risolvi", scelta);

    private static async Task Errore(HttpResponseMessage risposta, HttpStatusCode stato, string dettaglio)
    {
        Assert.Equal(stato, risposta.StatusCode);
        Assert.Equal("application/problem+json", risposta.Content.Headers.ContentType?.MediaType);
        Assert.Contains(dettaglio, (await risposta.Content.ReadFromJsonAsync<JsonNode>())!["detail"]!.ToString());
    }

    [Fact]
    public async Task Dall_ordine_alla_commessa_avviata()
    {
        // La merce e' ordinata: la commessa e' gialla e non puo' partire.
        var commessa = (await Leggi("/api/commesse"))[0]!;
        Assert.Equal("Giallo", commessa["semaforo"]!.ToString());
        Assert.Equal($"{Esempi.Oggi.AddDays(5):yyyy-MM-dd}", commessa["motivi"]![0]!["arrivo"]!.ToString());
        await Errore(await client.PostAsync($"/api/commesse/{commessa["id"]}/avvia", null), HttpStatusCode.Conflict, "non può partire");

        // Arriva la bolla giusta: la commessa diventa verde.
        var bolla = await Invia(Bolla("1", Riga("FE-LAM", 10), Riga("FE-TUB", 12.5m)));
        Assert.Equal("Registrata", bolla["stato"]!.ToString());
        var dettaglio = await Leggi($"/api/commesse/{commessa["id"]}");
        Assert.Equal("Verde", dettaglio["semaforo"]!.ToString());
        Assert.Equal(12.5m, dettaglio["fabbisogni"]![1]!["assegnata"]!.GetValue<decimal>());

        // Si avvia una volta sola e il magazzino si svuota.
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync($"/api/commesse/{commessa["id"]}/avvia", null)).StatusCode);
        await Errore(await client.PostAsync($"/api/commesse/{commessa["id"]}/avvia", null), HttpStatusCode.Conflict, "già stata avviata");
        Assert.All((await Leggi("/api/magazzino")).AsArray(), r => Assert.Equal(0, r!["giacenza"]!.GetValue<decimal>()));

        dettaglio = await Leggi($"/api/commesse/{commessa["id"]}");
        Assert.Equal("InLavorazione", dettaglio["stato"]!.ToString());
        Assert.Null(dettaglio["semaforo"]);
        Assert.Equal(12.5m, dettaglio["fabbisogni"]![1]!["prelevata"]!.GetValue<decimal>());
    }

    [Fact]
    public async Task Una_commessa_ferma_indica_la_bolla_da_controllare()
    {
        async Task<JsonNode> Motivo(int i) => (await Leggi("/api/commesse"))[0]!["motivi"]![i]!;
        Assert.Null((await Motivo(0))["bolla"]);

        // Il codice e' sconosciuto: puo' essere la lamiera, quindi si dice «forse» e il semaforo non cambia.
        var bolla = await Invia(Bolla("7", Riga("MAI-VISTO", 10)));
        Assert.Equal("7", (await Motivo(0))["bolla"]!["numero"]!.ToString());
        Assert.Equal(bolla["id"]!.ToString(), (await Motivo(0))["bolla"]!["id"]!.ToString());
        Assert.Equal("Giallo", (await Leggi("/api/commesse"))[0]!["semaforo"]!.ToString());

        await Risolvi(bolla, new { azione = "Associa", articolo = "LAMIERA" });
        Assert.Null((await Motivo(0))["bolla"]);
        Assert.Null((await Motivo(1))["bolla"]);
    }

    [Fact]
    public async Task La_stessa_bolla_due_volte_risponde_409_e_non_carica_due_volte()
    {
        await Invia(Bolla("ddt 7", Riga("FE-LAM", 4)));

        await Errore(await client.PostAsJsonAsync("/api/bolle", Bolla(" DDT 7 ", Riga("FE-LAM", 4))), HttpStatusCode.Conflict, "già stata inserita");

        Assert.Single((await Leggi("/api/bolle")).AsArray());
        Assert.Equal(4, (await Leggi("/api/magazzino"))[0]!["giacenza"]!.GetValue<decimal>());
        Assert.Equal(4, (await Leggi("/api/ordini"))[0]!["righe"]![0]!["ricevuta"]!.GetValue<decimal>());
    }

    [Fact]
    public async Task Lo_stesso_numero_dell_anno_prima_e_un_altra_bolla()
    {
        await Invia(Bolla("1", Riga("FE-LAM", 1)));
        await Invia(new { numero = "1", fornitore = "Ferro Srl", data = Esempi.Oggi.AddYears(-1), righe = new[] { Riga("FE-LAM", 1) } });

        Assert.Equal(2, (await Leggi("/api/bolle")).AsArray().Count);
    }

    [Fact]
    public async Task Associa_registra_la_bolla_e_ricorda_il_codice()
    {
        var bolla = await Invia(Bolla("1", Riga("nuovo-codice", 4)));
        Assert.Equal("ArticoloSconosciuto", bolla["eccezioni"]![0]!["tipo"]!.ToString());
        Assert.Single((await Leggi("/api/bolle?stato=DaControllare")).AsArray());

        await Errore(await Risolvi(bolla, new { azione = "Accetta" }), HttpStatusCode.BadRequest, "usa Associa");
        await Errore(await Risolvi(bolla, new { azione = "Associa", articolo = "INESISTENTE" }), HttpStatusCode.BadRequest, "articolo esistente");
        var risposta = await Risolvi(bolla, new { azione = "Associa", articolo = "LAMIERA", ricordaCodice = true });
        Assert.Equal(HttpStatusCode.NoContent, risposta.StatusCode);
        await Errore(await Risolvi(bolla, new { azione = "Scarta" }), HttpStatusCode.Conflict, "già stata risolta");

        var dettaglio = await Leggi($"/api/bolle/{bolla["id"]}");
        Assert.Equal("Registrata", dettaglio["stato"]!.ToString());
        Assert.Equal("LAMIERA", dettaglio["righe"]![0]!["articolo"]!.ToString());
        Assert.Equal("Associa", dettaglio["righe"]![0]!["eccezioni"]![0]!["risoluzione"]!.ToString());
        Assert.Empty((await Leggi("/api/bolle?stato=DaControllare")).AsArray());

        // La volta dopo il codice e' noto.
        Assert.Equal("Registrata", (await Invia(Bolla("2", Riga("NUOVO-CODICE", 4))))["stato"]!.ToString());
    }

    [Fact]
    public async Task Un_codice_ricordato_vale_subito_per_tutte_le_righe_della_bolla()
    {
        var bolla = await Invia(Bolla("1", Riga("NUOVO", 4), Riga("NUOVO", 6)));
        Assert.Equal(2, bolla["eccezioni"]!.AsArray().Count);

        await Risolvi(bolla, new { azione = "Associa", articolo = "LAMIERA", ricordaCodice = true });

        Assert.Equal("Registrata", (await Leggi($"/api/bolle/{bolla["id"]}"))["stato"]!.ToString());
        Assert.Equal(10, (await Leggi("/api/magazzino"))[0]!["giacenza"]!.GetValue<decimal>());
    }

    [Fact]
    public async Task Un_codice_non_ricordato_vale_solo_per_quella_riga()
    {
        var bolla = await Invia(Bolla("1", Riga("NUOVO", 4), Riga("NUOVO", 6)));

        await Risolvi(bolla, new { azione = "Associa", articolo = "LAMIERA" });

        Assert.Equal("DaControllare", (await Leggi($"/api/bolle/{bolla["id"]}"))["stato"]!.ToString());
        Assert.Equal("DaControllare", (await Invia(Bolla("2", Riga("NUOVO", 1))))["stato"]!.ToString());
    }

    [Fact]
    public async Task L_ordine_di_un_altro_fornitore_non_vale()
    {
        // Stesso numero di bolla e di ordine, ma fornitore diverso: non e' un doppione e non e' il suo ordine.
        await Invia(Bolla("1", Riga("FE-LAM", 1)));
        var altra = await Invia(new { numero = "1", fornitore = "Altro Fornitore Spa", data = Esempi.Oggi, numeroOrdine = "ORD-1", righe = new[] { Riga("X", 1) } });

        await Risolvi(altra, new { azione = "Associa", articolo = "LAMIERA" });

        var eccezioni = (await Leggi($"/api/bolle/{altra["id"]}"))["righe"]![0]!["eccezioni"]!;
        Assert.Equal("NonOrdinato", eccezioni[1]!["tipo"]!.ToString());
    }

    [Fact]
    public async Task Gli_elenchi_arrivano_gia_ordinati()
    {
        await server.Con(async db =>
        {
            var urgenti = new[] { Esempi.Commessa("C-3", 4), Esempi.Commessa("C-2", 4) };
            foreach (var commessa in urgenti) commessa.Id = 0;
            db.AddRange(urgenti);
            await db.SaveChangesAsync();
        });
        foreach (var (numero, giorni) in new[] { ("VECCHIA", -9), ("NUOVA", 0), ("DI-IERI", -1) })
            await Invia(new { numero, fornitore = "Ferro Srl", data = Esempi.Oggi.AddDays(giorni), righe = new[] { Riga("FE-LAM", 1) } });

        // Le commesse per consegna e poi per numero, le bolle dalla piu' recente.
        Assert.Equal(["C-2", "C-3", "C-1"], (await Leggi("/api/commesse")).AsArray().Select(c => c!["numero"]!.ToString()));
        Assert.Equal(["NUOVA", "DI-IERI", "VECCHIA"], (await Leggi("/api/bolle")).AsArray().Select(b => b!["numero"]!.ToString()));
    }

    [Fact]
    public async Task Accetta_carica_anche_quello_che_non_era_ordinato()
    {
        var bolla = await Invia(new { numero = "1", fornitore = "ferro srl", data = Esempi.Oggi, righe = new[] { Riga("FE-LAM", 3) } });
        Assert.Equal("NonOrdinato", bolla["eccezioni"]![0]!["tipo"]!.ToString());

        Assert.Equal(HttpStatusCode.NoContent, (await Risolvi(bolla, new { azione = "Accetta" })).StatusCode);

        var lamiera = (await Leggi("/api/magazzino"))[0]!;
        Assert.Equal(3, lamiera["giacenza"]!.GetValue<decimal>());
        Assert.Equal(10, lamiera["inArrivo"]!.GetValue<decimal>()); // l'ordine aspetta ancora tutto
    }

    [Theory]
    [InlineData("""{"fornitore":"Ferro Srl","data":"2026-12-01","righe":[{"codiceFornitore":"FE-LAM","quantita":1}]}""", "Manca il numero")]
    [InlineData("""{"numero":"1","data":"2026-12-01","righe":[{"codiceFornitore":"FE-LAM","quantita":1}]}""", "Manca il fornitore")]
    [InlineData("""{"numero":"1","fornitore":"Mai Visto","data":"2026-12-01","righe":[{"codiceFornitore":"FE-LAM","quantita":1}]}""", "non è in anagrafica")]
    [InlineData("""{"numero":"1","fornitore":"Ferro Srl","righe":[{"codiceFornitore":"FE-LAM","quantita":1}]}""", "Manca la data")]
    [InlineData("""{"numero":"1","fornitore":"Ferro Srl","data":"01/12/2026","righe":[{"codiceFornitore":"FE-LAM","quantita":1}]}""", "AAAA-MM-GG")]
    [InlineData("""{"numero":"1","fornitore":"Ferro Srl","data":"2026-12-01","righe":[]}""", "non ha righe")]
    [InlineData("""{"numero":"1","fornitore":"Ferro Srl","data":"2026-12-01","righe":[null]}""", "Riga 1: manca il codice")]
    [InlineData("""{"numero":"1","fornitore":"Ferro Srl","data":"2026-12-01","righe":[{"codiceFornitore":"FE-LAM","quantita":0}]}""", "maggiore di zero")]
    [InlineData("""{"numero":"1","fornitore":"Ferro Srl","data":"2026-12-01","righe":[{"codiceFornitore":"FE-LAM","quantita":-1}]}""", "maggiore di zero")]
    [InlineData("""{"numero":"1","fornitore":"Ferro Srl","data":"2026-12-01","righe":[{"codiceFornitore":"FE-LAM","quantita":1e20}]}""", "al massimo 1000000")]
    [InlineData("""{"numero":"1","fornitore":"Ferro Srl","data":"2026-12-01","righe":[{"codiceFornitore":"FE-LAM","quantita":1.2345}]}""", "tre decimali")]
    [InlineData("{ non è json", "valore non ammesso")]
    [InlineData("", "valore non ammesso")]
    public async Task Una_bolla_sbagliata_risponde_400_e_dice_perche(string corpo, string dettaglio)
    {
        var risposta = await client.PostAsync("/api/bolle", new StringContent(corpo, Encoding.UTF8, "application/json"));

        await Errore(risposta, HttpStatusCode.BadRequest, dettaglio);
        Assert.Empty((await Leggi("/api/bolle")).AsArray());
    }

    [Theory]
    [InlineData("/api/commesse/999999")]
    [InlineData("/api/bolle/999999")]
    [InlineData("/api/non-esiste")]
    public async Task Quello_che_non_esiste_risponde_404(string percorso) =>
        await Errore(await client.GetAsync(percorso), HttpStatusCode.NotFound, "");

    [Fact]
    public async Task Metodo_e_formato_sbagliati_hanno_un_errore_loro()
    {
        await Errore(await client.DeleteAsync("/api/bolle"), HttpStatusCode.MethodNotAllowed, "");
        await Errore(await client.PostAsync("/api/bolle", new StringContent("ciao")), HttpStatusCode.UnsupportedMediaType, "JSON");
    }

    [Fact]
    public async Task Articoli_restituisce_codice_descrizione_e_unita()
    {
        var articolo = (await Leggi("/api/articoli")).AsArray().Single(a => a!["codice"]!.ToString() == "TUBO")!;

        Assert.Equal("""{"codice":"TUBO","descrizione":"Tubo 40x40","unita":"m"}""", articolo.ToJsonString());
    }

    [Fact]
    public async Task Fuori_dalla_demo_i_dati_non_si_possono_azzerare()
    {
        using var senzaDemo = server.WithWebHostBuilder(host => host.UseSetting("Demo", "false"));

        await Errore(await senzaDemo.CreateClient().PostAsync("/api/demo/ripristina", null), HttpStatusCode.NotFound, "");

        Assert.Single((await Leggi("/api/commesse")).AsArray());
    }
}

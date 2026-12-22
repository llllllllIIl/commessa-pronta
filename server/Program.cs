using System.Text.Json.Serialization;
using CommessaPronta.Api;
using CommessaPronta.Dati;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Lo stesso codice gira su due database: quale si sceglie in appsettings.json o con le variabili
// d'ambiente Database__Tipo e Database__Connessione.
builder.Services.AddDbContext<Archivio>((servizi, opzioni) =>
{
    var database = servizi.GetRequiredService<IConfiguration>().GetSection("Database");
    var connessione = database["Connessione"];
    switch (database["Tipo"])
    {
        case "Sqlite": opzioni.UseSqlite(connessione); break;
        case "SqlServer": opzioni.UseSqlServer(connessione); break;
        default: throw new InvalidOperationException("Database:Tipo deve essere Sqlite oppure SqlServer.");
    }
});

builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = Errore.Traduci);
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);

var app = builder.Build();
var demo = app.Configuration.GetValue<bool>("Demo");

using (var ambito = app.Services.CreateScope())
{
    var db = ambito.ServiceProvider.GetRequiredService<Archivio>();
    await db.Database.EnsureCreatedAsync();

    // In demo si riparte da capo a ogni avvio: le date dei dati finti sono relative a oggi.
    if (demo) await DatiFinti.Ripristina(db, DateOnly.FromDateTime(DateTime.Today));
}

app.UseExceptionHandler();
app.UseStatusCodePages();

// Le pagine compilate dal progetto web.
app.UseDefaultFiles();
app.UseStaticFiles();

var api = app.MapGroup("/api").AddEndpointFilter(Concorrenza.Riprova);
CommesseApi.Mappa(api);
BolleApi.Mappa(api);
MagazzinoApi.Mappa(api);

if (demo)
    api.MapPost("/demo/ripristina", async (Archivio db) =>
    {
        await DatiFinti.Ripristina(db, DateOnly.FromDateTime(DateTime.Today));
        return Results.NoContent();
    });

app.Run();

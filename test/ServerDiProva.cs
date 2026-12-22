using CommessaPronta.Dati;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CommessaPronta.Test;

/// <summary>
/// Il server vero, con un database tutto suo. Se esiste la variabile d'ambiente COMMESSA_SQLSERVER
/// (la connessione, senza il nome del database) usa SQL Server, altrimenti un file SQLite temporaneo.
/// Ogni classe di test ne accende uno; ogni test riparte dalle tabelle vuote.
/// </summary>
public class ServerDiProva : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string nome = $"commessa-pronta-test-{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder host)
    {
        var sqlServer = Environment.GetEnvironmentVariable("COMMESSA_SQLSERVER");
        host.UseSetting("Demo", "true");
        host.UseSetting("Database:Tipo", string.IsNullOrEmpty(sqlServer) ? "Sqlite" : "SqlServer");
        host.UseSetting("Database:Connessione", string.IsNullOrEmpty(sqlServer)
            ? $"Data Source={Path.Combine(Path.GetTempPath(), nome)}.db"
            : $"{sqlServer};Database={nome}");
    }

    /// <summary>Esegue un pezzo di codice con un collegamento nuovo al database, come farebbe una richiesta.</summary>
    public async Task<T> Con<T>(Func<Archivio, Task<T>> azione)
    {
        using var ambito = Services.CreateScope();
        return await azione(ambito.ServiceProvider.GetRequiredService<Archivio>());
    }

    public Task Con(Func<Archivio, Task> azione) => Con(async db => { await azione(db); return 0; });

    public Task InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync()
    {
        await Con(db => db.Database.EnsureDeletedAsync());
        await base.DisposeAsync();
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CommessaPronta.Dati;

public class Archivio(DbContextOptions<Archivio> opzioni) : DbContext(opzioni)
{
    public DbSet<Articolo> Articoli => Set<Articolo>();
    public DbSet<Fornitore> Fornitori => Set<Fornitore>();
    public DbSet<CodiceArticoloFornitore> CodiciFornitore => Set<CodiceArticoloFornitore>();
    public DbSet<Commessa> Commesse => Set<Commessa>();
    public DbSet<Fabbisogno> Fabbisogni => Set<Fabbisogno>();
    public DbSet<OrdineFornitore> OrdiniFornitore => Set<OrdineFornitore>();
    public DbSet<RigaOrdine> RigheOrdine => Set<RigaOrdine>();
    public DbSet<Bolla> Bolle => Set<Bolla>();
    public DbSet<RigaBolla> RigheBolla => Set<RigaBolla>();
    public DbSet<Eccezione> Eccezioni => Set<Eccezione>();
    public DbSet<Movimento> Movimenti => Set<Movimento>();

    protected override void ConfigureConventions(ModelConfigurationBuilder regole)
    {
        regole.Properties<decimal>().HaveConversion<InMillesimi>();
        regole.Properties<Enum>().HaveConversion<string>().HaveMaxLength(20);
        regole.Properties<string>().HaveMaxLength(200);
    }

    protected override void OnModelCreating(ModelBuilder modello)
    {
        modello.Entity<Articolo>().HasIndex(a => a.Codice).IsUnique();
        modello.Entity<Fornitore>().HasIndex(f => f.RagioneSociale).IsUnique();
        modello.Entity<CodiceArticoloFornitore>().HasKey(c => new { c.FornitoreId, c.CodiceFornitore });
        modello.Entity<Commessa>().HasIndex(c => c.Numero).IsUnique();
        modello.Entity<Fabbisogno>().HasIndex(f => new { f.CommessaId, f.ArticoloId }).IsUnique();
        modello.Entity<OrdineFornitore>().HasIndex(o => o.Numero).IsUnique();
        modello.Entity<RigaOrdine>().HasIndex(r => new { r.OrdineId, r.ArticoloId }).IsUnique();
        modello.Entity<Bolla>().HasIndex(b => new { b.FornitoreId, b.Numero, b.Anno }).IsUnique();
        modello.Entity<Eccezione>().Property(e => e.Dettaglio).HasMaxLength(500);

        // Due persone insieme. Su questi campi EF scrive "UPDATE ... WHERE Id = @id AND campo = @valoreLetto":
        // se nel frattempo un altro li ha cambiati, il salvataggio intero viene annullato.
        // Il secondo tentativo lo fa Concorrenza.cs, ripartendo dai dati nuovi.
        modello.Entity<RigaOrdine>().Property(r => r.QuantitaRicevuta).IsConcurrencyToken();
        modello.Entity<Commessa>().Property(c => c.Stato).IsConcurrencyToken();
        modello.Entity<Bolla>().Property(b => b.Versione).IsConcurrencyToken();

        // Niente cancellazioni a cascata: togliere un articolo non deve far sparire i suoi movimenti.
        foreach (var legame in modello.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
            legame.DeleteBehavior = DeleteBehavior.Restrict;
    }

    /// <summary>Giacenza di ogni articolo: la somma dei suoi movimenti.</summary>
    public Task<Dictionary<int, decimal>> LeggiGiacenze() =>
        Movimenti.GroupBy(m => m.ArticoloId)
            .Select(g => new { g.Key, Somma = g.Sum(m => m.Quantita) })
            .ToDictionaryAsync(g => g.Key, g => g.Somma);
}

/// <summary>
/// Le quantita' sono salvate come numeri interi di millesimi: 12,5 metri diventano 12500.
/// SQLite non ha un tipo decimale (EF li salverebbe come testo, che si ordina "10" prima di "9" e si somma
/// con la virgola mobile), SQL Server si'. Con gli interi somme, confronti e ordinamenti sono esatti e
/// uguali sui due database. Il prezzo: al massimo tre decimali, controllati all'ingresso in BolleApi.cs.
/// </summary>
public class InMillesimi() : ValueConverter<decimal, long>(
    quantita => (long)(quantita * 1000),
    millesimi => millesimi / 1000m);

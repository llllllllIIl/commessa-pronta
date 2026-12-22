namespace CommessaPronta.Dati;

// Una classe per ogni tabella. Nel database gli enum sono salvati come testo:
// aprendo la tabella si legge "Aperta", non 0.

public enum UnitaMisura { pz, m, kg }
public enum StatoCommessa { Aperta, InLavorazione, Chiusa }
public enum StatoBolla { DaControllare, Registrata }
public enum TipoEccezione { ArticoloSconosciuto, NonOrdinato, QuantitaSuperiore }
public enum Azione { Accetta, Scarta, Associa }
public enum Causale { GiacenzaIniziale, Carico, Prelievo }

public class Articolo
{
    public int Id { get; set; }
    public required string Codice { get; set; }
    public required string Descrizione { get; set; }
    public UnitaMisura UnitaMisura { get; set; }
}

public class Fornitore
{
    public int Id { get; set; }
    public required string RagioneSociale { get; set; }
}

/// <summary>Come un fornitore chiama un nostro articolo.</summary>
public class CodiceArticoloFornitore
{
    public int FornitoreId { get; set; }
    public Fornitore Fornitore { get; set; } = null!;
    public required string CodiceFornitore { get; set; }
    public int ArticoloId { get; set; }
    public Articolo Articolo { get; set; } = null!;
}

public class Commessa
{
    public int Id { get; set; }
    public required string Numero { get; set; }
    public required string Cliente { get; set; }
    public required string Descrizione { get; set; }
    public DateOnly Consegna { get; set; }
    public StatoCommessa Stato { get; set; }
    public List<Fabbisogno> Fabbisogni { get; set; } = [];
}

/// <summary>Quanto materiale serve a una commessa.</summary>
public class Fabbisogno
{
    public int Id { get; set; }
    public int CommessaId { get; set; }
    public Commessa Commessa { get; set; } = null!;
    public int ArticoloId { get; set; }
    public Articolo Articolo { get; set; } = null!;
    public decimal Quantita { get; set; }
    public decimal Prelevata { get; set; }
}

public class OrdineFornitore
{
    public int Id { get; set; }
    public required string Numero { get; set; }
    public int FornitoreId { get; set; }
    public Fornitore Fornitore { get; set; } = null!;
    public DateOnly Data { get; set; }
    public List<RigaOrdine> Righe { get; set; } = [];
}

public class RigaOrdine
{
    public int Id { get; set; }
    public int OrdineId { get; set; }
    public OrdineFornitore Ordine { get; set; } = null!;
    public int ArticoloId { get; set; }
    public Articolo Articolo { get; set; } = null!;
    public decimal Quantita { get; set; }
    public DateOnly ConsegnaPrevista { get; set; }
    public decimal QuantitaRicevuta { get; set; }

    public decimal DaRicevere => Math.Max(0, Quantita - QuantitaRicevuta);
    public bool InRitardo(DateOnly oggi) => DaRicevere > 0 && ConsegnaPrevista < oggi;
}

public class Bolla
{
    public int Id { get; set; }
    public required string Numero { get; set; }
    public int FornitoreId { get; set; }
    public Fornitore Fornitore { get; set; } = null!;
    public DateOnly Data { get; set; }
    public required string NumeroOrdine { get; set; }
    public StatoBolla Stato { get; set; }
    public List<RigaBolla> Righe { get; set; } = [];

    // I fornitori ripartono da 1 ogni anno: la bolla e' unica per fornitore, numero e anno.
    // L'anno e' una colonna vera perche' l'indice unico deve essere uguale sui due database.
    public int Anno { get => Data.Year; private set { } }

    // Cresce a ogni eccezione risolta: vedi "Due persone insieme" in Archivio.cs.
    public int Versione { get; set; }

    public bool HaEccezioniAperte => Righe.Any(r => r.HaEccezioniAperte);
}

public class RigaBolla
{
    public int Id { get; set; }
    public int BollaId { get; set; }
    public Bolla Bolla { get; set; } = null!;
    public required string CodiceFornitore { get; set; }
    public required string Descrizione { get; set; }
    public decimal Quantita { get; set; }
    public int? ArticoloId { get; set; }
    public Articolo? Articolo { get; set; }
    public int? RigaOrdineId { get; set; }
    public RigaOrdine? RigaOrdine { get; set; }
    public List<Eccezione> Eccezioni { get; set; } = [];

    public bool HaEccezioniAperte => Eccezioni.Any(e => !e.Risolta);
    public bool Accettata => Eccezioni.Any(e => e.Risoluzione == Azione.Accetta);
    public bool Scartata => Eccezioni.Any(e => e.Risoluzione == Azione.Scarta);
}

public class Eccezione
{
    public int Id { get; set; }
    public int RigaBollaId { get; set; }
    public RigaBolla RigaBolla { get; set; } = null!;
    public TipoEccezione Tipo { get; set; }
    public required string Dettaglio { get; set; }
    public bool Risolta { get; set; }
    public Azione? Risoluzione { get; set; } // vuota se si e' chiusa da sola: vedi Riscontro.cs
}

/// <summary>Entrate (positive) e uscite (negative). La giacenza e' la loro somma.</summary>
public class Movimento
{
    public int Id { get; set; }
    public int ArticoloId { get; set; }
    public Articolo Articolo { get; set; } = null!;
    public decimal Quantita { get; set; }
    public Causale Causale { get; set; }
    public required string Riferimento { get; set; }
    public DateTime Quando { get; set; } = DateTime.UtcNow;
}

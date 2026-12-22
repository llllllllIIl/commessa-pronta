using CommessaPronta.Dati;

namespace CommessaPronta.Regole;

/// <summary>Confronta una bolla con l'ordine. Non legge e non scrive il database: riceve i dati gia' caricati.</summary>
public static class Riscontro
{
    /// <summary>
    /// Controlla le righe e, se non resta nessuna eccezione aperta, registra la bolla.
    /// Restituisce i movimenti di carico da salvare: nessuno se la bolla resta da controllare.
    /// Si usa sia quando la bolla arriva sia dopo ogni eccezione risolta: nel frattempo un'altra bolla
    /// puo' aver consegnato lo stesso materiale, quindi anche le righe buone vanno ricontrollate.
    /// </summary>
    public static List<Movimento> Esegui(
        Bolla bolla, OrdineFornitore? ordine, Dictionary<string, Articolo> articoliPerCodice)
    {
        // Due righe della stessa bolla possono portare lo stesso articolo (per esempio due colli).
        var giaInBolla = new Dictionary<RigaOrdine, decimal>();

        foreach (var riga in bolla.Righe.Where(r => !r.Scartata))
        {
            riga.Articolo ??= articoliPerCodice.GetValueOrDefault(riga.CodiceFornitore);
            riga.RigaOrdine = ordine?.Righe.FirstOrDefault(r => r.ArticoloId == riga.Articolo?.Id);

            var presa = riga.RigaOrdine is null ? 0 : giaInBolla.GetValueOrDefault(riga.RigaOrdine);
            if (!riga.Accettata) Aggiorna(riga, CercaEccezione(bolla, riga, presa));

            if (riga.RigaOrdine is not null)
                giaInBolla[riga.RigaOrdine] = presa + riga.Quantita;
        }

        return bolla.HaEccezioniAperte ? [] : Registra(bolla);
    }

    /// <summary>
    /// Una riga ha al massimo un'eccezione aperta. La scelta fatta su un'altra riga puo' cambiarla o
    /// toglierne il motivo: in quel caso si chiude da sola, senza Risoluzione.
    /// </summary>
    private static void Aggiorna(RigaBolla riga, Eccezione? trovata)
    {
        var aperta = riga.Eccezioni.FirstOrDefault(e => !e.Risolta);
        if (aperta is null)
        {
            if (trovata is not null) riga.Eccezioni.Add(trovata);
        }
        else if (trovata is null)
            aperta.Risolta = true;
        else
            (aperta.Tipo, aperta.Dettaglio) = (trovata.Tipo, trovata.Dettaglio);
    }

    private static Eccezione? CercaEccezione(Bolla bolla, RigaBolla riga, decimal giaInBolla)
    {
        if (riga.Articolo is null)
            return Nuova(TipoEccezione.ArticoloSconosciuto,
                $"Il codice {riga.CodiceFornitore} non è collegato a nessun nostro articolo.");

        var codice = riga.Articolo.Codice;
        if (riga.RigaOrdine is null)
            return Nuova(TipoEccezione.NonOrdinato, bolla.NumeroOrdine == ""
                ? $"{codice}: la bolla non riporta il numero d'ordine."
                : $"{codice} non risulta nell'ordine {bolla.NumeroOrdine} di questo fornitore.");

        var daRicevere = Math.Max(0, riga.RigaOrdine.DaRicevere - giaInBolla);
        if (riga.Quantita > daRicevere)
            return Nuova(TipoEccezione.QuantitaSuperiore,
                $"{codice}: arrivati {Testo.Quantita(riga.Quantita, riga.Articolo)}, " +
                $"da ricevere {Testo.Quantita(daRicevere, riga.Articolo)}.");

        return null;
    }

    private static Eccezione Nuova(TipoEccezione tipo, string dettaglio) => new() { Tipo = tipo, Dettaglio = dettaglio };

    private static List<Movimento> Registra(Bolla bolla)
    {
        var movimenti = new List<Movimento>();
        foreach (var riga in bolla.Righe.Where(r => !r.Scartata))
        {
            if (riga.RigaOrdine is not null)
                riga.RigaOrdine.QuantitaRicevuta += riga.Quantita;

            movimenti.Add(new Movimento
            {
                Articolo = riga.Articolo!,
                Quantita = riga.Quantita,
                Causale = Causale.Carico,
                Riferimento = $"Bolla {bolla.Numero} del {Testo.Data(bolla.Data)}",
            });
        }
        bolla.Stato = StatoBolla.Registrata;
        return movimenti;
    }
}

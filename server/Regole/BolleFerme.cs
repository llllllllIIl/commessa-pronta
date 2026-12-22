using CommessaPronta.Dati;

namespace CommessaPronta.Regole;

public record BollaFerma(int Id, string Numero);

/// <summary>
/// Una commessa puo' essere ferma per una bolla da controllare, non per il fornitore. Prima di telefonargli
/// conviene guardare quella.
/// </summary>
public static class BolleFerme
{
    /// <summary>
    /// La bolla ferma che forse porta gia' l'articolo: e' dello stesso ordine, e ha una riga con quell'articolo
    /// oppure con un codice che nessuno ha ancora riconosciuto. Per questo e' un «forse» e non cambia il semaforo.
    /// </summary>
    public static BollaFerma? Cerca(int articoloId, IEnumerable<Bolla> ferme, IEnumerable<RigaOrdine> righeOrdine)
    {
        var attese = righeOrdine.Where(r => r.ArticoloId == articoloId && r.DaRicevere > 0).ToList();
        var bolla = ferme.OrderBy(b => b.Data).ThenBy(b => b.Id).FirstOrDefault(b =>
            attese.Any(r => r.Ordine.Numero == b.NumeroOrdine && r.Ordine.FornitoreId == b.FornitoreId) &&
            b.Righe.Any(r => !r.Scartata && (r.ArticoloId is null || r.ArticoloId == articoloId)));
        return bolla is null ? null : new BollaFerma(bolla.Id, bolla.Numero);
    }
}

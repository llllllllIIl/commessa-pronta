namespace CommessaPronta.Api;

/// <summary>Le risposte di errore, tutte in formato Problem Details. I titoli in italiano si mettono qui.</summary>
public static class Errore
{
    public static IResult NonValido(string dettaglio) => Results.Problem(dettaglio, statusCode: 400);
    public static IResult NonTrovato(string dettaglio) => Results.Problem(dettaglio, statusCode: 404);
    public static IResult Conflitto(string dettaglio) => Results.Problem(dettaglio, statusCode: 409);

    /// <summary>Passano di qui anche gli errori generati da ASP.NET, che altrimenti sarebbero in inglese.</summary>
    public static void Traduci(ProblemDetailsContext contesto)
    {
        var problema = contesto.ProblemDetails;
        (problema.Title, var dettaglio) = problema.Status switch
        {
            400 => ("Dati non validi", "Un campo ha un valore non ammesso. I numeri vogliono il punto, le date il formato AAAA-MM-GG."),
            404 => ("Non trovato", "L'indirizzo richiesto non esiste."),
            405 => ("Metodo non ammesso", "Questo indirizzo non accetta il tipo di richiesta inviato."),
            409 => ("Operazione non possibile", "I dati sono cambiati: ricarica e riprova."),
            415 => ("Formato non accettato", "Il corpo della richiesta deve essere JSON."),
            _ => ("Errore del server", "L'operazione non è riuscita e nessun dato è stato modificato."),
        };
        problema.Detail ??= dettaglio;
    }
}

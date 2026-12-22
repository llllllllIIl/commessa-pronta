using CommessaPronta.Dati;
using Microsoft.EntityFrameworkCore;

namespace CommessaPronta.Api;

public static class Concorrenza
{
    private const int Tentativi = 5;

    /// <summary>
    /// Se due richieste toccano gli stessi dati insieme, il database fa passare la prima e rifiuta la seconda
    /// (campi di controllo e indici unici in Archivio.cs). Qui la seconda riparte da capo e rilegge tutto:
    /// trovera' la bolla gia' registrata, o la quantita' ricevuta aggiornata, e dara' la risposta giusta.
    /// </summary>
    public static async ValueTask<object?> Riprova(EndpointFilterInvocationContext contesto, EndpointFilterDelegate prossimo)
    {
        for (var tentativo = 1; ; tentativo++)
        {
            try
            {
                return await prossimo(contesto);
            }
            catch (DbUpdateException) when (tentativo < Tentativi)
            {
                contesto.HttpContext.RequestServices.GetRequiredService<Archivio>().ChangeTracker.Clear();
            }
        }
    }
}

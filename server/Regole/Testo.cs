using System.Globalization;
using CommessaPronta.Dati;

namespace CommessaPronta.Regole;

/// <summary>Quantita' e date scritte per le persone: "12,5 m", "15/01/2027".</summary>
public static class Testo
{
    private static readonly CultureInfo Italiano = CultureInfo.GetCultureInfo("it-IT");

    public static string Quantita(decimal quantita, Articolo articolo) =>
        $"{quantita.ToString("#,0.###", Italiano)} {articolo.UnitaMisura}";

    public static string Manca(decimal quantita, Articolo articolo) =>
        $"{(quantita == 1 ? "Manca" : "Mancano")} {Quantita(quantita, articolo)}";

    public static string Data(DateOnly data) => data.ToString("dd'/'MM'/'yyyy", Italiano);
}

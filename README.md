# Commessa Pronta

In una carpenteria inox il titolare deve andare in reparto a dire quali lavori possono partire: nessuno sa se il
materiale è arrivato davvero e se la bolla corrisponde all'ordine. Commessa Pronta riscontra le bolle con gli ordini ai
fornitori, tiene le giacenze e mostra per ogni commessa un semaforo:

- **Verde**: il materiale è tutto a magazzino, si può partire.
- **Giallo**: manca qualcosa, ma arriva entro la data di consegna.
- **Rosso**: manca qualcosa e non arriva in tempo.

Accanto al colore c'è sempre il motivo, articolo per articolo. Se la merce forse è già arrivata, ma la sua bolla è ferma
in attesa di un controllo, il motivo porta a quella bolla: prima di telefonare al fornitore conviene guardarla.

> **Prima di leggere il codice.** «Inox Piave Srl», i clienti, i fornitori e tutti i dati sono inventati: è un progetto
> dimostrativo, non un programma in uso in un'azienda. Il codice e i test li ha scritti Claude Code, un assistente AI.
> Cosa non fa è scritto nei [limiti](#limiti).

![Elenco delle commesse: la C26-006 è bloccata perché mancano tre lamiere, ma forse sono in una bolla da controllare](docs/commesse.png)

*Commesse: la linea va da oggi alla consegna, il rombo segna quando arriva il materiale che manca.*

![Bolla LC-1622: il codice del fornitore non è conosciuto e si indica a quale articolo corrisponde](docs/bolla.png)

*Bolle: un codice mai visto aspetta che una persona dica quale articolo è.*

## Avvio

Serve [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
dotnet run --project server
```

Questo comando avvia tutto: database, API e pagine. Poi si apre <http://localhost:5081>. In questa modalità (demo) i
dati finti si ricreano a ogni avvio, con le date contate da oggi. Il database è un file SQLite creato da solo: non c'è
altro da installare. La prima volta .NET scarica i pacchetti da NuGet, quindi serve la rete e l'avvio è più lento.

Le pagine sono già compilate in `server/wwwroot`. Per modificarle serve Node 24: `npm ci` e `npm run build` dentro `web`.
Senza un nuovo `npm run build` il server continua a mostrare quelle vecchie.

### Una prova di due minuti

1. In **Commesse** la «Vasca di lavaggio verdure» è bloccata (rosso): l'ordine delle lamiere risulta in ritardo, ma
   aprendola c'è scritto che forse sono già arrivate.
2. Il collegamento porta alla bolla `LC-1622`: la merce è arrivata, ma il fornitore ha usato un codice nuovo.
3. Si associa il codice a `LAM-316-20`. La bolla si registra e la commessa diventa verde.
4. In **Reparto** ora compare tra quelle da avviare: avviandola, il materiale esce dal magazzino.

Per inserire una bolla da zero: fornitore Acciai Montelvo Srl, l'ordine che finisce per `116`, un codice inventato,
quantità 4. Associandolo a `LAM-304-50` si sblocca il «Canale di scarico farine», che aspettava quelle lamiere per una
data successiva alla consegna.

## Test

```
dotnet test
```

I test coprono riscontro, semaforo e priorità, transazione (con un guasto provocato a metà), doppioni, richieste
contemporanee e API. In locale usano SQLite. Se esiste la variabile d'ambiente `COMMESSA_SQLSERVER` (una connessione senza il nome del database) gli stessi
test usano SQL Server: lo fa GitHub Actions, che li lancia due volte.

Le schermate hanno test loro, con un server finto: `npm ci` e poi `npm test` dentro `web`.

| Dove | Stato |
|---|---|
| SQLite, su PC Windows | 88 test su 88 superati, il 22 dicembre 2026 (circa 20 secondi; la prima volta, compilando da zero, tra 45 e 75) |
| Schermate, su PC Windows | 53 test su 53 superati, il 22 dicembre 2026 (circa 11 secondi) |
| Percorso completo nel browser, con il server vero | provato il 22 dicembre 2026 con Chromium a 1366×768 e 390×844: bolla con codice sconosciuto, associazione, commessa da rossa a verde, avvio, giacenza che scende da 6 a 1. È una prova fatta a parte, non un test del progetto |
| SQLite e SQL Server 2022, su GitHub Actions | 88 test su 88 superati con entrambi i database, il 23 dicembre 2026. Girano di nuovo a ogni modifica |

## Com'è fatto

C# e .NET 10, ASP.NET Core Minimal API, Entity Framework Core 10. Pagine in React e TypeScript.

| Cartella | Contenuto |
|---|---|
| `server/Dati` | le tabelle, il collegamento al database, la query del magazzino, i dati finti |
| `server/Regole` | riscontro e semaforo: funzioni che ricevono dati e restituiscono un risultato, senza database |
| `server/Api` | gli indirizzi HTTP: leggono i dati, chiamano le regole, salvano |
| `test` | i test xUnit |
| `web` | il codice delle pagine |

### Scelte da conoscere

- **La giacenza non è salvata.** È la somma dei movimenti, quindi non può andare in disaccordo con la loro storia.
- **Le quantità sono numeri interi di millesimi** nel database (12,5 m = 12500) e `decimal` nel codice. SQLite non ha un
  tipo decimale: li salverebbe come testo, sbagliando ordinamenti e somme. Con gli interi i due database danno lo stesso
  risultato. Il limite è di tre decimali.
- **Il magazzino è una query scritta in SQL**, senza passare da Entity Framework, con tre sottoquery. Con tre `JOIN` le righe si moltiplicherebbero e
  le somme verrebbero sbagliate.
- **Due persone insieme.** Il database rifiuta la seconda modifica degli stessi dati (controllo ottimistico) o la
  seconda bolla uguale (indice unico). Il server allora rilegge tutto e riprova, così risponde con la situazione vera.
- **Un salvataggio, una transazione.** Bolla, quantità ricevute e movimenti si scrivono insieme o per niente.
- **Una bolla ferma si ricontrolla tutta** a ogni eccezione risolta: intanto un'altra bolla può aver consegnato lo
  stesso materiale, oppure la scelta fatta su una riga può aver sistemato anche le altre.

### API

| Metodo e percorso | Cosa fa |
|---|---|
| `GET /api/commesse` | elenco per data di consegna, con semaforo e motivi (`semaforo` è `null` se la commessa non è aperta) |
| `GET /api/commesse/{id}` | come sopra, più i fabbisogni |
| `POST /api/commesse/{id}/avvia` | avvia e preleva il materiale; `409` se non è verde |
| `GET /api/ordini` | ordini ai fornitori, con quanto è arrivato e cosa è in ritardo |
| `GET /api/bolle?stato=DaControllare` | elenco delle bolle; `stato` è facoltativo |
| `GET /api/bolle/{id}` | righe ed eccezioni di una bolla |
| `POST /api/bolle` | inserisce e riscontra una bolla; `400` dati non validi, `409` già inserita |
| `POST /api/eccezioni/{id}/risolvi` | `Accetta`, `Scarta` oppure `Associa` |
| `GET /api/magazzino` | giacenza, impegnato e in arrivo |
| `GET /api/articoli` | anagrafica articoli |
| `POST /api/demo/ripristina` | rimette i dati iniziali; esiste solo in demo |

```
curl -X POST http://localhost:5081/api/bolle -H "Content-Type: application/json" -d "{\"numero\":\"2402\",\"fornitore\":\"Acciai Montelvo Srl\",\"data\":\"2026-12-22\",\"numeroOrdine\":\"F26-114\",\"righe\":[{\"codiceFornitore\":\"AM304-1020-10\",\"descrizione\":\"Lamiera\",\"quantita\":10}]}"
```

L'esempio va scritto nel Prompt dei comandi o in Git Bash: in PowerShell `curl` è il nome di un altro comando. Il numero
dell'ordine contiene l'anno: dal 2027 l'esempio diventa `F27-114`.

Gli errori sono in formato Problem Details, con la spiegazione in italiano nel campo `detail`.

### Usare SQL Server

```
Database__Tipo=SqlServer
Database__Connessione=Server=...;Database=CommessaPronta;...
Demo=false
```

Con `Demo=true` i dati si azzerano a ogni avvio: mai su un database vero.

## Limiti

- Non c'è l'accesso con utente e password, e per questo la demo risponde solo sul PC che la avvia (`localhost`): per usarla
  da un tablet vero andrebbe prima aggiunto.
- Il database si crea da solo ma non si aggiorna: se cambiano le tabelle servirebbero le *migrations*.
- In un ordine ogni articolo compare una volta sola, con una sola data di consegna.
- La bolla non ha un'unità di misura: si usa quella dell'articolo. Se l'ordine è in metri e sulla bolla c'è scritto
  «2 barre», il programma carica 2 metri senza avvisare. Chi inserisce la bolla deve convertire.
- I giorni per lavorare il pezzo non esistono: se il materiale arriva il giorno stesso della consegna, la commessa è
  gialla.
- Un'eccezione risolta non registra chi ha deciso né quando.
- `Scarta` rifiuta tutta la riga, non solo la parte in più.
- Commesse, ordini e articoli si leggono soltanto: in un'azienda arriverebbero dal gestionale.

## Uso dell'intelligenza artificiale

- **Dove**: specifica, codice, dati finti, test e questo README sono stati scritti con Claude Code, un assistente AI,
  su richiesta di chi presenta il progetto.
- **Cosa è stato controllato, sempre dall'assistente**: i test automatici, richieste vere a ogni indirizzo dell'API,
  il percorso completo nel browser e una prova in cui si rompeva una regola alla volta per vedere se i test se ne
  accorgevano.
- **Cosa non è stato controllato**: l'esecuzione su SQL Server e su GitHub Actions, un tablet vero, un lettore di
  schermo e l'uso in un'azienda vera.
- Il programma non contiene AI: semaforo e riscontro sono regole scritte nel codice.

## In English

Commessa Pronta ("Job Ready") is a demo for a small stainless-steel workshop.
It answers one question: which jobs can start today?
Supplier delivery notes are matched against purchase orders, line by line.
Unknown codes, items not ordered and excess quantities wait for a person to decide.
Stock is always the sum of its movements and is never stored as a separate number.
Each open job gets a traffic light, with the reason for every item; urgent jobs get material first.
Built with C#, .NET 10, ASP.NET Core Minimal APIs, EF Core and React.
It runs on SQLite; the same test suite is set up to run on SQL Server in GitHub Actions (not run yet).
Start it with `dotnet run --project server` and open <http://localhost:5081>.
Company, customers, suppliers and data are invented. The code was written with an AI assistant, as stated above.

## Licenza

[MIT](LICENSE)

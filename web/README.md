# Commessa Pronta: le schermate

La parte web di Commessa Pronta, in React e TypeScript. Azienda, clienti, fornitori e dati sono inventati.

| Schermata | Per chi | Cosa fa |
|---|---|---|
| Commesse | titolare | Elenco per consegna con il semaforo. Toccando una riga si vede cosa manca e quando arriva |
| Reparto | operaio | Solo le commesse che possono partire, con pulsanti grandi e una conferma |
| Bolle | chi riceve la merce | Inserimento di una bolla e soluzione delle righe che non tornano con l'ordine |
| Magazzino | ufficio | Giacenza, impegnata, libera e in arrivo per ogni articolo |

## Avvio

Serve Node 24 o più recente.

```
npm ci
npm run finto     schermate con dati finti, senza il server: http://localhost:5181
npm run dev       schermate collegate al server vero, che deve essere acceso sulla porta 5081
npm test          test
npm run build     controlla i tipi e compila in ../server/wwwroot
```

## Come è fatto

- `src/tipi.ts`: le risposte del server, come scritte nel contratto delle API.
- `src/api.ts`: l'unico punto che chiama il server. Trasforma ogni errore in una frase da mostrare.
- `src/commesse.ts`, `bolle.ts`, `magazzino.ts`, `formati.ts`: le regole delle schermate, senza React, quindi facili da provare.
- `src/schermate`: una schermata per file. `src/componenti`: i pezzi usati da più schermate.
- `finto`: un server finto con le stesse risposte. **Non applica le regole vere**: avviare una commessa o registrare una bolla lì non cambia il magazzino. Quei calcoli li fa solo il server in C#.

Dipendenze del programma: React e il carattere Saira (licenza OFL), incluso nella compilazione. Niente librerie grafiche: anche le linee di quota sono SVG scritto a mano.

## Scelte da conoscere

- **Il semaforo ha colore, forma e parola** (cerchio, triangolo, quadrato), così si capisce anche senza distinguere i colori.
- **La consegna è disegnata come una quota**: la linea va da oggi alla consegna, il rombo segna l'arrivo del materiale. Se il rombo cade oltre la freccia, arriva tardi.
- **«1.250» viene rifiutato** nelle quantità: può voler dire milleduecentocinquanta o uno virgola venticinque, e sbagliare falserebbe il magazzino.
- **In reparto i dati vecchi restano visibili** se la rete cade, con un avviso. Se una commessa non può più partire, la risposta giusta la dà comunque il server.

## Cosa manca

- Non c'è un accesso con utente e password.
- Commesse, ordini e articoli si vedono ma non si inseriscono da qui.

## Uso delle AI

Il codice di questa cartella è stato scritto con Claude Code (Anthropic), a partire da un contratto scritto prima. Sono stati eseguiti il controllo dei tipi, i test e una prova da tastiera, e le schermate sono state guardate a 1366×768, 1024×768, 768×1024 e 390×844. Poi le pagine compilate sono state provate nel browser con il server vero, dalla bolla all'avvio della commessa. Non sono state provate su un tablet vero né con un lettore di schermo.

## In English

The web front end of Commessa Pronta, a small tool for an invented stainless steel workshop.
It shows which jobs can start, based on the material in stock and on incoming orders.
Built with React, TypeScript and Vite, with no UI library.
There are four screens: jobs, shop floor, delivery notes and stock.
The traffic light always uses colour, shape and a word.
Each job is drawn like a dimension line on a technical drawing: today to delivery, with a mark where missing material arrives.
`npm run finto` runs it with a fake API, `npm test` runs the tests, `npm run build` compiles it.
Business rules live in the C# server; the fake API only returns sample data.
All companies, people and data are made up.
The code was written with Claude Code; the section above says what was checked.

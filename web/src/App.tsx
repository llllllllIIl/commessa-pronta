import { useEffect, useState } from 'react'
import { Bolle } from './schermate/Bolle'
import { Commesse } from './schermate/Commesse'
import { DettaglioBolla } from './schermate/DettaglioBolla'
import { Magazzino } from './schermate/Magazzino'
import { NuovaBolla } from './schermate/NuovaBolla'
import { Reparto } from './schermate/Reparto'

const VOCI = [
  { pagina: 'commesse', nome: 'Commesse' },
  { pagina: 'reparto', nome: 'Reparto' },
  { pagina: 'bolle', nome: 'Bolle' },
  { pagina: 'magazzino', nome: 'Magazzino' },
]

/** L'indirizzo dopo il cancelletto, diviso in parti: "#/bolle/12" diventa ["bolle", "12"]. */
function useRotta(): string[] {
  const [hash, setHash] = useState(location.hash)
  useEffect(() => {
    const aggiorna = () => setHash(location.hash)
    window.addEventListener('hashchange', aggiorna)
    return () => window.removeEventListener('hashchange', aggiorna)
  }, [])
  return hash.replace(/^#\//, '').split('/')
}

export function App() {
  const [scelta, id] = useRotta()
  const voce = VOCI.find((v) => v.pagina === scelta) ?? VOCI[0]

  useEffect(() => {
    document.title = `${voce.nome} | Commessa Pronta`
  }, [voce])

  // Aprire una commessa nell'elenco non deve far saltare la pagina; aprire una bolla sì.
  const schermata = voce.pagina === 'bolle' ? `bolle/${id}` : voce.pagina
  // Le graffe servono: nei browser recenti scrollTo restituisce una Promise e React non la accetta.
  useEffect(() => {
    window.scrollTo(0, 0)
  }, [schermata])

  return (
    <>
      <header className="testata">
        <p className="marchio">
          <strong>Commessa Pronta</strong> <span>Inox Piave Srl, azienda inventata</span>
        </p>
        <nav aria-label="Schermate">
          {VOCI.map((v) => (
            <a key={v.pagina} href={`#/${v.pagina}`} aria-current={v === voce ? 'page' : undefined}>
              {v.nome}
            </a>
          ))}
        </nav>
      </header>
      <main>
        {voce.pagina === 'commesse' && <Commesse aperta={Number(id)} />}
        {voce.pagina === 'reparto' && <Reparto />}
        {voce.pagina === 'bolle' && !id && <Bolle />}
        {voce.pagina === 'bolle' && id === 'nuova' && <NuovaBolla />}
        {voce.pagina === 'bolle' && id && id !== 'nuova' && <DettaglioBolla key={id} id={Number(id)} />}
        {voce.pagina === 'magazzino' && <Magazzino />}
      </main>
    </>
  )
}

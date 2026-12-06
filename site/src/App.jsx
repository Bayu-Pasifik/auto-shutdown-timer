import { useEffect, useState } from 'react'
import Reveal from './Reveal.jsx'

const REPO = 'https://github.com/Bayu-Pasifik/auto-shutdown-timer'
const RELEASES = `${REPO}/releases/latest`
const IMG = `${import.meta.env.BASE_URL}img/`

const SHOTS = [
  { id: 'timer', label: 'Timer', file: 'timer.png', text: 'Mulai dari 1 menit sampai 24 jam. Pilih shutdown, restart, sleep, hibernate, atau matikan layar saja.' },
  { id: 'jadwal', label: 'Jadwal', file: 'jadwal.png', text: 'Jadwal harian per hari dalam seminggu. Atur sekali, jalan terus.' },
  { id: 'idle', label: 'Idle', file: 'idle.png', text: 'Aksi setelah tidak ada input keyboard atau mouse. Bisa abaikan saat media memutar suara.' },
  { id: 'simpan', label: 'Simpan', file: 'simpan.png', text: 'Pilih aplikasi yang disimpan otomatis sebelum komputer mati. Tambah editor sendiri.' },
]

const FEATURES = [
  { n: '01', title: 'Timer fleksibel', text: '1 menit sampai 24 jam. Jeda, lanjut, batal, atau tunda 15 menit dari jendela peringatan.' },
  { n: '02', title: 'Jadwal harian', text: 'Waktu berbeda untuk tiap hari dalam seminggu.' },
  { n: '03', title: 'Deteksi idle', text: 'Matikan layar lebih cepat dari shutdown. Tidak menghitung saat media sedang memutar suara.' },
  { n: '04', title: 'Simpan otomatis', text: 'Word, Excel, PowerPoint, Notepad, Notepad++, VS Code, plus editor kustom buatanmu.' },
  { n: '05', title: 'Peringatan aman', text: 'Hitung mundur 15 sampai 120 detik yang bisa dibatalkan. Jika simpan gagal, shutdown bisa ditahan.' },
  { n: '06', title: 'Ringan dan privat', text: 'Tray, hotkey global, tema gelap atau terang, bahasa Indonesia dan Inggris. Tidak ada koneksi jaringan.' },
]

const ACTIONS = ['Shutdown', 'Restart', 'Sleep', 'Hibernate', 'Matikan layar']

function Hero() {
  const [ready, setReady] = useState(false)
  useEffect(() => {
    const t = requestAnimationFrame(() => setReady(true))
    return () => cancelAnimationFrame(t)
  }, [])

  return (
    <header className={`hero ${ready ? 'is-ready' : ''}`}>
      <div className="hero__bg" aria-hidden="true" />
      <nav className="nav">
        <a className="nav__brand" href="#top">
          <img src={`${IMG}icon.png`} alt="" width="28" height="28" />
          Auto Shutdown Timer
        </a>
        <div className="nav__links">
          <a href="#fitur">Fitur</a>
          <a href="#tampilan">Tampilan</a>
          <a href="#pasang">Pasang</a>
          <a href={REPO} rel="noreferrer">GitHub</a>
        </div>
      </nav>

      <div className="hero__inner" id="top">
        <p className="eyebrow">Windows 10 / 11 · Gratis · Offline</p>
        <h1 className="hero__title">
          <span className="line"><span>Matikan PC</span></span>
          <span className="line"><span>otomatis.</span></span>
          <span className="line line--accent"><span>Simpan dulu.</span></span>
        </h1>
        <p className="hero__lead">
          Timer, jadwal harian, dan deteksi idle untuk menjaga monitor dari burn-in.
          Sebelum komputer mati, pekerjaan yang belum tersimpan disimpan otomatis.
        </p>
        <div className="hero__cta">
          <a className="btn btn--primary" href={RELEASES} rel="noreferrer">Unduh untuk Windows</a>
          <a className="btn" href={REPO} rel="noreferrer">Lihat kode</a>
        </div>
        <ul className="chips" aria-label="Aksi yang didukung">
          {ACTIONS.map((a) => <li key={a}>{a}</li>)}
        </ul>
      </div>

      <div className="hero__shot">
        <img src={`${IMG}timer.png`} alt="Jendela Timer Auto Shutdown Timer" width="500" height="750" />
      </div>
    </header>
  )
}

function Features() {
  return (
    <section className="section" id="fitur">
      <Reveal as="h2" className="section__title" variant="up">Semua yang perlu, tanpa ribet.</Reveal>
      <div className="grid">
        {FEATURES.map((f, i) => (
          <Reveal key={f.n} variant={i % 2 ? 'left' : 'up'} delay={(i % 3) * 90} className="card">
            <span className="card__n">{f.n}</span>
            <h3>{f.title}</h3>
            <p>{f.text}</p>
          </Reveal>
        ))}
      </div>
    </section>
  )
}

function Showcase() {
  const [active, setActive] = useState(0)
  const shot = SHOTS[active]

  return (
    <section className="section" id="tampilan">
      <Reveal as="h2" className="section__title" variant="up">Satu jendela, empat cara.</Reveal>
      <div className="showcase">
        <Reveal variant="left" className="showcase__tabs">
          <div role="tablist" aria-label="Tampilan aplikasi">
            {SHOTS.map((s, i) => (
              <button
                key={s.id}
                role="tab"
                aria-selected={i === active}
                className={i === active ? 'tab is-active' : 'tab'}
                onClick={() => setActive(i)}
              >
                {s.label}
              </button>
            ))}
          </div>
          <p key={shot.id} className="showcase__text">{shot.text}</p>
        </Reveal>

        <Reveal variant="circle" className="showcase__frame">
          {/* key remount replays the wipe animation on each tab change */}
          <img
            key={shot.id}
            className="showcase__img"
            src={`${IMG}${shot.file}`}
            alt={`Tab ${shot.label}`}
            width="500"
            height="750"
          />
        </Reveal>
      </div>
    </section>
  )
}

function Install() {
  return (
    <section className="section" id="pasang">
      <Reveal variant="wipe" className="install">
        <h2>Unduh, ekstrak, jalankan.</h2>
        <p>
          Zip portabel, self-contained. Tidak perlu .NET, tidak perlu installer.
          Pengaturan tersimpan di <code>%APPDATA%\AutoShutdownTimer\</code>.
        </p>
        <div className="hero__cta">
          <a className="btn btn--primary" href={RELEASES} rel="noreferrer">Unduh rilis terbaru</a>
          <a className="btn btn--ghost" href={`${REPO}#batasan-yang-perlu-diketahui`} rel="noreferrer">Baca batasan</a>
        </div>
      </Reveal>
    </section>
  )
}

export default function App() {
  // Page is rendered client-side, so the browser's native #hash scroll runs too early.
  useEffect(() => {
    const id = decodeURIComponent(window.location.hash.slice(1))
    if (id) document.getElementById(id)?.scrollIntoView()
  }, [])

  return (
    <>
      <Hero />
      <main>
        <Features />
        <Showcase />
        <Install />
      </main>
      <footer className="footer">
        <span>Auto Shutdown Timer</span>
        <a href={REPO} rel="noreferrer">github.com/Bayu-Pasifik/auto-shutdown-timer</a>
      </footer>
    </>
  )
}

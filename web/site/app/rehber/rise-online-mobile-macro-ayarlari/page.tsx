import type { Metadata } from "next";
import { Check, Cpu, Gamepad2, MonitorUp, Zap } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  title: "Rise Online Mobile Macro Ayarlari",
  description: "Rise Online Mobile macro ayarlari: emulator pencere secimi, Smart Z/R, HP MP alanlari, preset, mekanik guard ve dusuk CPU BabeMacro kurulumu.",
  alternates: { canonical: "/rehber/rise-online-mobile-macro-ayarlari" },
  openGraph: {
    title: "Rise Online Mobile Macro Ayarlari",
    description: "BabeMacro Rise Online Mobile modulunde ilk kurulum ve stabil farm ayarlari.",
    url: `${siteUrl}/rehber/rise-online-mobile-macro-ayarlari`,
    images: ["/babemacro-banner.png"]
  }
};

const checklist = [
  "Login sonrasi Rise Online Mobile modulunu sec.",
  "Pencere Sec ile emulator/render penceresini bagla.",
  "Modul Preseti komutuyla HP/MP, Smart Z/R ve OCR baslangiclarini uygula.",
  "HP ve MP alanlarini kendi ekrana gore yeniden secip Kalibre et.",
  "Izle panelinde loop, OCR ve input metriklerini kontrol et.",
  "Akici UI modu ile cok clientta pencere surukleme ve scroll yukunu azalt."
];

export default function RiseGuidePage() {
  return (
    <main>
      <section className="sub-hero rise">
        <nav className="nav" aria-label="Ana navigasyon">
          <strong>BabeMacro</strong>
          <div><a href="/">Ana sayfa</a><a href="/rise-online-mobile-macro">Rise</a><a href="/rehber">Rehber</a></div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">Rise Online Mobile macro</p>
          <h1>Rise Ayarlari</h1>
          <p className="lead">BabeMacro Rise modulunde emulator hedefleme, Smart Z/R, dusuk CPU farm, HP/MP kalibrasyonu ve Client izleme icin pratik kurulum sirasi.</p>
        </div>
      </section>
      <section className="section module-detail">
        <div className="module-grid">
          <article><Gamepad2 /><strong>Modul</strong><span>Rise Online Mobile profili pencere anahtarlari ve baslangic presetleriyle gelir.</span></article>
          <article><MonitorUp /><strong>Hedef</strong><span>Emulator render penceresi secilir; client yeniden acildiginda profil hedefi korunur.</span></article>
          <article><Zap /><strong>Smart Z/R</strong><span>Z hedef yenileme, R temel saldiri, burst ve jitter ayarlari client bazli tutulur.</span></article>
          <article><Cpu /><strong>Performans</strong><span>Dusuk Yuk client modu ve Akici UI modu coklu clientta donma hissini azaltir.</span></article>
        </div>
      </section>
      <section className="section faq">
        <div className="faq-list">
          {checklist.map((item) => <article key={item}><h3><Check size={16} /> Adim</h3><p>{item}</p></article>)}
        </div>
      </section>
    </main>
  );
}

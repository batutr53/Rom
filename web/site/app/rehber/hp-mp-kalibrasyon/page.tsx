import type { Metadata } from "next";
import { Activity, Check, Cpu, Gauge, Save } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  title: "HP MP Macro Kalibrasyon Rehberi",
  description: "BabeMacro HP MP macro kalibrasyon rehberi: bar alani secimi, renk toleransi, esik yuzdesi, cooldown, preview ve profil yedegi kontrol listesi.",
  alternates: { canonical: "/rehber/hp-mp-kalibrasyon" },
  openGraph: {
    title: "HP MP Macro Kalibrasyon Rehberi",
    description: "HP/MP bar okuma ve otomatik tus aksiyonlari icin BabeMacro kalibrasyon adimlari.",
    url: `${siteUrl}/rehber/hp-mp-kalibrasyon`,
    images: ["/babemacro-banner.png"]
  }
};

const steps = [
  "HP Alan Sec ve MP Alan Sec ile sadece barin dolu/bos bolgesini kapsayan dar alan sec.",
  "Kalibre komutuyla dolu ve bos renkleri kaydet.",
  "Esik yuzdesini risk seviyene gore ayarla; HP icin daha yuksek, MP icin daha dusuk deger kullan.",
  "Cooldown degerini potion veya skill animasyon suresine gore fazla sik olmayacak sekilde ayarla.",
  "Izle panelinde HP/MP yuzdesi, son input ve loop metriklerini takip et.",
  "Profil sekmesinden yedek alarak stabil ayari sakla."
];

export default function HpMpGuidePage() {
  return (
    <main>
      <section className="sub-hero rise">
        <nav className="nav" aria-label="Ana navigasyon">
          <strong>BabeMacro</strong>
          <div><a href="/">Ana sayfa</a><a href="/hp-mp-macro">HP MP</a><a href="/rehber">Rehber</a></div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">HP MP macro</p>
          <h1>Kalibrasyon</h1>
          <p className="lead">BabeMacro HP/MP izleyicileri bar alanini, renk toleransini, esik yuzdesini ve cooldown degerlerini client bazli saklar.</p>
        </div>
      </section>
      <section className="section module-detail">
        <div className="module-grid module-icons">
          <article><Gauge /><strong>Alan</strong><span>Gereksiz UI ogelerini almayan dar bar alani daha stabil okuma verir.</span></article>
          <article><Activity /><strong>Esik</strong><span>Esik yuzdesi tetikleme noktasidir; hysteresis dalgalanmayi azaltir.</span></article>
          <article><Cpu /><strong>Performans</strong><span>Preview sadece secili clientta aktif tutulur; cok clientta Akici UI modu tercih edilir.</span></article>
          <article><Save /><strong>Yedek</strong><span>Profil gecmisi ekraniyla iyi ayari geri donulebilir hale getir.</span></article>
        </div>
      </section>
      <section className="section faq">
        <div className="faq-list">
          {steps.map((item) => <article key={item}><h3><Check size={16} /> Kontrol</h3><p>{item}</p></article>)}
        </div>
      </section>
    </main>
  );
}

import type { Metadata } from "next";
import Link from "next/link";
import { Check, Layers3, MonitorUp, ShieldCheck, Zap } from "lucide-react";

export const metadata: Metadata = {
  title: "Rise Online Mobile Macro",
  description: "BabeMacro Rise Online Mobile icin Smart Z/R, HP/MP takip, mob OCR, party heal, party buff, Mekanik Guard, 3 Client standart ve 30 gunluk pakette sinirsiz Client destekli Windows macro moduludur.",
  alternates: {
    canonical: "/rise-online-mobile-macro"
  },
  keywords: [
    "Rise Online Mobile macro",
    "Rise Mobile macro",
    "Rise Online HP MP macro",
    "Rise Online auto attack",
    "BabeMacro Rise Online Mobile"
  ]
};

const features = [
  "Emulator pencere hedefleme ve client bazli profil",
  "Low CPU farm preseti ve Smart Z/R dongusu",
  "HP/MP bar okuma, renk kalibrasyonu ve canli onizleme",
  "Mob ismi OCR ve mekanik sinyalde manuel guard",
  "30 gunluk pakette sinirsiz Client yetkisi"
];

export default function RiseOnlineMobileMacroPage() {
  return (
    <main>
      <section className="sub-hero rise">
        <nav className="nav" aria-label="Rise Online Mobile navigasyon">
          <strong>BabeMacro</strong>
          <div>
            <Link href="/">Ana sayfa</Link>
            <Link href="/knight-online-macro">Knight Online</Link>
            <Link href="/#pricing">Fiyatlar</Link>
          </div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">Rise Online Mobile macro modulu</p>
          <h1>Rise Online Mobile Macro</h1>
          <p className="lead">Rise Online Mobile icin dusuk CPU farm, Smart Z/R, HP/MP takip, mob OCR, party destek modulleri ve client yonetimini tek BabeMacro profilinde toplayin.</p>
          <div className="hero-actions">
            <Link className="primary" href="/#pricing">Paketleri gor</Link>
            <Link className="secondary" href="/#features">Ozellikleri incele</Link>
          </div>
        </div>
      </section>

      <section className="section module-detail">
        <div className="section-heading">
          <p className="eyebrow">Hazir Rise profili</p>
          <h2>Emulator odakli stabil macro akisi</h2>
          <p>Rise Online Mobile modulu, BabeMacro ortak cekirdeginin ustune emulator pencere anahtarlari, Low CPU Farm preseti, varsayilan HP/MP alanlari ve mob OCR kalibrasyon akislarini getirir.</p>
        </div>
        <div className="module-grid">
          {features.map((feature) => (
            <article key={feature}>
              <Check />
              <span>{feature}</span>
            </article>
          ))}
        </div>
      </section>

      <section className="section feature-grid module-icons">
        <article className="feature"><div className="feature-icon"><Zap /></div><h3>Smart Z/R</h3><p>Hedef yenileme, R dongusu, jitter ve burst sayilari client bazli ayarlanir.</p></article>
        <article className="feature"><div className="feature-icon"><MonitorUp /></div><h3>Canli izleme</h3><p>HP/MP, son input, loop suresi ve guard durumu tek monitor panelinde gorulur.</p></article>
        <article className="feature"><div className="feature-icon"><Layers3 /></div><h3>Client sistemi</h3><p>3 Client standarttir; 30 gunluk pakette sinirsiz Client eklenebilir.</p></article>
        <article className="feature"><div className="feature-icon"><ShieldCheck /></div><h3>Mekanik Guard</h3><p>Belirlenen ekrandaki sinyali algilar, makroyu durdurur ve manuel devam bekler.</p></article>
      </section>
    </main>
  );
}

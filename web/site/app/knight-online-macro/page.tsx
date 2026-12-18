import type { Metadata } from "next";
import Link from "next/link";
import { Check, Crosshair, Layers3, MonitorUp, ShieldCheck } from "lucide-react";

export const metadata: Metadata = {
  title: "Knight Online Macro",
  description: "BabeMacro Knight Online icin archer farm preseti, Smart Z/R, HP/MP takip, mob OCR, client yonetimi, Mekanik Guard ve 30 gunluk pakette sinirsiz Client destekli Windows macro altyapisi sunar.",
  alternates: {
    canonical: "/knight-online-macro"
  },
  keywords: [
    "Knight Online macro",
    "KO macro",
    "Knight Online archer macro",
    "Knight Online HP MP macro",
    "BabeMacro Knight Online"
  ]
};

const features = [
  "Rogue Archer Farm baslangic preseti",
  "KO pencere ve process anahtar kelime profili",
  "Mob/slot listesi ve OCR alan kalibrasyonu",
  "Farm, PK ve support presetleriyle genisletilebilir altyapi",
  "Trial/7/15 gun 3 Client, 30 gun sinirsiz Client"
];

export default function KnightOnlineMacroPage() {
  return (
    <main>
      <section className="sub-hero knight">
        <nav className="nav" aria-label="Knight Online navigasyon">
          <strong>BabeMacro</strong>
          <div>
            <Link href="/">Ana sayfa</Link>
            <Link href="/rise-online-mobile-macro">Rise Online Mobile</Link>
            <Link href="/#pricing">Fiyatlar</Link>
          </div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">Knight Online macro modulu</p>
          <h1>Knight Online Macro</h1>
          <p className="lead">Knight Online icin archer farm baslangic preseti, Smart Z/R dongusu, HP/MP okuma, mob OCR ve client bazli profil yapisini BabeMacro icinde kullanin.</p>
          <div className="hero-actions">
            <Link className="primary" href="/#pricing">Paketleri gor</Link>
            <Link className="secondary" href="/#features">Ozellikleri incele</Link>
          </div>
        </div>
      </section>

      <section className="section module-detail">
        <div className="section-heading">
          <p className="eyebrow">Knight beta modulu</p>
          <h2>Archer farmdan genis preset kutuphanesine</h2>
          <p>Knight Online modulu archer farm varsayilaniyla baslar; warrior, assassin, priest ve mage presetleriyle ayni cekirdekte farkli karakter akislarini yonetmek icin hazir altyapi saglar.</p>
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
        <article className="feature"><div className="feature-icon"><Crosshair /></div><h3>Archer 3-5</h3><p>Archer farm icin 3-5 odakli combo ve hedef yenileme ayarlari hazir gelir.</p></article>
        <article className="feature"><div className="feature-icon"><MonitorUp /></div><h3>OCR kalibrasyon</h3><p>Mob ismi ve mekanik alan crop onizlemesiyle okuma alanlari daha hizli ayarlanir.</p></article>
        <article className="feature"><div className="feature-icon"><Layers3 /></div><h3>Client kopyalama</h3><p>Bir client ayari digerlerine kopyalanir; sinirsiz Client 30 gunluk paketle acilir.</p></article>
        <article className="feature"><div className="feature-icon"><ShieldCheck /></div><h3>Lisansli kullanim</h3><p>Cihaz bagli lisans, key ile sure uzatma ve hesap ekraninda bitis saati bulunur.</p></article>
      </section>
    </main>
  );
}

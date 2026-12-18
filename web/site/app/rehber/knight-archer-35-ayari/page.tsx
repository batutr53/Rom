import type { Metadata } from "next";
import { Check, Crosshair, Layers3, Timer, Zap } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  title: "Knight Online Archer 3-5 Macro Ayari",
  description: "Knight Online archer 3-5 macro ayari: BabeMacro Knight modulu, skill sirasi, cooldown, Z/R akisi, mob OCR kisiti ve Client preset rehberi.",
  alternates: { canonical: "/rehber/knight-archer-35-ayari" },
  openGraph: {
    title: "Knight Online Archer 3-5 Macro Ayari",
    description: "BabeMacro ile Knight archer farm presetini kurmak icin pratik ayar rehberi.",
    url: `${siteUrl}/rehber/knight-archer-35-ayari`,
    images: ["/babemacro-banner.png"]
  }
};

const items = [
  { icon: <Layers3 />, title: "Preset", text: "Knight Online modulunde Rogue Archer Farm presetini sec ve Uygula komutuyla combo builder'a aktar." },
  { icon: <Zap />, title: "Z/R Akisi", text: "Target acquire Z, temel saldiri R ve skill sonrasi R secenekleri client bazli ayarlanir." },
  { icon: <Timer />, title: "Cooldown", text: "3-5 akisi icin skill cooldown ve global delay degerlerini slot performansina gore dusukten yuksege test et." },
  { icon: <Crosshair />, title: "Mob Kisit", text: "OCR alanini mob ismine gore sec; hedef kaybi metriklerini Izle panelinden takip et." }
];

export default function KnightArcherGuidePage() {
  return (
    <main>
      <section className="sub-hero knight">
        <nav className="nav" aria-label="Ana navigasyon">
          <strong>BabeMacro</strong>
          <div><a href="/">Ana sayfa</a><a href="/knight-online-macro">Knight</a><a href="/rehber">Rehber</a></div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">Knight Online macro</p>
          <h1>Archer 3-5</h1>
          <p className="lead">Knight Online icin archer farm baslangic ayari; skill sirasi, cooldown, Z/R dongusu, mob kisiti ve preset aktarimi tek rehberde.</p>
        </div>
      </section>
      <section className="section module-detail">
        <div className="module-grid module-icons">
          {items.map((item) => <article key={item.title}>{item.icon}<strong>{item.title}</strong><span>{item.text}</span></article>)}
        </div>
      </section>
      <section className="section faq">
        <div className="faq-list">
          {["Pencere Sec", "Rogue Archer Farm preset", "Skill sirasi kontrolu", "Mob OCR alani", "Izle paneli loop kontrolu", "Profil yedegi"].map((item) => (
            <article key={item}><h3><Check size={16} /> {item}</h3><p>BabeMacro ana uygulamasinda client bazli kaydedilir ve tekrar kullanilir.</p></article>
          ))}
        </div>
      </section>
    </main>
  );
}

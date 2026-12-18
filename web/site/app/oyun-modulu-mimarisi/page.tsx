import type { Metadata } from "next";
import { Cpu, Gamepad2, Layers3, MonitorCog } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  title: "BabeMacro Oyun Modulu Mimarisi",
  description: "BabeMacro oyun modulu mimarisi: Rise Online Mobile, Knight Online, genel MMORPG profil paketleri, ortak HP MP, OCR, input ve preset cekirdegi.",
  alternates: { canonical: "/oyun-modulu-mimarisi" },
  openGraph: {
    title: "BabeMacro Oyun Modulu Mimarisi",
    description: "Tek lisans, oyun bazli modul paketleri ve ortak macro cekirdegi.",
    url: `${siteUrl}/oyun-modulu-mimarisi`,
    images: ["/babemacro-banner.png"]
  }
};

const modules = [
  { icon: <Gamepad2 />, title: "Rise Online Mobile", text: "Emulator anahtarlari, dusuk CPU farm, HP/MP ve mekanik guard akislariyla gelir." },
  { icon: <Layers3 />, title: "Knight Online", text: "Archer, assassin, priest ve mage presetleriyle beta oyun modulu olarak ayrilir." },
  { icon: <Cpu />, title: "Genel MMORPG", text: "Yeni oyunlar icin bos ama calisir profil, bar alanlari ve OCR mantigi ayni cekirdegi kullanir." },
  { icon: <MonitorCog />, title: "Ortak cekirdek", text: "Lisans, Client yonetimi, input, capture, OCR, diagnostics, updater ve profil yedegi tekrar kullanilir." }
];

export default function GameModuleArchitecturePage() {
  return (
    <main>
      <section className="sub-hero knight">
        <nav className="nav" aria-label="Ana navigasyon">
          <strong>BabeMacro</strong>
          <div><a href="/">Ana sayfa</a><a href="/mmorpg-macro">MMORPG</a><a href="/macro-presetleri">Presetler</a></div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">Moduler macro mimarisi</p>
          <h1>Oyun Modulleri</h1>
          <p className="lead">BabeMacro login sonrasi oyun modulu secerek acilir. Her oyun kendi preset, pencere anahtari ve varsayilan ayarlarini alir; ortak macro cekirdegi tekrar kullanilir.</p>
        </div>
      </section>
      <section className="section module-detail">
        <div className="section-heading"><p className="eyebrow">Genisleme plani</p><h2>Yeni oyun eklemek daha hizli</h2><p>Modul pack yapisi sayesinde HP/MP, mob OCR, tus basma, Client yonetimi ve diagnostics tekrar yazilmaz; sadece oyun ozel preset ve pencere kurallari eklenir.</p></div>
        <div className="module-grid module-icons">
          {modules.map((item) => <article key={item.title}>{item.icon}<strong>{item.title}</strong><span>{item.text}</span></article>)}
        </div>
      </section>
    </main>
  );
}

import type { Metadata } from "next";
import { Copy, Layers3, Sparkles, Wand2 } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  title: "Macro Presetleri ve Hazir Ayarlar",
  description: "BabeMacro hazir presetleri; Rise Low CPU Farm, Warrior Farm, Priest Support, Knight Archer 3-5, Assassin Combo, Mage Farm ve genel MMORPG safe farm ayarlari sunar.",
  alternates: { canonical: "/macro-presetleri" },
  openGraph: {
    title: "BabeMacro Macro Presetleri",
    description: "Hazir preset kutuphanesi, import/export ve client bazli ayar kopyalama.",
    url: `${siteUrl}/macro-presetleri`,
    images: ["/babemacro-banner.png"]
  }
};

export default function MacroPresetleriPage() {
  return (
    <main>
      <section className="sub-hero knight">
        <nav className="nav" aria-label="Ana navigasyon">
          <strong>BabeMacro</strong>
          <div><a href="/">Ana sayfa</a><a href="/client-yonetimi">Client</a><a href="/macro-kurulum-rehberi">Kurulum</a></div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">Hazir ayarlar</p>
          <h1>Macro Presetleri</h1>
          <p className="lead">Hazir preset kutuphanesi ile secili clienta farm, support veya test ayarlari uygulanir. Preset dosyalari hedef pencere tasimaz, bu sayede farkli makinada guvenli tekrar kullanilir.</p>
        </div>
      </section>
      <section className="section module-detail">
        <div className="module-grid module-icons">
          <article><Sparkles /><strong>Rise Presetleri</strong><span>Low CPU Farm, Warrior Farm ve Priest Support.</span></article>
          <article><Wand2 /><strong>Knight Presetleri</strong><span>Archer 3-5, Assassin Combo ve Mage Farm.</span></article>
          <article><Copy /><strong>Import Export</strong><span>Client ayarlari preset dosyasi olarak tasinir.</span></article>
          <article><Layers3 /><strong>Gruplar</strong><span>Farm, Support ve Test clientlari ayri yonetilir.</span></article>
        </div>
      </section>
    </main>
  );
}

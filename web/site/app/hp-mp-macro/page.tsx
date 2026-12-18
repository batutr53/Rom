import type { Metadata } from "next";
import { Gauge, MousePointer2, ShieldCheck, Zap } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  title: "HP MP Macro ve Bar Okuma",
  description: "BabeMacro HP/MP macro sistemi; secilen bar alanini okur, esik ve hysteresis ile kontrollu pot/skill tuslari gonderir, profiler ve diagnostics ile stabil takip sunar.",
  alternates: { canonical: "/hp-mp-macro" },
  openGraph: {
    title: "BabeMacro HP MP Macro",
    description: "HP/MP bar okuma, esik, cooldown, profil yedegi ve client bazli can/mana otomasyonu.",
    url: `${siteUrl}/hp-mp-macro`,
    images: ["/babemacro-banner.png"]
  }
};

export default function HpMpMacroPage() {
  return (
    <main>
      <section className="sub-hero rise">
        <nav className="nav" aria-label="Ana navigasyon">
          <strong>BabeMacro</strong>
          <div><a href="/">Ana sayfa</a><a href="/mmorpg-macro">MMORPG Macro</a><a href="/client-yonetimi">Client</a></div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">HP MP macro</p>
          <h1>Bar Okuma</h1>
          <p className="lead">BabeMacro can ve mana barlarini client bazli okur, esik altinda kontrollu tus gonderir ve profil yedekleriyle ayarlari korur.</p>
        </div>
      </section>
      <section className="section module-detail">
        <div className="module-grid module-icons">
          <article><Gauge /><strong>Esik</strong><span>HP/MP icin yuzde, tolerans ve hysteresis ayarlari.</span></article>
          <article><Zap /><strong>Cooldown</strong><span>Ayni pot/skill tekrarini kontrollu bekleme ile sinirlar.</span></article>
          <article><MousePointer2 /><strong>Alan Secimi</strong><span>Overlay ile bar alani secilir ve crop onizleme ile test edilir.</span></article>
          <article><ShieldCheck /><strong>Diagnostics</strong><span>Okuma hatalarinda destek paketi ve loglar tek zip olur.</span></article>
        </div>
      </section>
    </main>
  );
}

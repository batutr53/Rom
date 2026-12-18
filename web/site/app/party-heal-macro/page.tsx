import type { Metadata } from "next";
import { HeartPulse, Layers3, ShieldCheck, Users } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  title: "Party Heal Macro ve Buff Takibi",
  description: "BabeMacro party heal macro sistemi; parti uyeleri icin HP takibi, select key, heal cooldown, buff/AC dongusu ve support client gruplari sunar.",
  alternates: { canonical: "/party-heal-macro" },
  openGraph: {
    title: "BabeMacro Party Heal Macro",
    description: "Party heal, buff, AC dongusu ve support client yonetimi.",
    url: `${siteUrl}/party-heal-macro`,
    images: ["/babemacro-banner.png"]
  }
};

export default function PartyHealMacroPage() {
  return (
    <main>
      <section className="sub-hero knight">
        <nav className="nav" aria-label="Ana navigasyon">
          <strong>BabeMacro</strong>
          <div><a href="/">Ana sayfa</a><a href="/client-yonetimi">Client</a><a href="/makro-lisans-paketleri">Paketler</a></div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">Party support</p>
          <h1>Party Heal Macro</h1>
          <p className="lead">Support clientlari icin parti uyeleri, heal esikleri, buff/AC donguleri ve grup bazli baslat/durdur akislari tek panelden yonetilir.</p>
        </div>
      </section>
      <section className="section module-detail">
        <div className="module-grid module-icons">
          <article><Users /><strong>8 Uye</strong><span>Parti uyeleri select key ve alan okuma ile takip edilir.</span></article>
          <article><HeartPulse /><strong>Heal Esigi</strong><span>Kritik HP ve tekrar heal gecikmesi client bazli ayarlanir.</span></article>
          <article><Layers3 /><strong>Support Grup</strong><span>Support clientlari grup komutlariyla toplu yonetilir.</span></article>
          <article><ShieldCheck /><strong>Guard</strong><span>Mekanik sinyal algilanirsa makro durur ve manuel devam bekler.</span></article>
        </div>
      </section>
    </main>
  );
}

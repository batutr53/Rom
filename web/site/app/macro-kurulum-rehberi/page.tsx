import type { Metadata } from "next";
import { CheckCircle2, Download, MonitorUp, Save } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  title: "BabeMacro Kurulum Rehberi",
  description: "BabeMacro kurulum rehberi: lisans girisi, oyun modulu secimi, pencere baglama, HP/MP alan secimi, OCR kalibrasyon, preset uygulama ve profil yedekleme adimlari.",
  alternates: { canonical: "/macro-kurulum-rehberi" },
  openGraph: {
    title: "BabeMacro Kurulum Rehberi",
    description: "Yeni kullanici icin ilk kurulum, preset, profil yedegi ve diagnostics adimlari.",
    url: `${siteUrl}/macro-kurulum-rehberi`,
    images: ["/babemacro-banner.png"]
  }
};

export default function MacroKurulumRehberiPage() {
  return (
    <main>
      <section className="sub-hero rise">
        <nav className="nav" aria-label="Ana navigasyon">
          <strong>BabeMacro</strong>
          <div><a href="/">Ana sayfa</a><a href="/mmorpg-macro">MMORPG Macro</a><a href="/hp-mp-macro">HP MP</a></div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">Kurulum rehberi</p>
          <h1>Ilk Kurulum</h1>
          <p className="lead">BabeMacro icindeki Kurulum komutu modul presetlerini uygular, pencere listesini yeniler ve HP/MP, OCR, guard, kaydet adimlarini tek akista takip ettirir.</p>
        </div>
      </section>
      <section className="section faq">
        <div className="faq-list">
          <article><h3><Download size={16} /> Lisans</h3><p>Giris yapilir veya key hesaba eklenir.</p></article>
          <article><h3><MonitorUp size={16} /> Pencere</h3><p>Oyun/emulator penceresi secilir.</p></article>
          <article><h3><CheckCircle2 size={16} /> Kalibrasyon</h3><p>HP/MP, mob OCR ve mekanik guard alanlari test edilir.</p></article>
          <article><h3><Save size={16} /> Yedek</h3><p>Profil kaydedilir ve yedek alinir.</p></article>
        </div>
      </section>
    </main>
  );
}

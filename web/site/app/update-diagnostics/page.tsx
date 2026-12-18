import type { Metadata } from "next";
import { Archive, Check, Download, ShieldCheck } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  title: "BabeMacro Update ve Diagnostics",
  description: "BabeMacro update ve diagnostics rehberi: production updater, SHA256 dogrulama, rollback yedegi, QA raporu, performans tavsiyesi ve destek paketi.",
  alternates: { canonical: "/update-diagnostics" },
  openGraph: {
    title: "BabeMacro Update ve Diagnostics",
    description: "Updater, diagnostics zip, QA skor ve admin destek ozetleri.",
    url: `${siteUrl}/update-diagnostics`,
    images: ["/babemacro-banner.png"]
  }
};

const features = [
  "Update manifesti surum, SHA256, paket adresi, yayin tarihi ve notlari tasir.",
  "Guncelleme indirilirken staging klasorune alinir ve hash dogrulanir.",
  "Kurulumdan once mevcut exe yedeklenir; hata halinde rollback denenir.",
  "Diagnostics zip icinde environment, runtime log, aktif profil, QA raporu ve performans tavsiyesi bulunur.",
  "Admin panel zip dosyasindan skor, QA uyarilari ve aksiyon plani cikarir.",
  "Destek kaydi diagnostics ozetinden otomatik notlarla doldurulabilir."
];

export default function UpdateDiagnosticsPage() {
  return (
    <main>
      <section className="sub-hero rise">
        <nav className="nav" aria-label="Ana navigasyon">
          <strong>BabeMacro</strong>
          <div><a href="/">Ana sayfa</a><a href="/rehber/diagnostics-destek-paketi">Diagnostics</a><a href="/satin-alma">Satin alma</a></div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">Bakim ve destek</p>
          <h1>Update</h1>
          <p className="lead">BabeMacro production updater ve diagnostics paketi, kullanicidan gelen sorunlari daha hizli ayiklamak ve surum gecislerini kontrollu yapmak icin tasarlandi.</p>
        </div>
      </section>
      <section className="section module-detail">
        <div className="module-grid module-icons">
          <article><Download /><strong>Updater</strong><span>Manifest, staging, SHA256 dogrulama ve rollback yedegiyle calisir.</span></article>
          <article><Archive /><strong>Diagnostics</strong><span>QA, performans, log ve aktif profil tek zip icinde toplanir.</span></article>
          <article><ShieldCheck /><strong>Admin destek</strong><span>Zip ozeti destek kaydina risk ve aksiyon olarak aktarilir.</span></article>
        </div>
      </section>
      <section className="section faq">
        <div className="faq-list">
          {features.map((item) => <article key={item}><h3><Check size={16} /> Ozellik</h3><p>{item}</p></article>)}
        </div>
      </section>
    </main>
  );
}

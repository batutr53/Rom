import type { Metadata } from "next";
import { Activity, Check, Gauge, MonitorCog } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  title: "Coklu Client Macro Performans Rehberi",
  description: "BabeMacro coklu Client performans rehberi: Akici UI modu, sanallastirilmis Izle paneli, profil sagligi, OCR araligi ve dusuk CPU farm ayarlari.",
  alternates: { canonical: "/rehber/coklu-client-performans" },
  openGraph: {
    title: "Coklu Client Macro Performans Rehberi",
    description: "3 Client standart kullanim ve 30 gunluk pakette sinirsiz Client icin stabil performans ayarlari.",
    url: `${siteUrl}/rehber/coklu-client-performans`,
    images: ["/babemacro-banner.png"]
  }
};

const checklist = [
  "3 Client uzeri kullanimda UI Performans Modu alanini Akici veya Dengeli Farm olarak ayarla.",
  "Izle panelinde filtre kullan; sadece calisan, hatali veya guard bekleyen Clientlari takip et.",
  "OCR araligini farm profiline gore 650-900 ms bandinda tut; testte hizli, farmda dengeli kullan.",
  "HP/MP preview ve detayli loglari sadece ayar yaparken acik birak.",
  "Profil Sagligi ekranindan hedefi olmayan aktif Clientlari otomatik pasife al.",
  "30 gunluk paket bitince sinirsiz Client hakki da biter; tekrar 30 gunluk paket gerekir."
];

export default function MultiClientPerformanceGuidePage() {
  return (
    <main>
      <section className="sub-hero knight">
        <nav className="nav" aria-label="Ana navigasyon">
          <strong>BabeMacro</strong>
          <div><a href="/">Ana sayfa</a><a href="/client-yonetimi">Client</a><a href="/rehber">Rehber</a></div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">Performans rehberi</p>
          <h1>Coklu Client</h1>
          <p className="lead">BabeMacro coklu Client yapisinda Izle paneli, profil sagligi, performans presetleri ve lisans yetkisi birlikte calisir.</p>
        </div>
      </section>

      <section className="section module-detail">
        <div className="module-grid module-icons">
          <article><Gauge /><strong>UI modu</strong><span>Akici mod pencere tasima, scroll ve liste yenileme yukunu dusurur.</span></article>
          <article><MonitorCog /><strong>Izle filtresi</strong><span>Calisan, aktif, hatali veya guard bekleyen Clientlari ayri takip eder.</span></article>
          <article><Activity /><strong>OCR ritmi</strong><span>Farmda gereksiz sik okuma azaltilir, CPU ve gecikme dengelenir.</span></article>
          <article><Check /><strong>Profil sagligi</strong><span>Hedefsiz aktif Client ve eksik template gibi hatalar tek ekrandan gorulur.</span></article>
        </div>
      </section>

      <section className="section faq">
        <div className="section-heading">
          <p className="eyebrow">Stabil kullanim</p>
          <h2>Coklu Client icin kontrol listesi</h2>
          <p>Bu adimlar donma, gec tepki, gereksiz OCR yuku ve lisans limiti kaynakli sorunlari azaltmak icin kullanilir.</p>
        </div>
        <div className="faq-list">
          {checklist.map((item) => <article key={item}><h3><Check size={16} /> Adim</h3><p>{item}</p></article>)}
        </div>
      </section>
    </main>
  );
}

import type { Metadata } from "next";
import { Copy, Gauge, Layers3, MonitorUp, ShieldCheck } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  title: "BabeMacro Client Yonetimi",
  description: "BabeMacro Client sistemi; 3 Client standart kullanim, 30 gunluk pakette sinirsiz Client, kopyalama, siralama, preset, izleme paneli ve lisans limit kontrolu sunar.",
  alternates: {
    canonical: "/client-yonetimi"
  },
  openGraph: {
    title: "BabeMacro Client Yonetimi",
    description: "3 Client standart, 30 gunluk pakette sinirsiz Client ve gelismis izleme paneli.",
    url: `${siteUrl}/client-yonetimi`,
    images: ["/babemacro-banner.png"]
  }
};

const steps = [
  { icon: <Layers3 />, title: "3 Client Standart", text: "Trial, 7 gun ve 15 gun paketlerde en fazla 3 Client kullanilir." },
  { icon: <ShieldCheck />, title: "30 Gun Sinirsiz", text: "30 gunluk paket aktifken sinirsiz Client acilir; yetki bitince tekrar 30 gunluk paket gerekir." },
  { icon: <Copy />, title: "Ayar Kopyalama", text: "Makro, click, HP/MP, auto attack, party ve guard ayarlari clientlar arasinda kopyalanir." },
  { icon: <MonitorUp />, title: "Canli Izleme", text: "HP, MP, son input, loop, hedef, guard ve mesajlar tek tabloda takip edilir." },
  { icon: <Gauge />, title: "Performans Modu", text: "Dusuk yuk, dengeli veya hizli tepki modlari her Client icin ayri secilir." }
];

export default function ClientYonetimiPage() {
  return (
    <main>
      <section className="sub-hero rise">
        <nav className="nav" aria-label="Ana navigasyon">
          <strong>BabeMacro</strong>
          <div>
            <a href="/">Ana sayfa</a>
            <a href="/mmorpg-macro">MMORPG Macro</a>
            <a href="/makro-lisans-paketleri">Paketler</a>
          </div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">Client sistemi</p>
          <h1>Client Yonetimi</h1>
          <p className="lead">BabeMacro ayni hesapta coklu Client kurulumunu duzenli tutar: ekleme, kopyalama, siralama, preset, izleme ve lisans limitleri tek panelden yonetilir.</p>
        </div>
      </section>

      <section className="section module-detail">
        <div className="section-heading">
          <p className="eyebrow">Isletim paneli</p>
          <h2>Coklu pencere icin sabit ve okunabilir akis</h2>
          <p>Clientlar olustuklari yerde sabit kalir, secimle yer degistirmez. Siralama yalnizca kullanicinin yukari/asagi komutlariyla yapilir ve lisans limiti otomatik uygulanir.</p>
        </div>
        <div className="module-grid">
          {steps.map((item) => (
            <article key={item.title}>
              {item.icon}
              <strong>{item.title}</strong>
              <span>{item.text}</span>
            </article>
          ))}
        </div>
      </section>

      <section className="section client-rules">
        <div className="section-heading">
          <p className="eyebrow">Lisans kurali</p>
          <h2>Sinirsiz Client sadece 30 gunluk pakete bagli</h2>
          <p>7 veya 15 gunluk key lisans suresini uzatir; sinirsiz Client yetkisini uzatmaz. 30 gunluk paket bitince sinirsiz Client yetkisi de biter.</p>
        </div>
      </section>
    </main>
  );
}

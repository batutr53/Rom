import type { Metadata } from "next";
import { CalendarClock, Check, KeyRound, Layers3 } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  title: "Lisans Yenileme ve Sinirsiz Client Rehberi",
  description: "BabeMacro lisans yenileme rehberi: 3 gun deneme, 7/15/30 gun keyler, kalan sureye ekleme, 30 gunluk pakette sinirsiz Client ve bitis kurallari.",
  alternates: { canonical: "/rehber/lisans-yenileme-sinirsiz-client" },
  openGraph: {
    title: "BabeMacro Lisans Yenileme ve Sinirsiz Client",
    description: "7/15 gun keyler sure uzatir, 30 gunluk key hem sure uzatir hem 30 gun sinirsiz Client yetkisi verir.",
    url: `${siteUrl}/rehber/lisans-yenileme-sinirsiz-client`,
    images: ["/babemacro-banner.png"]
  }
};

const rules = [
  "3 gun deneme lisansi bittiginde yeni key girilerek hesap suresi uzatilabilir.",
  "7 gunluk key kalan lisans suresine 7 gun ekler ve Client limiti 3 olarak kalir.",
  "15 gunluk key kalan lisans suresine 15 gun ekler ve sinirsiz Client yetkisini uzatmaz.",
  "30 gunluk key kalan lisans suresine 30 gun ekler ve 30 gun boyunca sinirsiz Client yetkisini acar.",
  "30 gunluk sinirsiz Client yetkisi bittiginde tekrar 30 gunluk paket almak gerekir.",
  "BabeMacro Hesap sekmesi bitis tarihi, kalan sure ve sinirsiz Client tarihini saat bilgisiyle gosterir."
];

export default function LicenseRenewalGuidePage() {
  return (
    <main>
      <section className="sub-hero rise">
        <nav className="nav" aria-label="Ana navigasyon">
          <strong>BabeMacro</strong>
          <div><a href="/">Ana sayfa</a><a href="/makro-lisans-paketleri">Paketler</a><a href="/rehber">Rehber</a></div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">Lisans rehberi</p>
          <h1>Yenileme</h1>
          <p className="lead">Key girdiginde BabeMacro kalan lisans suresine yeni paket gununu ekler. Sinirsiz Client yalnizca 30 gunluk paketle ve 30 gunluk pencere icin aktif olur.</p>
        </div>
      </section>

      <section className="section module-detail">
        <div className="module-grid module-icons">
          <article><KeyRound /><strong>Key aktivasyon</strong><span>Key tek hesapta kullanilir ve mevcut lisans suresine eklenir.</span></article>
          <article><CalendarClock /><strong>Bitis saati</strong><span>Hesap sekmesi bitis tarihini gun ve saat olarak gosterir.</span></article>
          <article><Layers3 /><strong>Client limiti</strong><span>Trial, 7 gun ve 15 gun paketlerde en fazla 3 Client kullanilir.</span></article>
          <article><Check /><strong>30 gunluk paket</strong><span>Sinirsiz Client yetkisi yalnizca 30 gunluk paket suresince aktiftir.</span></article>
        </div>
      </section>

      <section className="section faq">
        <div className="section-heading">
          <p className="eyebrow">Kurallar</p>
          <h2>Paket sureleri nasil eklenir?</h2>
          <p>Ornek: 20 gun kalan hesaba 7 gun key girilirse toplam sure 27 gun olur. 30 gun key girilirse lisans 30 gun uzar ve sinirsiz Client yetkisi 30 gun aktif olur.</p>
        </div>
        <div className="faq-list">
          {rules.map((item) => <article key={item}><h3><Check size={16} /> Kural</h3><p>{item}</p></article>)}
        </div>
      </section>
    </main>
  );
}

import type { Metadata } from "next";
import { Check, KeyRound, Layers3, ShieldCheck } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  title: "BabeMacro Client Limitleri ve Lisans",
  description: "BabeMacro Client limitleri ve lisans rehberi: trial, 7 gun, 15 gun, 30 gun paketleri, sinirsiz Client yetkisi ve sure uzatma mantigi.",
  alternates: { canonical: "/rehber/client-limitleri-lisans" },
  openGraph: {
    title: "BabeMacro Client Limitleri ve Lisans",
    description: "3 Client standart, sinirsiz Client sadece 30 gunluk pakette. Key girince sure uzatma mantigi.",
    url: `${siteUrl}/rehber/client-limitleri-lisans`,
    images: ["/babemacro-banner.png"]
  }
};

const rules = [
  "Trial, 7 gun ve 15 gun paketlerde hesap en fazla 3 Client kullanir.",
  "30 gunluk key aktif edilince 30 gun boyunca sinirsiz Client yetkisi acilir.",
  "7 veya 15 gunluk key lisans suresini uzatir ama sinirsiz Client yetkisini uzatmaz.",
  "30 gunluk sinirsiz Client suresi bitince tekrar 30 gunluk paket gerekir.",
  "Key hesaba eklendiginde mevcut bitis tarihinin uzerine paket suresi eklenir.",
  "Hesap sekmesi kalan sureyi, bitis tarihini ve client hakkini gosterir."
];

export default function ClientLicenseGuidePage() {
  return (
    <main>
      <section className="sub-hero knight">
        <nav className="nav" aria-label="Ana navigasyon">
          <strong>BabeMacro</strong>
          <div><a href="/">Ana sayfa</a><a href="/client-yonetimi">Client</a><a href="/makro-lisans-paketleri">Paketler</a></div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">Client ve lisans</p>
          <h1>Limitler</h1>
          <p className="lead">BabeMacro lisans yapisinda standart paketler 3 Client ile calisir. Sinirsiz Client yetkisi yalnizca 30 gunluk paket suresi boyunca aktif olur.</p>
        </div>
      </section>
      <section className="section module-detail">
        <div className="module-grid module-icons">
          <article><ShieldCheck /><strong>Standart</strong><span>Trial, 7 gun ve 15 gun paketleri 3 Client siniriyle calisir.</span></article>
          <article><Layers3 /><strong>Sinirsiz</strong><span>30 gunluk paket sinirsiz Client olusturma ve kopyalama yetkisi verir.</span></article>
          <article><KeyRound /><strong>Key</strong><span>Key girildiginde sure mevcut bitis tarihine eklenir.</span></article>
        </div>
      </section>
      <section className="section faq">
        <div className="faq-list">
          {rules.map((item) => <article key={item}><h3><Check size={16} /> Kural</h3><p>{item}</p></article>)}
        </div>
      </section>
    </main>
  );
}

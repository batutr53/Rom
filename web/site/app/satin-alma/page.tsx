import type { Metadata } from "next";
import { BadgeDollarSign, Check, Clock, KeyRound, Mail, ShieldCheck } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  title: "BabeMacro Satin Alma ve Key Teslimi",
  description: "BabeMacro satin alma akisi: paket secimi, odeme bildirimi, otomatik key uretimi, lisans aktivasyonu ve 30 gunluk sinirsiz Client kurali.",
  alternates: { canonical: "/satin-alma" },
  openGraph: {
    title: "BabeMacro Satin Alma",
    description: "7/15/30 gun lisans paketleri, key teslimi, sure uzatma ve admin satis otomasyonu.",
    url: `${siteUrl}/satin-alma`,
    images: ["/babemacro-banner.png"]
  }
};

const packages = [
  {
    name: "7 Gun",
    price: "199 TL",
    text: "Kisa sureli farm ve deneme sonrasi kullanim icin. En fazla 3 Client.",
    features: ["7 gun sure uzatma", "1 cihaz", "3 Client limiti", "Hesap sekmesinden key girisi"]
  },
  {
    name: "15 Gun",
    price: "349 TL",
    text: "Dengeli sure isteyen oyuncular icin. Sinirsiz Client yetkisi eklemez.",
    features: ["15 gun sure uzatma", "1 cihaz", "3 Client limiti", "Party heal ve buff modulleri"]
  },
  {
    name: "30 Gun",
    price: "599 TL",
    text: "Ana paket. Lisans suresini uzatir ve 30 gun sinirsiz Client acar.",
    features: ["30 gun sure uzatma", "30 gun sinirsiz Client", "Tum moduller", "Sure bitince tekrar 30 gun gerekir"]
  }
];

const steps = [
  "Paket sec: 7 gun, 15 gun veya 30 gun.",
  "Satis ekibi odemeyi admin panele kaydeder.",
  "Admin panel otomatik key uretir ve teslim mesajini hazirlar.",
  "Kullanici BabeMacro lisans ekraninda veya Hesap sekmesinde keyi girer.",
  "Sure mevcut bitis tarihinin ustune eklenir.",
  "30 gunluk key varsa sinirsiz Client yetkisi 30 gun boyunca acilir."
];

export default function PurchasePage() {
  return (
    <main>
      <section className="sub-hero knight">
        <nav className="nav" aria-label="Ana navigasyon">
          <strong>BabeMacro</strong>
          <div><a href="/">Ana sayfa</a><a href="/makro-lisans-paketleri">Paketler</a><a href="/rehber">Rehber</a></div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">Satis otomasyonu</p>
          <h1>Satin Alma</h1>
          <p className="lead">BabeMacro satis akisi key uretimi, teslim mesaji, lisans uzatma ve 30 gunluk sinirsiz Client kuralini tek operasyon akisi olarak yonetir.</p>
          <div className="hero-actions">
            <a className="primary" href="mailto:satis@babemacro.com?subject=BabeMacro%20satin%20alma">Satin alma maili gonder</a>
            <a className="secondary" href="/makro-lisans-paketleri">Paketleri karsilastir</a>
          </div>
        </div>
      </section>

      <section className="section pricing">
        <div className="section-heading">
          <p className="eyebrow">Paket secimi</p>
          <h2>Key hesaba eklenir, sure mevcut bitisin uzerine yazilir</h2>
          <p>7 ve 15 gunluk paketler lisans suresini uzatir. Sinirsiz Client yalnizca 30 gunluk pakette ve sadece o 30 gun boyunca aktiftir.</p>
        </div>
        <div className="pricing-grid">
          {packages.map((item) => (
            <article key={item.name} className={item.name === "30 Gun" ? "price-card featured" : "price-card"}>
              <span className="plan-badge">{item.name === "30 Gun" ? "Sinirsiz Client" : "3 Client"}</span>
              <h3>{item.name}</h3>
              <strong>{item.price}</strong>
              <p>{item.text}</p>
              <ul>{item.features.map((feature) => <li key={feature}><Check size={16} /> {feature}</li>)}</ul>
              <a href={`mailto:satis@babemacro.com?subject=BabeMacro ${item.name} satin alma`}>Bu paketi al</a>
            </article>
          ))}
        </div>
      </section>

      <section className="section module-detail">
        <div className="module-grid module-icons">
          <article><KeyRound /><strong>Key teslimi</strong><span>Paid satis kaydinda otomatik key uretilebilir ve teslim metni panoya kopyalanir.</span></article>
          <article><ShieldCheck /><strong>Cihaz bagli</strong><span>Aktivasyon kullanici hesabina, lisansa ve cihaz eslesmesine baglanir.</span></article>
          <article><Mail /><strong>Operasyon</strong><span>Admin panelde satis, destek, diagnostics ve timeline ayni ekranda izlenir.</span></article>
          <article><BadgeDollarSign /><strong>Tek tik teslim</strong><span>Satis kaydi paid ise key uretilir, teslim metni panoya kopyalanir ve admin timeline guncellenir.</span></article>
        </div>
      </section>

      <section className="section faq">
        <div className="section-heading"><p className="eyebrow">Akis</p><h2>Key nasil teslim edilir?</h2></div>
        <div className="faq-list">
          {steps.map((step) => <article key={step}><h3><Check size={16} /> Adim</h3><p>{step}</p></article>)}
        </div>
      </section>

      <section className="section purchase-cta">
        <div>
          <p className="eyebrow">Hizli teslim</p>
          <h2>Odeme bildirimi sonrasi key teslimi hazirlanir</h2>
          <p>Mail ile paket adini ve kullanici e-postasini iletin. Admin panelde satis kaydi acilir, key uretilir ve aktivasyon metni tek tikla hazirlanir.</p>
        </div>
        <a className="primary" href="mailto:satis@babemacro.com?subject=BabeMacro%20key%20talebi"><Clock size={16} /> Key talebi gonder</a>
      </section>
    </main>
  );
}

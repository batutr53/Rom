import type { Metadata } from "next";
import { Check, Clock, KeyRound, Layers3, ShieldCheck } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  title: "Makro Lisans Paketleri",
  description: "BabeMacro lisans paketleri: 3 gun trial, 7 gun, 15 gun ve 30 gun paket. 30 gunluk paket sinirsiz Client ozelligini acar, 7/15 gun sadece sure uzatir.",
  alternates: {
    canonical: "/makro-lisans-paketleri"
  },
  openGraph: {
    title: "BabeMacro Makro Lisans Paketleri",
    description: "7/15/30 gun lisans, key ile sure uzatma ve 30 gunluk pakette sinirsiz Client.",
    url: `${siteUrl}/makro-lisans-paketleri`,
    images: ["/babemacro-banner.png"]
  }
};

const plans = [
  { name: "3 Gun Trial", price: "Ucretsiz", detail: "Tek cihaz, en fazla 3 Client, deneme kullanimi." },
  { name: "7 Gun", price: "199 TL", detail: "Sureyi 7 gun uzatir, en fazla 3 Client." },
  { name: "15 Gun", price: "349 TL", detail: "Sureyi 15 gun uzatir, en fazla 3 Client." },
  { name: "30 Gun", price: "599 TL", detail: "Sureyi 30 gun uzatir ve 30 gun sinirsiz Client acar." }
];

export default function LisansPaketleriPage() {
  return (
    <main>
      <section className="sub-hero knight">
        <nav className="nav" aria-label="Ana navigasyon">
          <strong>BabeMacro</strong>
          <div>
            <a href="/">Ana sayfa</a>
            <a href="/client-yonetimi">Client</a>
            <a href="/mmorpg-macro">MMORPG Macro</a>
          </div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">Lisans ve fiyatlandirma</p>
          <h1>Lisans Paketleri</h1>
          <p className="lead">BabeMacro key sistemi mevcut bitis tarihinin ustune sure ekler. 30 gunluk key ayrica sinirsiz Client yetkisi verir; 7 ve 15 gunluk keyler bu yetkiyi uzatmaz.</p>
        </div>
      </section>

      <section className="section pricing">
        <div className="section-heading">
          <p className="eyebrow">Paketler</p>
          <h2>Key ile sure uzatma ve paket yukseltme</h2>
        </div>
        <div className="pricing-grid">
          {plans.map((plan) => (
            <article key={plan.name} className={plan.name === "30 Gun" ? "price-card featured" : "price-card"}>
              <span className="plan-badge">{plan.name === "30 Gun" ? "Sinirsiz Client" : "3 Client"}</span>
              <h3>{plan.name}</h3>
              <strong>{plan.price}</strong>
              <p>{plan.detail}</p>
              <ul>
                <li><Check size={16} /> Cihaz bagli lisans</li>
                <li><KeyRound size={16} /> Hesap sekmesinden key girisi</li>
                <li><Clock size={16} /> Bitis tarihi ve kalan sure takibi</li>
                <li><ShieldCheck size={16} /> Online oturum ve offline grace</li>
              </ul>
              <a href="/satin-alma">Satin al</a>
            </article>
          ))}
        </div>
      </section>

      <section className="section client-rules">
        <div className="section-heading">
          <p className="eyebrow">Net kural</p>
          <h2>30 gunluk paket bitince sinirsiz Client da biter</h2>
          <p>Hesapta daha once eklenmis 7 veya 15 gunluk sure kalsa bile sinirsiz Client ozelligi 30 gunluk paket suresine baglidir. Ozelligi tekrar acmak icin yeni 30 gunluk key gerekir.</p>
        </div>
        <div className="rule-grid">
          <article><strong>7 Gun</strong><p>Sure uzatir, Client limiti 3 kalir.</p></article>
          <article><strong>15 Gun</strong><p>Sure uzatir, sinirsiz Client yetkisi vermez.</p></article>
          <article><strong>30 Gun</strong><p>Sure uzatir ve 30 gun sinirsiz Client acar.</p></article>
        </div>
      </section>

      <section className="section module-detail">
        <div className="section-heading">
          <p className="eyebrow">Operasyon</p>
          <h2>Admin panel satis ve lisans takibi icin hazir</h2>
          <p>Admin panel key uretimi, lisans uzatma, cihaz reset, trial claim, audit log, plan dagilimi, yakinda bitecek lisans ve tahmini aktif paket geliri takibini tek ekranda toplar.</p>
        </div>
        <div className="module-grid">
          <article><Layers3 /><strong>Plan dagilimi</strong><span>7/15/30 gun paketlerin aktif ve toplam sayisi izlenir.</span></article>
          <article><Clock /><strong>Yenileme takibi</strong><span>3 gun icinde bitecek lisanslar operasyon kartinda gorunur.</span></article>
          <article><ShieldCheck /><strong>Sinirsiz Client</strong><span>30 gunluk yetki aktif olan lisanslar ayrica raporlanir.</span></article>
        </div>
      </section>
      <section className="section purchase-cta">
        <div>
          <p className="eyebrow">Tek tik satis akisi</p>
          <h2>Paketini sec, odeme referansini ilet, key teslimi hazirlansin</h2>
          <p>Admin panel paid satis kaydinda key uretir, teslim metnini hazirlar ve teslim durumunu takip eder.</p>
        </div>
        <a className="primary" href="/satin-alma">Satin alma sayfasina git</a>
      </section>
    </main>
  );
}

import type { Metadata } from "next";
import { Check, Cpu, Gamepad2, Layers3, ShieldCheck, Zap } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  title: "MMORPG Macro Yazilimi",
  description: "BabeMacro; Rise Online Mobile, Knight Online ve yeni MMORPG modulleri icin Smart Z/R, HP/MP takip, party heal, party buff, preset, OCR kalibrasyon ve lisansli Client yonetimi sunar.",
  alternates: {
    canonical: "/mmorpg-macro"
  },
  openGraph: {
    title: "BabeMacro MMORPG Macro Yazilimi",
    description: "Coklu oyun modulu, ortak macro cekirdegi, 3 Client standart kullanim ve 30 gunluk pakette sinirsiz Client destegi.",
    url: `${siteUrl}/mmorpg-macro`,
    images: ["/babemacro-banner.png"]
  }
};

const items = [
  { icon: <Gamepad2 />, title: "Oyun Bazli Modul", text: "Login sonrasi Rise Online Mobile, Knight Online veya genel MMORPG profili secilir." },
  { icon: <Zap />, title: "Smart Z/R", text: "Hedef yenileme, temel saldiri, burst ve jitter ayarlari client bazli tutulur." },
  { icon: <Cpu />, title: "HP / MP Takip", text: "Secilen bar alanlari okunur ve esik altinda kontrollu tus aksiyonlari calisir." },
  { icon: <Layers3 />, title: "Preset Sistemi", text: "Client ayarlari hedef pencere olmadan preset paketi olarak disa aktarilip tekrar kullanilir." },
  { icon: <ShieldCheck />, title: "Mekanik Guard", text: "Belirlenen ekran sinyali algilaninca makro durur, manuel devam beklenir." }
];

export default function MmorpgMacroPage() {
  return (
    <main>
      <section className="sub-hero knight">
        <nav className="nav" aria-label="Ana navigasyon">
          <strong>BabeMacro</strong>
          <div>
            <a href="/">Ana sayfa</a>
            <a href="/rise-online-mobile-macro">Rise</a>
            <a href="/knight-online-macro">Knight</a>
            <a href="/makro-lisans-paketleri">Paketler</a>
          </div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">MMORPG macro otomasyonu</p>
          <h1>BabeMacro</h1>
          <p className="lead">Tek Windows uygulamasinda oyun modulu secimi, ortak macro cekirdegi, client bazli ayarlar, HP/MP okuma, party destekleri ve lisansli sure yonetimi.</p>
          <div className="hero-actions">
            <a className="primary" href="/makro-lisans-paketleri">Paketleri incele</a>
            <a className="secondary" href="/client-yonetimi">Client sistemini gor</a>
          </div>
        </div>
      </section>

      <section className="section module-detail">
        <div className="section-heading">
          <p className="eyebrow">Ortak cekirdek</p>
          <h2>Yeni oyun eklemek icin tekrar yazilmayan altyapi</h2>
          <p>BabeMacro oyun modullerini ayirir; fakat pencere secimi, input gonderimi, bar okuma, OCR, preset, log ve lisans akislari ortak kalir. Bu yapi Rise, Knight ve yeni MMORPG profillerini ayni panelde buyutmeyi kolaylastirir.</p>
        </div>
        <div className="module-grid">
          {items.map((item) => (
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
          <p className="eyebrow">Neden BabeMacro?</p>
          <h2>Farm, destek ve takip islerini tek profilde toplar</h2>
        </div>
        <div className="rule-grid">
          <article><strong>Kurulum</strong><p>Oyun modulu secilir, hedef pencere baglanir, alanlar kalibre edilir ve profil kaydedilir.</p></article>
          <article><strong>Yonetim</strong><p>Client kopyalama, ayar kopyalama, preset import/export ve canli izle paneli ile coklu oturum duzenli tutulur.</p></article>
          <article><strong>Bakim</strong><p>Guncelleme manifesti, diagnostics zip ve kalici loglar destek surecini hizlandirir.</p></article>
        </div>
      </section>

      <section className="section faq">
        <div className="section-heading">
          <p className="eyebrow">Kontrol listesi</p>
          <h2>MMORPG macro paketi neleri kapsar?</h2>
        </div>
        <div className="faq-list">
          {["Smart Z/R", "Class presets", "Combo builder", "HP/MP guard", "Party heal", "Party buff", "Client dashboard", "Preset dosyalari", "Lisansli oturum"].map((item) => (
            <article key={item}><h3><Check size={16} /> {item}</h3><p>BabeMacro ana uygulamasinda moduler ve client bazli yonetilir.</p></article>
          ))}
        </div>
      </section>
    </main>
  );
}

import type { Metadata } from "next";
import { Archive, Check, ClipboardList, LifeBuoy } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  title: "Diagnostics Destek Paketi Rehberi",
  description: "BabeMacro diagnostics destek paketi rehberi: Hesap sekmesinden zip alma, profil, runtime log, ortam bilgisi ve admin panelde hizli ozet inceleme.",
  alternates: { canonical: "/rehber/diagnostics-destek-paketi" },
  openGraph: {
    title: "BabeMacro Diagnostics Destek Paketi",
    description: "Destek ekibi icin profil, log ve ortam bilgisini tek zip dosyasinda toplayan diagnostics akisi.",
    url: `${siteUrl}/rehber/diagnostics-destek-paketi`,
    images: ["/babemacro-banner.png"]
  }
};

const steps = [
  "Uygulamada Hesap sekmesine gir ve Diagnostics Zip olustur komutunu calistir.",
  "Olusan zip dosyasinda aktif profil, runtime log, crash kayitlari ve ortam bilgileri bulunur.",
  "Destek ekibi admin panelde zip dosyasini Operations ekranina yukleyip ozet cikarabilir.",
  "Ozet; uygulama surumu, OS, profil, oyun modulu, aktif Client sayisi ve son hatalari gosterir.",
  "Hedef pencere bagli degilse, HP/MP alani eksikse veya hata yogunsa destek kaydina not eklenir.",
  "Cozumden sonra profil yedegi alinir ve kullaniciya ayar kontrol listesi gonderilir."
];

export default function DiagnosticsSupportGuidePage() {
  return (
    <main>
      <section className="sub-hero knight">
        <nav className="nav" aria-label="Ana navigasyon">
          <strong>BabeMacro</strong>
          <div><a href="/">Ana sayfa</a><a href="/rehber">Rehber</a><a href="/macro-kurulum-rehberi">Kurulum</a></div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">Destek akisi</p>
          <h1>Diagnostics</h1>
          <p className="lead">BabeMacro diagnostics paketi, kullanicinin profil ve log durumunu tek zip dosyasinda toplayarak destek surecini hizlandirir.</p>
        </div>
      </section>

      <section className="section module-detail">
        <div className="module-grid module-icons">
          <article><Archive /><strong>Tek zip</strong><span>Profil, log, crash ve ortam bilgileri tek dosyada toplanir.</span></article>
          <article><ClipboardList /><strong>Admin ozet</strong><span>Operations ekraninda zip yuklenir ve destek ozeti cikarilir.</span></article>
          <article><LifeBuoy /><strong>Destek kaydi</strong><span>Kullanici, lisans ve diagnostics dosyasi ayni kayda baglanir.</span></article>
          <article><Check /><strong>Hizli karar</strong><span>Aktif Client, hedef baglantisi ve son hatalar tek bakista gorulur.</span></article>
        </div>
      </section>

      <section className="section faq">
        <div className="section-heading">
          <p className="eyebrow">Kontrol listesi</p>
          <h2>Diagnostics zip nasil kullanilir?</h2>
          <p>Bu akis, lisans hatasi, hedef pencere sorunu, performans dususu ve profil ayari problemlerinde destek ekibinin hizli karar vermesi icindir.</p>
        </div>
        <div className="faq-list">
          {steps.map((item) => <article key={item}><h3><Check size={16} /> Adim</h3><p>{item}</p></article>)}
        </div>
      </section>
    </main>
  );
}

import type { Metadata } from "next";
import { Check, Cpu, Gamepad2, KeyRound, Layers3, MonitorCog, ShieldCheck } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  title: "MMORPG Macro Secim Rehberi",
  description: "BabeMacro MMORPG macro secim rehberi: Rise Online Mobile, Knight Online, HP MP takip, Client limiti, 7/15/30 gun lisans ve performans ayarlari.",
  alternates: { canonical: "/rehber/mmorpg-macro-secim-rehberi" },
  openGraph: {
    title: "MMORPG Macro Secim Rehberi",
    description: "Hangi macro paketi, hangi oyun modulu ve hangi Client kurali sizin icin dogru? BabeMacro secim rehberi.",
    url: `${siteUrl}/rehber/mmorpg-macro-secim-rehberi`,
    images: ["/babemacro-banner.png"]
  }
};

const recommendations = [
  {
    icon: <Gamepad2 />,
    title: "Rise Online Mobile oynuyorsan",
    text: "Emulator hedefleme, HP/MP alan secimi, Smart Z/R ve dusuk CPU farm presetleriyle basla. Kurulum sihirbazinda once pencere, sonra bar alanlari secilmeli."
  },
  {
    icon: <Layers3 />,
    title: "Knight Online icin",
    text: "Archer 3-5, assassin PK, priest support ve farm presetlerinden birini sec. Mob OCR kisiti ve hedef yenileme araligini slot yapisina gore ayarla."
  },
  {
    icon: <MonitorCog />,
    title: "Coklu Client kullaniyorsan",
    text: "Trial, 7 gun ve 15 gun paketleri 3 Client ile sinirlidir. 30 gunluk paket aktifken sinirsiz Client eklenebilir ve performans panelinde yavas Clientlar izlenir."
  },
  {
    icon: <KeyRound />,
    title: "Paket secimi",
    text: "7 gun kisa test, 15 gun dengeli kullanim, 30 gun ise sinirsiz Client ve tam kapasite kurulum icindir. 7/15 gunluk keyler sinirsiz Client yetkisini uzatmaz."
  },
  {
    icon: <Cpu />,
    title: "Performans onceligin varsa",
    text: "Akici UI modu, Hizli Tepki profili, OCR araligi ve monitor filtreleri birlikte kullanilmali. Pencere suruklerken preview yakalama hafifletilir."
  },
  {
    icon: <ShieldCheck />,
    title: "Destek ve lisans",
    text: "Hesap sekmesinden diagnostics zip alinabilir. Admin panelde bu paket skor, sorun ve aksiyon planina donusur."
  }
];

const checklist = [
  "Once oyun modulunu sec: Rise Online Mobile, Knight Online veya genel MMORPG.",
  "Kurulum sekmesinden hedef pencere, HP alani, MP alani ve mob OCR alanini tamamla.",
  "Preset kutuphanesinden oyununa uygun class veya farm presetini uygula.",
  "Izle panelinde Loop, Perf, Cap ve OCR degerlerini kontrol et.",
  "3 Client sinirini asacaksan 30 gunluk paketin aktif oldugundan emin ol.",
  "Profil yedegi almadan buyuk ayar degisikligi yapma; gerekirse Diff ile karsilastir."
];

const jsonLd = {
  "@context": "https://schema.org",
  "@type": "Article",
  headline: "MMORPG Macro Secim Rehberi",
  description: "BabeMacro icin oyun modulu, lisans paketi, Client limiti ve performans secim rehberi.",
  author: { "@type": "Organization", name: "BabeMacro" },
  publisher: { "@type": "Organization", name: "BabeMacro", logo: { "@type": "ImageObject", url: `${siteUrl}/android-chrome-512x512.png` } },
  mainEntityOfPage: `${siteUrl}/rehber/mmorpg-macro-secim-rehberi`
};

export default function MacroSelectionGuidePage() {
  return (
    <>
      <script type="application/ld+json" dangerouslySetInnerHTML={{ __html: JSON.stringify(jsonLd) }} />
      <main>
        <section className="sub-hero knight">
          <nav className="nav" aria-label="Ana navigasyon">
            <strong>BabeMacro</strong>
            <div><a href="/">Ana sayfa</a><a href="/rehber">Rehber</a><a href="/makro-lisans-paketleri">Paketler</a></div>
          </nav>
          <div className="hero-content">
            <p className="eyebrow">SEO secim rehberi</p>
            <h1>Macro Secimi</h1>
            <p className="lead">BabeMacro icinde hangi oyun modulunu, hangi paketi ve hangi performans ayarini sececegini netlestiren kisa karar rehberi.</p>
          </div>
        </section>

        <section className="section module-detail">
          <div className="section-heading">
            <p className="eyebrow">Karar matrisi</p>
            <h2>Oyun, paket ve Client ihtiyacina gore basla</h2>
            <p>Bu rehber satis oncesi karar, kurulum sonrasi ilk ayar ve destek ekibi yonlendirmesi icin tasarlandi.</p>
          </div>
          <div className="module-grid module-icons">
            {recommendations.map((item) => (
              <article key={item.title}>
                {item.icon}
                <strong>{item.title}</strong>
                <span>{item.text}</span>
              </article>
            ))}
          </div>
        </section>

        <section className="section faq">
          <div className="section-heading">
            <p className="eyebrow">Kurulum kontrolu</p>
            <h2>Ilk calistirmadan once</h2>
          </div>
          <div className="faq-list">
            {checklist.map((item) => (
              <article key={item}>
                <h3><Check size={16} /> Kontrol</h3>
                <p>{item}</p>
              </article>
            ))}
          </div>
        </section>
      </main>
    </>
  );
}

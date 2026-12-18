import type { Metadata } from "next";
import { Archive, BookOpen, Cpu, Download, Gamepad2, KeyRound, Layers3, Mail, MonitorCog, SearchCheck } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  title: "BabeMacro Rehberleri",
  description: "BabeMacro rehberleri: Rise Online Mobile macro ayarlari, Knight Online archer 3-5, HP MP kalibrasyon, Client limitleri ve lisans paketleri.",
  alternates: { canonical: "/rehber" },
  openGraph: {
    title: "BabeMacro Rehberleri",
    description: "MMORPG macro kurulumu, preset, HP/MP okuma, Client yonetimi ve lisans kurallari icin SEO rehber merkezi.",
    url: `${siteUrl}/rehber`,
    images: ["/babemacro-banner.png"]
  }
};

const guides = [
  {
    href: "/satin-alma",
    icon: <Mail />,
    title: "Satin Alma ve Key Teslimi",
    text: "Paket secimi, otomatik key uretimi, teslim mesaji ve aktivasyon akisi."
  },
  {
    href: "/update-diagnostics",
    icon: <Download />,
    title: "Update ve Diagnostics",
    text: "Production updater, rollback, QA raporu ve destek zip ozetleri."
  },
  {
    href: "/oyun-modulu-mimarisi",
    icon: <Layers3 />,
    title: "Oyun Modulu Mimarisi",
    text: "Rise, Knight ve genel MMORPG icin modul pack ve ortak macro cekirdegi."
  },
  {
    href: "/rehber/mmorpg-macro-secim-rehberi",
    icon: <SearchCheck />,
    title: "MMORPG Macro Secim Rehberi",
    text: "Oyun modulu, Client limiti, lisans paketi ve performans ayari icin karar rehberi."
  },
  {
    href: "/rehber/rise-online-mobile-macro-ayarlari",
    icon: <Gamepad2 />,
    title: "Rise Online Mobile Macro Ayarlari",
    text: "Emulator hedefleme, Smart Z/R, HP/MP alan secimi ve dusuk CPU farm ayarlari."
  },
  {
    href: "/rehber/knight-archer-35-ayari",
    icon: <Layers3 />,
    title: "Knight Archer 3-5 Ayari",
    text: "Archer farm baslangici, skill sirasi, Z/R akisi, cooldown ve mob OCR kisitlari."
  },
  {
    href: "/rehber/hp-mp-kalibrasyon",
    icon: <Cpu />,
    title: "HP MP Kalibrasyon",
    text: "Bar alani, renk toleransi, esik yuzdesi, cooldown ve test okuma kontrol listesi."
  },
  {
    href: "/rehber/client-limitleri-lisans",
    icon: <KeyRound />,
    title: "Client Limitleri ve Lisans",
    text: "3 Client standart kullanim, 30 gunluk pakette sinirsiz Client ve sure uzatma mantigi."
  },
  {
    href: "/rehber/coklu-client-performans",
    icon: <MonitorCog />,
    title: "Coklu Client Performans",
    text: "Akici UI modu, Izle filtreleri, OCR araligi ve profil sagligi kontrol listesi."
  },
  {
    href: "/rehber/lisans-yenileme-sinirsiz-client",
    icon: <KeyRound />,
    title: "Lisans Yenileme",
    text: "7/15 gun sure uzatma ve 30 gunluk pakette sinirsiz Client kuralinin net akisi."
  },
  {
    href: "/rehber/diagnostics-destek-paketi",
    icon: <Archive />,
    title: "Diagnostics Destek Paketi",
    text: "Hesap sekmesinden zip alma, admin panelde ozetleme ve destek kaydi akisi."
  }
];

export default function RehberPage() {
  return (
    <main>
      <section className="sub-hero knight">
        <nav className="nav" aria-label="Ana navigasyon">
          <strong>BabeMacro</strong>
          <div><a href="/">Ana sayfa</a><a href="/mmorpg-macro">MMORPG Macro</a><a href="/makro-lisans-paketleri">Paketler</a></div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">BabeMacro rehber merkezi</p>
          <h1>Rehberler</h1>
          <p className="lead">Kurulum, oyun modulu, HP/MP okuma, preset, Client limiti ve lisans yenileme konularini tek merkezde toplayan satis ve destek odakli rehberler.</p>
        </div>
      </section>

      <section className="section module-detail">
        <div className="section-heading">
          <p className="eyebrow">SEO rehberleri</p>
          <h2>Kullanicinin aradigi cevaplara hizli giris</h2>
          <p>Bu sayfalar hem satis oncesi sorulari cevaplar hem de destek ekibinin kullaniciya tek linkle yonlendirebilecegi net kontrol listeleri sunar.</p>
        </div>
        <div className="module-grid module-icons">
          {guides.map((guide) => (
            <article key={guide.href}>
              {guide.icon}
              <strong>{guide.title}</strong>
              <span>{guide.text}</span>
              <a className="inline-link" href={guide.href}><BookOpen size={15} /> Rehberi ac</a>
            </article>
          ))}
        </div>
      </section>
    </main>
  );
}

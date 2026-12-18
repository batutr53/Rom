import type { Metadata } from "next";
import { Check, Cpu, KeyRound, Layers3, ShieldCheck, X } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  title: "BabeMacro Macro Paket Karsilastirma",
  description: "BabeMacro macro paket karsilastirma: trial, 7 gun, 15 gun, 30 gun, sinirsiz Client, preset, HP MP, party heal, admin lisans ve destek akislari.",
  alternates: { canonical: "/macro-karsilastirma" },
  openGraph: {
    title: "BabeMacro Macro Paket Karsilastirma",
    description: "Hangi BabeMacro paketinin hangi ozellikleri actigini net tabloda inceleyin.",
    url: `${siteUrl}/macro-karsilastirma`,
    images: ["/babemacro-banner.png"]
  }
};

const rows = [
  ["3 gun trial", true, true, true],
  ["7 gun lisans", true, false, false],
  ["15 gun lisans", false, true, false],
  ["30 gun lisans", false, false, true],
  ["En fazla 3 Client", true, true, false],
  ["30 gun boyunca sinirsiz Client", false, false, true],
  ["Smart Z/R ve combo builder", true, true, true],
  ["HP MP guard", true, true, true],
  ["Party heal ve party buff", true, true, true],
  ["Preset import/export", true, true, true],
  ["Profil gecmisi ve diagnostics", true, true, true]
];

const criteria = [
  { icon: <Layers3 />, title: "Client ihtiyaci", text: "3 Client yeterliyse trial, 7 gun veya 15 gun kullanilabilir. 4 ve uzeri icin 30 gunluk paket gerekir." },
  { icon: <KeyRound />, title: "Sure uzatma", text: "Key hesaba eklendiginde mevcut bitis tarihinin uzerine sure eklenir. 7/15 gun sinirsiz Client suresini uzatmaz." },
  { icon: <Cpu />, title: "Performans", text: "Cok clientta Akici UI modu, Dusuk Yuk client modu ve sanallastirilmis Izle listeleri tercih edilir." },
  { icon: <ShieldCheck />, title: "Destek", text: "Hesap sekmesinden diagnostics zip alinir; admin panelde destek kaydi ve satis kaydi birlikte takip edilir." }
];

export default function MacroComparisonPage() {
  return (
    <main>
      <section className="sub-hero knight">
        <nav className="nav" aria-label="Ana navigasyon">
          <strong>BabeMacro</strong>
          <div><a href="/">Ana sayfa</a><a href="/makro-lisans-paketleri">Paketler</a><a href="/rehber">Rehber</a></div>
        </nav>
        <div className="hero-content">
          <p className="eyebrow">Paket karsilastirma</p>
          <h1>Karsilastirma</h1>
          <p className="lead">BabeMacro paketleri arasindaki lisans, Client, preset, HP/MP, party ve destek farklarini net sekilde inceleyin.</p>
        </div>
      </section>

      <section className="section module-detail">
        <div className="section-heading">
          <p className="eyebrow">Karar rehberi</p>
          <h2>Hangi paket hangi ihtiyac icin?</h2>
          <p>Temel ozellikler tum paketlerde ayni cekirdegi kullanir. Asil fark kullanim suresi ve 30 gunluk pakette acilan sinirsiz Client yetkisidir.</p>
        </div>
        <div className="module-grid module-icons">
          {criteria.map((item) => <article key={item.title}>{item.icon}<strong>{item.title}</strong><span>{item.text}</span></article>)}
        </div>
      </section>

      <section className="section comparison-section">
        <div className="comparison-table">
          <table>
            <thead>
              <tr><th>Ozellik</th><th>7 Gun</th><th>15 Gun</th><th>30 Gun</th></tr>
            </thead>
            <tbody>
              {rows.map(([label, seven, fifteen, thirty]) => (
                <tr key={String(label)}>
                  <td>{label}</td>
                  {[seven, fifteen, thirty].map((value, index) => <td key={index}>{value ? <Check className="yes" size={17} /> : <X className="no" size={17} />}</td>)}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>
    </main>
  );
}

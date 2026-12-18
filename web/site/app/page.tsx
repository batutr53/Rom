import { Check, Clock, Cpu, Gamepad2, KeyRound, Layers3, MonitorUp, ShieldCheck, Sparkles, UserRound, Zap } from "lucide-react";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

const plans = [
  {
    name: "7 Gun",
    price: "199 TL",
    description: "Kisa sureli kullanim, test ve donemsel farm icin ekonomik paket.",
    badge: "Baslangic",
    features: [
      "1 cihazda aktif lisans",
      "En fazla 3 Client",
      "HP / MP takip modulleri",
      "Auto attack ve temel makro akisleri",
      "Hesaptan sure uzatma destegi"
    ]
  },
  {
    name: "15 Gun",
    price: "349 TL",
    description: "Daha uzun kullanim isteyen aktif oyuncular icin dengeli paket.",
    badge: "Dengeli",
    features: [
      "1 cihazda aktif lisans",
      "En fazla 3 Client",
      "Party heal ve party buff modulleri",
      "Profil kaydetme ve ayar kopyalama",
      "Lisans bitis tarihi hesap ekraninda"
    ]
  },
  {
    name: "30 Gun",
    price: "599 TL",
    description: "Sinirsiz Client acan ve tum ozellikleri kapsayan ana paket.",
    badge: "Sinirsiz Client",
    features: [
      "1 cihazda aktif lisans",
      "30 gun boyunca sinirsiz Client",
      "Tum makro, heal, buff ve canli izleme ozellikleri",
      "Yeni Client ekleme, kopyalama, silme ve yonetme",
      "30 gunluk yetki bitince tekrar 30 gun gerekir"
    ]
  }
];

const productFeatures = [
  { icon: <Gamepad2 />, title: "Coklu Oyun Modulleri", text: "Login sonrasi Rise Online Mobile, Knight Online veya genel MMORPG profili secilir; ortak cekirdek ayni kalir, oyun ayarlari ayrilir. Modul presetleri tek tikla clientlara uygulanir." },
  { icon: <Zap />, title: "Smart Z / Smart R", text: "Hedef yenileme ve temel saldiri icin tekrar sayisi, ara gecikme, jitter ve skill sonrasi R akislarini tek profilden yonetir." },
  { icon: <Sparkles />, title: "Class Presets", text: "Warrior combo, rogue archer 3-5, rogue assassin, priest support ve mage farm presetleriyle hizli kurulum yapilir." },
  { icon: <Layers3 />, title: "Combo Builder", text: "Skill listesi cooldown, cast, oncelik, sira degistirme ve silme kontrolleriyle client bazli duzenlenir." },
  { icon: <Cpu />, title: "HP / MP Guard", text: "Secilen bar alanlarini okuyarak can ve mana icin hizli, kontrollu ve tekrar edilebilir aksiyonlar tetikler." },
  { icon: <Sparkles />, title: "Party Heal & Buff", text: "Parti uyeleri icin heal, buff ve AC dongulerini ayri modullerle duzenli takip eder." },
  { icon: <Layers3 />, title: "Client Yonetimi", text: "Varsayilan olarak 3 Client kullanilir. 30 gunluk paket aktifken sinirsiz Client eklenebilir; client kopyalama, silme ve ayar kopyalama panelden yapilir." },
  { icon: <MonitorUp />, title: "Izleme Paneli", text: "Client durumlari, HP/MP okumalari, son input, loop suresi, mekanik guard durumu ve parti heal hedefleri tek ekranda izlenir." },
  { icon: <ShieldCheck />, title: "Mekanik Guard & Alarm", text: "Belirlenen ekran sinyallerinde makroyu durdurur, hedef pencereyi one getirir, minimum OCR metin filtresiyle paraziti azaltir ve istege bagli sesli alarm verir." },
  { icon: <Layers3 />, title: "Profil Import / Export", text: "Hazir profiller dosya olarak disa aktarilir, baska kurulumlara veya yeni client setlerine kolayca ice aktarilir." },
  { icon: <Clock />, title: "Launcher / Updater", text: "Local launcher surum manifestini kontrol eder, yeni paketleri staging alanina indirir ve servisleri tek komutla ayaga kaldirir." },
  { icon: <UserRound />, title: "Hesap Sekmesi", text: "Plan, kalan sure, bitis tarihi, cihaz bilgisi, key ile sure uzatma ve cikis islemleri uygulama icindedir." },
  { icon: <ShieldCheck />, title: "Cihaz Bagli Lisans", text: "Trial, paid key, cihaz eslestirme, heartbeat ve oturum kontrolleri lisans sunucusu tarafinda yonetilir." },
  { icon: <KeyRound />, title: "Sure Uzatma", text: "Yeni key hesaba eklenir ve lisans suresi uzar. 7/15 gunluk keyler sinirsiz Client yetkisini uzatmaz." }
];

const gameModules = [
  {
    name: "Rise Online Mobile",
    status: "Kullanilabilir",
    text: "Emulator hedefleme, dusuk CPU farm profili, HP/MP alanlari, mekanik guard ve client bazli combo ayarlari hazir gelir."
  },
  {
    name: "Knight Online",
    status: "Beta",
    text: "Knight penceresi icin ayri profil, archer farm baslangic preseti, KO mob/slot listeleri ve PK/Farm senaryolari icin hazir altyapi."
  },
  {
    name: "Diger MMORPG",
    status: "Genel",
    text: "Yeni oyunlar icin bos ama calisir profil. HP/MP, OCR, tus/click, client yonetimi ve profil sistemi ortak cekirdekten gelir."
  },
  {
    name: "Metin2",
    status: "Planlandi",
    text: "Ortak macro cekirdegi hazir; Metin2 farm, slot OCR ve oyun ozel preset paketi ayri modul olarak eklenebilir."
  },
  {
    name: "Silkroad Online",
    status: "Planlandi",
    text: "Client, HP/MP, tus/click ve profil sistemi ortak kalir; Silkroad farm ve party senaryolari oyun moduluyle ayrilir."
  }
];

const jsonLd = {
  "@context": "https://schema.org",
  "@type": "SoftwareApplication",
  name: "BabeMacro",
  applicationCategory: "UtilitiesApplication",
  operatingSystem: "Windows",
  url: siteUrl,
  image: `${siteUrl}/babemacro-hero.png`,
  description: "BabeMacro, Rise Online Mobile, Knight Online ve diger MMORPG profilleri icin Smart Z/R, class presets, combo builder, HP/MP takibi, party heal, party buff, Client yonetimi ve lisans korumali Windows macro otomasyonu sunar.",
  offers: plans.map((plan) => ({
    "@type": "Offer",
    name: `BabeMacro ${plan.name}`,
    priceCurrency: "TRY",
    price: plan.price.replace(" TL", ""),
    availability: "https://schema.org/InStock"
  }))
};

export default function Home() {
  return (
    <>
      <script type="application/ld+json" dangerouslySetInnerHTML={{ __html: JSON.stringify(jsonLd) }} />
      <main>
        <section className="hero">
          <nav className="nav" aria-label="Ana navigasyon">
            <strong>BabeMacro</strong>
            <div>
              <a href="#games">Oyunlar</a>
              <a href="/mmorpg-macro">MMORPG Macro</a>
              <a href="/client-yonetimi">Client</a>
              <a href="#features">Ozellikler</a>
              <a href="#clients">Kurallar</a>
              <a href="/rehber">Rehber</a>
              <a href="#pricing">Fiyatlar</a>
              <a href="/satin-alma">Satin al</a>
              <a href="#faq">SSS</a>
            </div>
          </nav>
          <div className="hero-content">
            <p className="eyebrow">Lisansli Windows macro yazilimi</p>
            <h1>BabeMacro</h1>
            <p className="lead">Rise Online Mobile, Knight Online ve yeni MMORPG modulleri icin Smart Z/R, class presets, combo builder, HP/MP takibi, party heal, party buff, Client yonetimi ve lisansli sure uzatma akislarini tek bir stabil Windows uygulamasinda yonetin.</p>
            <div className="hero-actions">
              <a className="primary" href="#pricing">Paketleri gor</a>
              <a className="primary" href="/satin-alma">Hemen satin al</a>
              <a className="secondary" href="#features">Ozellikleri incele</a>
            </div>
            <div className="trust-row">
              <span><ShieldCheck size={16} /> Cihaz bagli lisans</span>
              <span><Clock size={16} /> 3 gun trial</span>
            <span><KeyRound size={16} /> Key ile sure uzatma</span>
            <span><Zap size={16} /> Smart Z/R presetleri</span>
            <span><Layers3 size={16} /> 30 gunde sinirsiz Client</span>
            </div>
          </div>
        </section>

        <section id="games" className="section games">
          <div className="section-heading">
            <p className="eyebrow">Oyun modulleri</p>
            <h2>Tek uygulama, oyun bazli profil yapisi</h2>
            <p>BabeMacro artik login sonrasi oyun secimiyle acilir. Lisans, hesap, client yonetimi, HP/MP okuma, OCR ve tus/click cekirdegi ortaktir; her oyun kendi profil, pencere anahtari, baslangic preseti ve varsayilan alanlariyla ayrilir.</p>
          </div>
          <div className="game-grid">
            {gameModules.map((module) => (
              <article key={module.name}>
                <span>{module.status}</span>
                <h3>{module.name}</h3>
                <p>{module.text}</p>
                {module.name === "Rise Online Mobile" && <a href="/rise-online-mobile-macro">Rise sayfasini ac</a>}
                {module.name === "Knight Online" && <a href="/knight-online-macro">Knight sayfasini ac</a>}
              </article>
            ))}
          </div>
          <div className="seo-link-grid">
            <a href="/mmorpg-macro">MMORPG macro yazilimi rehberi</a>
            <a href="/client-yonetimi">Client yonetimi ve sinirsiz Client kurali</a>
            <a href="/makro-lisans-paketleri">Makro lisans paketleri ve fiyatlandirma</a>
            <a href="/hp-mp-macro">HP MP macro ve bar okuma</a>
            <a href="/party-heal-macro">Party heal macro ve buff takibi</a>
            <a href="/macro-presetleri">Hazir macro presetleri</a>
            <a href="/rehber">BabeMacro rehber merkezi</a>
            <a href="/macro-karsilastirma">Macro paket karsilastirma</a>
          </div>
        </section>

        <section id="features" className="section">
          <div className="section-heading">
            <p className="eyebrow">Kontrol paneli</p>
            <h2>Makro akislari icin net ve hizli yonetim</h2>
            <p>BabeMacro, tek pencerede coklu Client ayari, hedef pencere secimi, bar okuma, skill donguleri, class presetleri, parti destek modulleri ve lisans durumunu bir araya getirir.</p>
          </div>
          <div className="feature-grid">
            {productFeatures.map((feature) => (
              <Feature key={feature.title} icon={feature.icon} title={feature.title} text={feature.text} />
            ))}
          </div>
        </section>

        <section id="clients" className="section client-rules">
          <div className="section-heading">
            <p className="eyebrow">Client sistemi</p>
            <h2>3 Client standart, sinirsiz Client sadece 30 gunluk pakette</h2>
            <p>Her hesap trial, 7 gun ve 15 gun paketlerde en fazla 3 Client kullanir. 30 gunluk key aktif edildiginde hesapta sinirsiz Client yetkisi acilir ve bu yetki sadece 30 gunluk paket suresi boyunca devam eder.</p>
          </div>
          <div className="rule-grid">
            <article>
              <strong>Trial / 7 Gun / 15 Gun</strong>
              <p>Bu paketlerde uygulama icindeki + Client butonu 3 Client sinirina kadar calisir. 4. Client icin paket yukseltme gerekir.</p>
            </article>
            <article>
              <strong>30 Gun</strong>
              <p>30 gunluk key girildiginde sinirsiz Client yetkisi baslar. Yeni Client ekleme, kopyalama, silme, isimlendirme ve profil yonetimi aktif hale gelir.</p>
            </article>
            <article>
              <strong>Sure uzatma mantigi</strong>
              <p>7 veya 15 gunluk key lisans suresini uzatir, fakat sinirsiz Client yetkisini uzatmaz. Sinirsiz Client icin yeniden 30 gunluk paket gerekir.</p>
            </article>
          </div>
        </section>

        <section id="pricing" className="section pricing">
          <div className="section-heading">
            <p className="eyebrow">Fiyatlandirma</p>
            <h2>Sureli lisans paketleri</h2>
            <p>Paketler cihaz bagli lisansla calisir. Key hesaba eklendiginde sure mevcut lisansin uzerine eklenir; 30 gunluk paket ayrica sinirsiz Client yetkisi verir.</p>
          </div>
          <div className="pricing-grid">
            {plans.map((plan) => (
              <article key={plan.name} className={plan.name === "30 Gun" ? "price-card featured" : "price-card"}>
                <span className="plan-badge">{plan.badge}</span>
                <h3>{plan.name}</h3>
                <strong>{plan.price}</strong>
                <p>{plan.description}</p>
                <ul>
                  {plan.features.map((feature) => (
                    <li key={feature}><Check size={16} /> {feature}</li>
                  ))}
                </ul>
                <a href="/satin-alma">Satin al</a>
              </article>
            ))}
          </div>
        </section>

        <section className="section purchase-cta">
          <div>
            <p className="eyebrow">Hizli satis</p>
            <h2>Key teslimi ve 30 gun sinirsiz Client kurali tek sayfada</h2>
            <p>Paket secimi, odeme bildirimi, otomatik key uretimi ve teslim mesaji akisi icin satin alma sayfasini kullan.</p>
          </div>
          <a className="primary" href="/satin-alma">Satin alma akisina git</a>
        </section>

        <section id="faq" className="section faq">
          <div className="section-heading">
            <p className="eyebrow">SSS</p>
            <h2>Satis oncesi kisa cevaplar</h2>
          </div>
          <div className="faq-list">
            <article>
              <h3>Trial var mi?</h3>
              <p>Evet. Sistem 3 gunluk deneme lisansini e-posta, IP ve cihaz kontroluyle verir. Deneme paketinde en fazla 3 Client kullanilir.</p>
            </article>
            <article>
              <h3>Lisans bir cihaza mi bagli?</h3>
              <p>Evet. Paid key aktivasyonu cihaz kimligi ve public key ile eslestirilir.</p>
            </article>
            <article>
              <h3>7 veya 15 gunluk key sinirsiz Client acar mi?</h3>
              <p>Hayir. 7 ve 15 gunluk keyler lisans suresini uzatir ancak sinirsiz Client yetkisini uzatmaz. Bu ozellik 30 gunluk pakete ozeldir.</p>
            </article>
            <article>
              <h3>30 gunluk paket bitince ne olur?</h3>
              <p>30 gunluk sinirsiz Client yetkisi sona erer. Hesapta sure kalmis olsa bile sinirsiz Client icin tekrar 30 gunluk paket gerekir.</p>
            </article>
            <article>
              <h3>Key girince sure nasil uzar?</h3>
              <p>Key hesaba eklendiginde mevcut bitis tarihinin uzerine paket suresi eklenir. Uygulamadaki Hesap sekmesi kalan sureyi ve bitis saatini gosterir.</p>
            </article>
            <article>
              <h3>Hangi ozellikler var?</h3>
              <p>Smart Z/R, class presets, combo builder, auto attack, HP/MP takip, party heal, party buff, mekanik guard, profil kaydetme, ayar kopyalama, izleme paneli ve lisansli oturum yonetimi bulunur.</p>
            </article>
          </div>
        </section>
      </main>
    </>
  );
}

function Feature({ icon, title, text }: { icon: React.ReactNode; title: string; text: string }) {
  return (
    <article className="feature">
      <div className="feature-icon">{icon}</div>
      <h3>{title}</h3>
      <p>{text}</p>
    </article>
  );
}

import type { Metadata, Viewport } from "next";
import "./globals.css";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

const structuredData = {
  "@context": "https://schema.org",
  "@graph": [
    {
      "@type": "Organization",
      "@id": `${siteUrl}/#organization`,
      name: "BabeMacro",
      url: siteUrl,
      logo: `${siteUrl}/android-chrome-512x512.png`
    },
    {
      "@type": "SoftwareApplication",
      "@id": `${siteUrl}/#software`,
      name: "BabeMacro",
      applicationCategory: "GameApplication",
      operatingSystem: "Windows",
      url: siteUrl,
      image: `${siteUrl}/babemacro-banner.png`,
      description: "BabeMacro; Rise Online Mobile, Knight Online ve diger MMORPG modulleri icin lisansli Windows macro yazilimidir.",
      offers: [
        { "@type": "Offer", name: "7 Gun BabeMacro", priceCurrency: "TRY", price: "199", url: `${siteUrl}/makro-lisans-paketleri` },
        { "@type": "Offer", name: "15 Gun BabeMacro", priceCurrency: "TRY", price: "349", url: `${siteUrl}/makro-lisans-paketleri` },
        { "@type": "Offer", name: "30 Gun BabeMacro Sinirsiz Client", priceCurrency: "TRY", price: "599", url: `${siteUrl}/makro-lisans-paketleri` }
      ],
      publisher: { "@id": `${siteUrl}/#organization` }
    },
    {
      "@type": "FAQPage",
      "@id": `${siteUrl}/#faq`,
      mainEntity: [
        {
          "@type": "Question",
          name: "BabeMacro hangi oyunlar icin kullanilir?",
          acceptedAnswer: { "@type": "Answer", text: "BabeMacro Rise Online Mobile, Knight Online ve genel MMORPG modulleri icin ortak macro cekirdegi ve oyun bazli presetler sunar." }
        },
        {
          "@type": "Question",
          name: "Sinirsiz Client hangi pakette var?",
          acceptedAnswer: { "@type": "Answer", text: "Sinirsiz Client yetkisi 30 gunluk pakette 30 gun boyunca aktiftir. 7 ve 15 gunluk paketler sadece lisans suresini uzatir." }
        }
      ]
    }
  ]
};

export const metadata: Metadata = {
  metadataBase: new URL(siteUrl),
  title: {
    default: "BabeMacro | MMORPG Macro, Lisans ve Sinirsiz Client Paketi",
    template: "%s | BabeMacro"
  },
  description: "BabeMacro; Rise Online Mobile, Knight Online ve diger MMORPG modulleri icin Smart Z/R, class presets, combo builder, profil import/export, launcher updater, HP/MP takibi, party heal, party buff, Client yonetimi, 3 gun deneme, 7/15/30 gun lisans paketleri ve 30 gunluk sinirsiz Client destegi sunan Windows macro yazilimidir.",
  keywords: [
    "BabeMacro",
    "Windows macro yazilimi",
    "oyun macro",
    "MMORPG macro",
    "Rise Online Mobile macro",
    "Knight Online macro",
    "KO macro",
    "coklu oyun macro",
    "oyun modulu macro",
    "HP MP macro",
    "auto attack macro",
    "smart z r macro",
    "class preset macro",
    "combo builder macro",
    "macro profil import export",
    "macro updater launcher",
    "macro kurulum rehberi",
    "Rise Online Mobile macro ayarlari",
    "Knight archer 3-5 macro",
    "HP MP kalibrasyon",
    "client limitleri lisans",
    "party heal macro",
    "party buff macro",
    "lisansli macro",
    "sinirsiz client macro",
    "30 gun macro paketi"
  ],
  alternates: {
    canonical: "/"
  },
  openGraph: {
    title: "BabeMacro",
    description: "Rise Online Mobile, Knight Online ve genel MMORPG modulleri icin Smart Z/R, HP/MP, party heal, party buff, 3 Client standart kullanim ve 30 gunluk pakette sinirsiz Client destekli lisansli Windows macro yazilimi.",
    url: siteUrl,
    siteName: "BabeMacro",
    locale: "tr_TR",
    type: "website",
    images: [
      {
        url: "/babemacro-hero.png",
        width: 1792,
        height: 768,
        alt: "BabeMacro MMORPG macro banner"
      }
    ]
  },
  twitter: {
    card: "summary_large_image",
    title: "BabeMacro",
    description: "Rise Online Mobile, Knight Online ve genel MMORPG modulleriyle Smart Z/R, class presets, 7/15/30 gun lisans paketleri, 3 gun trial ve 30 gunluk pakette sinirsiz Client destekli Windows macro yazilimi.",
    images: ["/babemacro-hero.png"]
  },
  icons: {
    icon: [
      { url: "/favicon.ico" },
      { url: "/favicon-16x16.png", sizes: "16x16", type: "image/png" },
      { url: "/favicon-32x32.png", sizes: "32x32", type: "image/png" },
      { url: "/favicon-48x48.png", sizes: "48x48", type: "image/png" },
      { url: "/favicon-96x96.png", sizes: "96x96", type: "image/png" }
    ],
    shortcut: "/favicon.ico",
    apple: "/apple-touch-icon.png"
  },
  manifest: "/site.webmanifest",
  robots: {
    index: true,
    follow: true
  }
};

export const viewport: Viewport = {
  themeColor: "#7B2CFF"
};

export default function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  return (
    <html lang="tr">
      <body>
        <script
          type="application/ld+json"
          dangerouslySetInnerHTML={{ __html: JSON.stringify(structuredData) }}
        />
        {children}
      </body>
    </html>
  );
}

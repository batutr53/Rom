import type { Metadata, Viewport } from "next";
import "./globals.css";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

export const metadata: Metadata = {
  metadataBase: new URL(siteUrl),
  title: {
    default: "BabeMacro | MMORPG Macro, Lisans ve Sinirsiz Client Paketi",
    template: "%s | BabeMacro"
  },
  description: "BabeMacro; Smart Z/R, class presets, combo builder, profil import/export, launcher updater, HP/MP takibi, party heal, party buff, Client yonetimi, 3 gun deneme, 7/15/30 gun lisans paketleri ve 30 gunluk sinirsiz Client destegi sunan Windows macro yazilimidir.",
  keywords: [
    "BabeMacro",
    "Windows macro yazilimi",
    "oyun macro",
    "MMORPG macro",
    "HP MP macro",
    "auto attack macro",
    "smart z r macro",
    "class preset macro",
    "combo builder macro",
    "macro profil import export",
    "macro updater launcher",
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
    description: "Smart Z/R, class presets, combo builder, HP/MP, party heal, party buff, 3 Client standart kullanim ve 30 gunluk pakette sinirsiz Client destekli lisansli Windows macro yazilimi.",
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
    description: "Smart Z/R, class presets, combo builder, 7/15/30 gun lisans paketleri, 3 gun trial ve 30 gunluk pakette sinirsiz Client destekli Windows macro yazilimi.",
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
      <body>{children}</body>
    </html>
  );
}

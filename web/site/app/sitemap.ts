import type { MetadataRoute } from "next";

export default function sitemap(): MetadataRoute.Sitemap {
  const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://babemacro.com";

  return [
    {
      url: siteUrl,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 1
    },
    {
      url: `${siteUrl}/rise-online-mobile-macro`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.9
    },
    {
      url: `${siteUrl}/knight-online-macro`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.9
    },
    {
      url: `${siteUrl}/mmorpg-macro`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.85
    },
    {
      url: `${siteUrl}/client-yonetimi`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.85
    },
    {
      url: `${siteUrl}/makro-lisans-paketleri`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.85
    },
    {
      url: `${siteUrl}/hp-mp-macro`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.8
    },
    {
      url: `${siteUrl}/party-heal-macro`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.8
    },
    {
      url: `${siteUrl}/macro-kurulum-rehberi`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.78
    },
    {
      url: `${siteUrl}/macro-presetleri`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.78
    },
    {
      url: `${siteUrl}/satin-alma`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.82
    },
    {
      url: `${siteUrl}/update-diagnostics`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.78
    },
    {
      url: `${siteUrl}/oyun-modulu-mimarisi`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.8
    },
    {
      url: `${siteUrl}/rehber`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.82
    },
    {
      url: `${siteUrl}/rehber/mmorpg-macro-secim-rehberi`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.8
    },
    {
      url: `${siteUrl}/rehber/rise-online-mobile-macro-ayarlari`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.78
    },
    {
      url: `${siteUrl}/rehber/knight-archer-35-ayari`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.78
    },
    {
      url: `${siteUrl}/rehber/hp-mp-kalibrasyon`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.76
    },
    {
      url: `${siteUrl}/rehber/client-limitleri-lisans`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.76
    },
    {
      url: `${siteUrl}/rehber/coklu-client-performans`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.78
    },
    {
      url: `${siteUrl}/rehber/lisans-yenileme-sinirsiz-client`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.78
    },
    {
      url: `${siteUrl}/rehber/diagnostics-destek-paketi`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.76
    },
    {
      url: `${siteUrl}/macro-karsilastirma`,
      lastModified: new Date(),
      changeFrequency: "weekly",
      priority: 0.78
    }
  ];
}

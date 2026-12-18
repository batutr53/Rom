# BabeMacro Changelog

## 1.10.0 - 2026-06-18

- Expanded admin sales records with payment reference, delivery status, delivered-at tracking, customer ledger and pending-delivery metrics.
- Added diagnostics auto-classification with primary category, severity, suggested action and customer reply copy flow.
- Added Preset Marketplace v3 filtering by search, source and tags, plus richer Rise/Knight marketplace preset packs.
- Added Setup Wizard v2 full safe-setup action for module defaults, template, smart performance, QA refresh and save.
- Improved launcher module cards for reusable core/module-specific split and added planned Metin2/Silkroad expansion cards.
- Reduced monitor refresh churn for smoother client dragging and added update history summary plus stronger site sales CTA pages.

## 1.9.1 - 2026-06-18

- Added admin user management endpoints and panel actions for admin creation, password reset, block/unblock and clearer login errors.
- Added one-button paid sale delivery flow, diagnostics summary search/filtering and improved purchase-page sales CTA.
- Added QA Center v2 actions for auto-fix, template save, targetless-client disable, smart performance and template preview.
- Added Account updater production details for manifest source, staging directory, backup directory and latest rollback backup.
- Added Monitor performance history snapshots and published the new admin credentials flow.

## 1.9.0 - 2026-06-18

- Added QA Center tab with module pack overview, profile templates, QA checklist, test profile export and module manifest export.
- Added game module pack service, profile template catalog, performance advisor v3 and diagnostics QA/performance attachments.
- Added updater rollback backup helper and richer admin diagnostics fields for QA warnings and performance recommendations.
- Added admin v3 operation timeline, key batch summary, device reset candidates and sales automation delivery metrics.
- Added marketplace v2 metadata, new SEO/sales pages for purchase flow, updater diagnostics and game module architecture, plus QA harness tests.

## 1.8.0 - 2026-06-18

- Added launcher dashboard cards for license, Client, profile, updater and last selected module before the game module opens.
- Added in-app onboarding checklist, deeper Rise/Knight presets, preset source/version badges and profile backup diff summary.
- Added production updater stage text, monitor performance badge and additional low-stutter runtime visibility.
- Added admin sales delivery copy flow and support diagnostics action-plan copy for faster operations.
- Expanded site SEO with a third content package for macro comparison, setup, licensing and performance intent pages.

## 1.7.0 - 2026-06-18

- Added launcher state memory for the last selected game module and a runtime plan layer for module-based macro expansion.
- Added smart performance optimization, monitor performance risk scoring and slow-client overview.
- Added admin auto key generation from sales records and expanded diagnostics summaries with health score, issues and recommendations.
- Added local preset marketplace catalog foundation and site-wide structured SEO data.
- Added corrupt profile recovery from `.bak`, close-time save trigger and production update checklist fixes.

## 1.6.0 - 2026-06-18

- Added safe one-click profile health auto fixes for UI performance mode, missing client template and enabled clients without targets.
- Added client performance presets, advanced Monitor filters/search and personal user preset save/delete flow.
- Added admin diagnostics zip summary upload, key/user/license selectors for operations records and renewal message copy workflow.
- Expanded updater details and SEO guide content for multi-client performance, license renewal and diagnostics support.

## 1.5.0 - 2026-06-18

- Paused selected-client preview capture while the main window is being moved or resized to reduce drag stutter.
- Added profile health checks for target binding, HP/MP areas, OCR areas, guard setup, UI mode and client template readiness.
- Added admin operation update endpoints and panel actions for sales/support status and notes.
- Added macro package comparison SEO page and sitemap entry.

## 1.4.0 - 2026-06-18

- Added UI Performance Mode, virtualized monitor/profile lists, preset library tab, profile history tab, client template flow, and module editor.
- Added persistent admin sales/support operation records through the license API and web admin Operations screen.
- Added production update publish wrapper plus SEO guide hub and long-tail guide pages.

## 1.3.1 - 2026-06-18

- Runtime UI guncellemeleri throttle edildi; worker loop artik WPF UI threadini her 18-60 ms'de zorlamaz.
- Dispatcher bildirimleri coalesce edilip Background priority ile calisir hale getirildi.
- Izle paneli overview hesaplari hizli profiler metriklerinde 300 ms'den sik yenilenmez.
- HP/MP/OCR preview timer araliklari artirildi; pencere surukleme ve genel UI akiciligi iyilestirildi.

## 1.3.0 - 2026-06-18

- Updater gelistirildi: manifestte paket URL varsa exe indirme, SHA256 dogrulama, staging ve helper script ile uygulama degistirme akisi eklendi.
- Hazir preset kutuphanesi eklendi: Rise, Knight ve genel MMORPG presetleri secili clienta tek komutla uygulanabilir.
- Kurulum sihirbazi komutu eklendi: modul presetleri uygulanir, pencere listesi yenilenir, HP/MP-OCR-guard-kaydet adimlari loglanir.
- Performance profiler genisletildi: capture, OCR, input sayaci ve hedef son gorulme metrikleri Izle panelinde gorunur.
- Profil versiyonlama eklendi: timestamp profil yedegi alma ve son yedege geri donme komutlari eklendi.
- Client grup yonetimi eklendi: Farm, Support, Test gruplari, grup baslat/durdur/aktif/pasif komutlari ve client grup alani eklendi.
- Admin panel satis takibi genisletildi: key bazli lokal satis notu, yenileme takibi ve destek sablonu kopyalama eklendi.
- Admin lisans destek araci genisletildi: kullanici detayinda risk ozeti ve diagnostics talep akisi eklendi.
- Site SEO genisletildi: HP/MP macro, party heal macro, kurulum rehberi ve macro presetleri sayfalari eklendi.

## 1.2.0 - 2026-06-18

- Hesap sekmesine guncelleme kontrolu eklendi; uygulama local/HTTPS update manifest okuyup yeni surum, notlar ve paket adresini gosterebilir.
- Diagnostics paketi eklendi; aktif profil, runtime log, kalici log dosyalari, crash raporlari ve ortam bilgileri tek zip olarak disa aktarilir.
- Kalici dosya loglama ve global crash yakalama eklendi.
- Secili Client icin preset import/export akisi eklendi; hedef pencere ve runtime verileri tasinmadan davranis ayarlari tekrar kullanilabilir.
- Izle paneli operasyon kartlariyla genisletildi: toplam, calisan, aktif, guard, kritik ve ortalama loop bilgileri gorunur.
- OCR motoru uyari/mekanik ekranlarindaki islem sembollerini daha iyi koruyacak sekilde iyilestirildi.
- Publish akisi exe SHA256, boyut ve notlarla `latest.json` update manifesti uretir.

## 1.1.0 - 2026-06-18

- Client yonetimi gelistirildi: client kopyalama, silme, yukari/asagi siralama ve lisans limitinde otomatik pasife alma.
- Izle paneli genisletildi: durum, hedef, HP/MP, son input, loop, mekanik guard ve satir bazli aksiyonlar eklendi.
- OCR kalibrasyon akisi eklendi: mob OCR ve mekanik guard alanlari icin crop onizleme, tek tik kalibrasyon ve okunabilir sonuc ozeti.
- Oyun modul presetleri guclendirildi: secili clienta veya tum clientlara modul varsayilanlarini uygulama ve preset aciklamalari eklendi.
- Hesap/lisans metinleri netlestirildi: 30 gunluk paketin sinirsiz Client yetkisi ve 7/15 gunluk keylerin sadece sure uzattigi vurgulandi.
- Admin panel gelistirildi: plan dagilimi, sinirsiz Client metrigi ve paket rehberi eklendi.
- Tanitim sitesi SEO gelistirildi: Rise Online Mobile Macro ve Knight Online Macro landing sayfalari, sitemap kayitlari ve paket ozellikleri eklendi.
- Single exe publish akisi 1.1.0 surumuyle yenilendi.

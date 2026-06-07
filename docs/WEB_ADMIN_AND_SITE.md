# BabeMacro Web Admin and Marketing Site

## Stack

- Admin panel: Vite + React + TypeScript
- Marketing site: Next.js + TypeScript
- API: MacroLicense.Api on `http://localhost:5276`

The marketing site uses Next.js because SEO pages need server-rendered metadata, OpenGraph tags, sitemap, robots.txt, and JSON-LD structured data. A plain React SPA is fine for the admin dashboard, but weaker for search-first sales pages.

## Local URLs

- License API: `http://localhost:5276`
- Admin panel: `http://localhost:3000`
- Marketing site: `http://localhost:3001`

## Local Admin Bootstrap

The API creates a SuperAdmin only when these environment variables are set before startup:

```powershell
$env:MACRO_LICENSE_BOOTSTRAP_ADMIN_EMAIL='admin@BabeMacro.local'
$env:MACRO_LICENSE_BOOTSTRAP_ADMIN_PASSWORD='Admin123456!'
```

Change the password before production. Do not commit production credentials.

## Commands

```powershell
cd D:\BabeMacro\web\admin
npm install
npm run dev
npm run build
```

```powershell
cd D:\BabeMacro\web\site
npm install
npm run dev
npm run build
```

Set `VITE_LICENSE_API_URL` for admin API target and `NEXT_PUBLIC_SITE_URL` for production canonical URLs.

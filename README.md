# Cross-Application REST API Integration — Application A (Marketplace)

> Official requirements: https://vistula.devlabs.pl/grading/?doc=cross-application-rest-api-integration
> Mandatory for final grades 4.0/4.5/5.0, optional for 3.0/3.5. Submission deadline: see Platon.

## Student ID and partner's student ID

- **Student ID (this repository's owner):** 79726
- **Partner's student ID:** _TODO — fill in once a partner for this specific assignment is confirmed_

## Description of the application

"Application A" is one half of a two-application marketplace integration.
It is a fully independent full-stack app — own React frontend, own
ASP.NET Core backend, own database (Postgres, hosted on Supabase) — that:

- exposes full CRUD on its own products over a REST API,
- calls a **partner** application's equivalent REST API, from its own
  backend, to show the partner's products as "external supplier products",
- never accesses the partner's database directly, and never lets its own
  `/api/products` endpoint (the one the partner calls) call back out to
  anyone, which is what prevents the two applications from calling each
  other recursively.

```
Application A (this repo)                 Application B (partner's)
 React frontend + ASP.NET Core API          their own frontend + backend
 own DB (Postgres via Supabase REST API)    their own DB
        \                                        /
         \-----------  REST API (JSON/HTTP)  ----/
          Each backend calls the OTHER's /api/products
```

## Links

- **This application, deployed:**
  - Frontend: https://gentle-grass-006927410.8.azurestaticapps.net
  - Backend API: https://marketplace-a-api.salmontree-30f1f226.polandcentral.azurecontainerapps.io
- **Partner's application, deployed:** _TODO — pending partner confirmation_
- **Partner's GitHub repository:** _TODO — pending partner confirmation_

> **Temporary stand-in, not a submission link:** until a real assignment
> partner is confirmed, a second deployment of this *same* codebase runs
> as "Application B" (`AppName=Application B`, its own separate Supabase
> database) so the cross-application integration can be demonstrated
> live, both directions, rather than only showing the graceful-fallback
> path. It is **not** a different student's work and must not be
> submitted as the partner link above:
> - Frontend: https://gray-meadow-04d1f4910.5.azurestaticapps.net
> - Backend API: https://marketplace-b-api.salmontree-30f1f226.polandcentral.azurecontainerapps.io

## Architecture diagram

```mermaid
flowchart LR
    subgraph AppA["Application A (this repo)"]
        UIA[React frontend] -->|JSON / HTTP| APIA[ASP.NET Core REST API]
        APIA -->|PostgREST| DBA[(Supabase Postgres)]
    end
    subgraph AppB["Application B (partner's)"]
        UIB[Partner frontend] -->|JSON / HTTP| APIB[Partner REST API]
        APIB --> DBB[(Partner's own database)]
    end
    APIA -->|GET /api/products<br/>external supplier products| APIB
    APIB -->|GET /api/products<br/>external supplier products| APIA
```

Each application's `/api/products` only ever reads its *own* database —
neither side's backend ever calls its own `/api/partner-products`
recursively, which is what keeps the two arrows above one-directional per
request instead of looping.

## REST API documentation

Shared contract (agree this with your partner):

```json
{
  "id": 101,
  "name": "Moroccan Leather Bag",
  "description": "Handmade leather bag",
  "price": 120.00,
  "currency": "PLN",
  "source": "Application A"
}
```

| Method | Path | Description |
|---|---|---|
| GET | `/api/products` | This app's own products — **this is also the exact endpoint the partner's backend calls** to read this app's catalog |
| GET | `/api/products/{id}` | A single local product |
| POST | `/api/products` | Create a local product |
| PUT | `/api/products/{id}` | Update a local product |
| DELETE | `/api/products/{id}` | Delete a local product |
| GET | `/api/partner-products` | This app's own backend calling out to the partner's `/api/products`, with graceful fallback if unreachable |
| GET | `/api/catalog` | Convenience: local + external products in one response |

### Example requests and responses (actually run, see `doc/screenshots/`)

Create a product:
```bash
curl -X POST http://localhost:5106/api/products \
  -H "Content-Type: application/json" \
  -d '{"name":"Moroccan Leather Bag","description":"Handmade leather bag","price":120.00,"currency":"PLN"}'
```
```json
{"id":1,"name":"Moroccan Leather Bag","description":"Handmade leather bag","price":120.00,"currency":"PLN","source":"Application A"}
```

Combined local + external catalog (`doc/screenshots/api-requests.jpg` shows this exact response in a browser):
```bash
curl http://localhost:5106/api/catalog
```
```json
{
  "local": [
    {"id":1,"name":"Moroccan Leather Bag","description":"Handmade leather bag","price":120.00,"currency":"PLN","source":"Application A"}
  ],
  "external": {
    "available": true,
    "error": null,
    "products": [
      {"id":1,"name":"Berber Carpet","description":"Hand-woven wool carpet","price":450.00,"currency":"PLN","source":"Application B"}
    ]
  }
}
```

External API unavailable (partner down) — note `available:false` with **HTTP 200**, not a crash:
```json
{"available":false,"error":"Connection refused (localhost:5201)","products":[]}
```

Delete a product:
```bash
curl -X DELETE http://localhost:5106/api/products/1
# -> HTTP 204 No Content
```

## Instructions for running locally

### Prerequisites

- .NET SDK 10 (or whatever matches `ApplicationA.Api.csproj`'s target framework)
- Node.js + npm
- A Supabase project (free tier) — used as-is, no local database needed.
  This repo's `appsettings.json` already points at a live project, so
  there is nothing to set up to just run it locally.

### 1. Database

No local setup required: this app stores its products in Supabase
(Postgres), accessed through Supabase's REST API (PostgREST) with a
publishable key — see
[`ApplicationA.Api/Services/SupabaseProductRepository.cs`](ApplicationA.Api/Services/SupabaseProductRepository.cs).
To point at your own Supabase project instead, create one (free) and the
`products` table (`id` identity, `name`, `description`, `price`,
`currency`, `source`, with permissive demo RLS policies for this
non-sensitive public data), then update `Supabase:Url` /
`Supabase:PublishableKey` below.

### 2. Backend

```bash
cd ApplicationA.Api
dotnet restore
dotnet run
```
By default it listens on whatever
`ApplicationA.Api/Properties/launchSettings.json` specifies; override with
`ASPNETCORE_URLS=http://localhost:5106 dotnet run` if you want a fixed
port.

Configuration (via `appsettings.json`, environment variables, or user
secrets — `.env`/`.env.*` files are gitignored, not committed):
- `Supabase:Url` / `Supabase:PublishableKey` — your Supabase project's API
  URL and publishable (anon) key (Project Settings → API in the Supabase
  dashboard). Not a database password — this never connects to Postgres
  directly.
- `AppName` — the value stamped on every product you create (keep this as
  the name your partner expects, e.g. "Application A")
- `PartnerApi:BaseUrl` — your partner's deployed API base URL (leave empty
  until they've deployed; the app degrades gracefully while it's empty or
  unreachable)
- `Cors:AllowedOrigins` — origins allowed to call this API (add your
  deployed frontend's URL here once it's live)

### 3. Frontend

```bash
cd applicationa-frontend
npm install
npm run dev
```
Set `VITE_API_BASE_URL` in `applicationa-frontend/.env` to point at your
backend (defaults to `http://localhost:5106`).

## Screenshots

`doc/screenshots/application-running.jpg` — both sections side by side,
clearly distinguishing sources:

![Application running, showing local and external products](doc/screenshots/application-running.jpg)

- **Our products** (local, from this app's own database): *Moroccan
  Leather Bag* — badge `Local`, source `Application A`.
- **External supplier products** (fetched live from the partner's API):
  *Berber Carpet* — badge `External`, source `Application B`.

`doc/screenshots/api-requests.jpg` — the raw JSON of `/api/catalog`,
showing the same local/external split at the API level.

## What was verified (locally, in this environment)

Because this assignment genuinely needs **two** running applications to
test the integration end-to-end, a second instance of this same backend
was run as a stand-in "Application B" (different port, different
Supabase table, `AppName=Application B`), each pointed at the other as
its partner, to prove the real cross-application behavior rather than
just reading the code:

- **CRUD against the live Supabase project**: created, edited, and
  deleted a product, confirmed each change round-tripped through the
  backend and Supabase (PostgREST) and re-rendered correctly, both
  through the React UI and via direct `curl` requests to the running
  backend.
- **Local/external distinction**: Application A's UI correctly showed its
  own "Moroccan Leather Bag" under "Our products" (badge `Local`,
  source `Application A`) and the stand-in Application B's "Berber Carpet"
  under "External supplier products" (badge `External`,
  source `Application B`) — fetched live over real HTTP between the two
  running instances, exactly the example from the assignment brief.
- **Bidirectional**: confirmed the same worked in reverse (B showing A's
  product as external).
- **No recursion**: `/api/products` never calls out to the partner — only
  `/api/partner-products` does, and only in one direction per request.
- **Resilience**: killed the stand-in "Application B" process and
  confirmed `/api/partner-products` on Application A returned
  `{"available": false, "error": "...", "products": []}` with **HTTP 200**
  (not a crash or 500), while `/api/products` (local data) kept returning
  normal `200` responses throughout.
- **Build**: `dotnet build` succeeds with 0 errors.

## Deployment (you still need to do this — it requires your own accounts)

Deployment is **mandatory** for this assignment (not optional, per the
official requirements) and must stay up until the grade is finalized.
Running on localhost only is explicitly stated as not sufficient. The
database (Supabase) is already live and public; only the backend and
frontend still need hosting. This repo is ready to deploy as-is:

- **Backend**: `docker-compose.yml` builds the API image, already wired
  to the live Supabase project via `Supabase__Url` /
  `Supabase__PublishableKey` — works as-is on any host that can run
  Docker Compose (a small VPS, Railway, Render's "Docker" service type,
  Fly.io, etc.). Set `PartnerApi__BaseUrl` to your partner's real deployed
  URL once they're live, and add your deployed frontend's origin to
  `Cors__AllowedOrigins__0`.
- **Frontend**: it's a static Vite build (`npm run build` → `dist/`), so
  any static host works (Vercel, Netlify, GitHub Pages, or served by the
  same Docker host via nginx). Point `VITE_API_BASE_URL` at your deployed
  backend's public URL before building.

**Deploying specifically to Microsoft Azure?** See
[`azure/README.md`](azure/README.md) and [`azure/deploy.sh`](azure/deploy.sh)
— a ready-to-run script for Azure Container Apps (backend, free-grant
Consumption plan) + Azure Static Web Apps (frontend, free tier), reading
from the same already-live Supabase project — $0 total.

**Backend: deployed and verified live** — `azure/deploy.sh` has been run
(resource group `rg-marketplace-a`, Poland Central). The container image
was built and pushed locally with `docker buildx build --push` rather
than `az acr build`, because ACR Tasks (cloud-side builds) are blocked on
this subscription pending an Azure support request. The live backend was
exercised end-to-end (`POST`/`DELETE /api/products` round-tripped through
the real Supabase-backed database) at
https://marketplace-a-api.salmontree-30f1f226.polandcentral.azurecontainerapps.io

**Frontend: deployed and verified live** — Azure Static Web App
`marketplace-a-frontend` (Central US), built and deployed via GitHub
Actions (`.github/workflows/azure-static-web-apps.yml`) on every push to
`main`. Verified end-to-end through the real site itself: added a
product through the live UI at
https://gentle-grass-006927410.8.azurestaticapps.net, confirmed it
appeared under "Our products", then deleted it — both round-tripped
through the real deployed backend and Supabase.

## Still open (can't be solved by writing more code)

- [ ] Confirm your actual partner for *this* assignment (per the official
      rules this can reuse a previous project, but **each student must
      create a new, separate GitHub repository** for it)
- [ ] Fill in the partner's student ID and the two remaining TODO links
      above (their deployed app and their repo)
- [x] This application deployed publicly (both frontend and backend) —
      your partner's side still needs to deploy theirs; then wire up
      `PartnerApi:BaseUrl` / `Cors:AllowedOrigins` on both ends
- [x] Pushed to its own new GitHub repo:
      https://github.com/79726-rida/cross-application-rest-api-integration
- [ ] Get the exact deadline from Platon

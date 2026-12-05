# Deploying Application A to Microsoft Azure

This hosts two pieces of Application A on Azure; the database lives on
Supabase instead (see below), so there is no Azure database cost at all.

| Piece | Service | Why |
|---|---|---|
| Backend (ASP.NET Core API) | **Azure Container Apps** | Uses the existing `ApplicationA.Api/Dockerfile` as-is. Consumption plan has a real monthly free grant (180,000 vCPU-s + 360,000 GiB-s + 2M requests) — plenty for a student demo. |
| Database | **Supabase** (free tier) | Postgres, accessed through Supabase's auto-generated REST API (PostgREST) via a publishable key — see `ApplicationA.Api/Services/SupabaseProductRepository.cs`. Free indefinitely; needs no Azure resource and no DB password, only the project URL + publishable key. The course's own guidance explicitly allows this: "Supabase PostgreSQL via backend JDBC or API is acceptable". |
| Frontend (React/Vite) | **Azure Static Web Apps** | Free tier, built for exactly this (static SPA), gives you a free `*.azurestaticapps.net` subdomain, and wires up GitHub Actions CI/CD automatically. |

This satisfies the assignment's deployment requirement ("free hosting
services and free subdomains are acceptable") at $0 — Container Apps,
Static Web Apps, and Supabase are all used within their free tiers.

## 0. One-time setup

```bash
# Already done in this environment:
brew install azure-cli

# You need to do this yourself - it opens a browser for YOUR Microsoft login:
az login

# If you have more than one subscription:
az account list -o table
az account set --subscription "<name-or-id>"
```

The Supabase project itself is already created (project `marketplace-a`,
see the main `README.md` / `appsettings.json` for its URL and publishable
key) — no separate Supabase setup step is needed here.

## 1. Automated path: `azure/deploy.sh`

Once you've run `az login` yourself, from `rest_api_integration/`:

```bash
./azure/deploy.sh
```

This creates, in order: a resource group, an Azure Container Registry,
builds the backend image **in the cloud** (`az acr build` — no local
Docker needed), a Container Apps environment, and the container app
itself — wired to the existing Supabase project via
`Supabase__Url` / `Supabase__PublishableKey` env vars (no new database is
created). It prints the backend's public URL at the end.

Read the script before running it — the top has editable configuration
(region, names). It uses randomised globally-unique names so it won't
collide with anyone else's resources.

### Then: the frontend (Static Web Apps)

Easiest is the Azure Portal, since it wires up GitHub Actions for you:
1. Push this repo to GitHub first (see the project's main README — this
   step still needs your own GitHub repo for the assignment anyway).
2. Azure Portal → Create a resource → **Static Web App**.
3. Plan: **Free**. Link it to your GitHub repo.
4. Build details: **Build preset: React**, App location:
   `/applicationa-frontend`, Output location: `dist`.
5. Azure creates a GitHub Actions workflow in your repo automatically and
   deploys on every push to your default branch.
6. Before the first real build, set the `VITE_API_BASE_URL` build-time
   variable (Static Web App → Configuration → or an `.env.production` file
   in `applicationa-frontend/`) to your Container App's URL from step 1's
   output.

Or via CLI (equivalent, no portal needed):
```bash
az staticwebapp create \
  --name marketplace-a-frontend \
  --resource-group rg-marketplace-a \
  --source https://github.com/<you>/<your-repo> \
  --branch main \
  --app-location "/applicationa-frontend" \
  --output-location "dist" \
  --login-with-github
```

### Wiring it all together

Once both are up:
```bash
# Point the backend's CORS at the real frontend URL
az containerapp update --resource-group rg-marketplace-a --name marketplace-a-api \
  --set-env-vars Cors__AllowedOrigins__0=https://<your-swa-name>.azurestaticapps.net

# Once your partner is deployed too, point your backend at their API
az containerapp update --resource-group rg-marketplace-a --name marketplace-a-api \
  --set-env-vars PartnerApi__BaseUrl=https://<partner-api-url>
```

## 2. Tearing it down

When you no longer need it (after grading), delete the Azure resources in
one shot (this does not touch the Supabase project, which is separate):
```bash
az group delete --name rg-marketplace-a --yes --no-wait
```
(Keep it up until the course requirement says you no longer need to —
check `COURSE_PLAN/03_rest_api_integration.md` for that date.)

## 3. Verifying the deployment

```bash
curl https://<your-container-app>.azurecontainerapps.io/api/products
curl https://<your-container-app>.azurecontainerapps.io/api/catalog
```
And open the Static Web App's URL in a browser — should look exactly
like `doc/screenshots/application-running.jpg`, just with a public URL
this time.

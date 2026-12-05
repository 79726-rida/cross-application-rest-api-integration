#!/usr/bin/env bash
# Deploys Application A to Microsoft Azure:
#   - Azure Container Apps (backend, using the existing Dockerfile)
#   - Azure Static Web Apps (frontend)
#
# The database is Supabase (free Postgres-as-a-service via its REST API) -
# see ApplicationA.Api/Services/SupabaseProductRepository.cs - so this
# script does NOT create any Azure database. It only needs the Supabase
# project URL and publishable key, passed below as container env vars.
#
# Prerequisites:
#   - Azure CLI installed (brew install azure-cli)
#   - `az login` already run, with the right subscription selected
#     (`az account set --subscription <name-or-id>` if you have more than one)
#
# This script WILL create real, billable Azure resources under your
# account (Container Apps/ACR - Static Web Apps is free). Read it before
# running it. It is idempotent-ish (uses `az ... create --only-show-errors`
# and ignores "already exists" where practical) but is meant to be run
# once, top to bottom.
#
# Usage:
#   cd rest_api_integration
#   ./azure/deploy.sh

set -euo pipefail

# ---- Configuration - edit these -------------------------------------------
RESOURCE_GROUP="rg-marketplace-a"
LOCATION="polandcentral"                  # pick a region close to you/your partner/the grader
UNIQUE_SUFFIX="$(whoami | tr -cd 'a-z0-9')$RANDOM"  # keeps names globally unique
ACR_NAME="acrmarketplacea${UNIQUE_SUFFIX}"          # Azure Container Registry name: lowercase, alphanumeric only
CONTAINERAPPS_ENV="cae-marketplace-a"
CONTAINER_APP_NAME="marketplace-a-api"
SWA_NAME="marketplace-a-frontend"

# Supabase project (database) - from `appsettings.json` / the Supabase
# dashboard (Project Settings -> API). No DB password needed: this app
# talks to Supabase over its REST API (PostgREST) using the publishable key.
SUPABASE_URL="https://vxvbejdvulvnztvryqgk.supabase.co"
SUPABASE_PUBLISHABLE_KEY="sb_publishable_LPMANo0y-zWyFMIELkkMIw_3sPMFE8j"
# ---------------------------------------------------------------------------

echo "== Resource group =="
az group create --name "$RESOURCE_GROUP" --location "$LOCATION" --only-show-errors

echo "== Azure Container Registry =="
az acr create --resource-group "$RESOURCE_GROUP" --name "$ACR_NAME" \
  --location "$LOCATION" --sku Basic --admin-enabled true --only-show-errors

echo "== Build & push the backend image (az acr build - no local Docker needed) =="
az acr build --registry "$ACR_NAME" --image marketplace-a-api:latest \
  ./ApplicationA.Api --only-show-errors

ACR_LOGIN_SERVER="$(az acr show --name "$ACR_NAME" --query loginServer -o tsv)"
ACR_USERNAME="$(az acr credential show --name "$ACR_NAME" --query username -o tsv)"
ACR_PASSWORD="$(az acr credential show --name "$ACR_NAME" --query 'passwords[0].value' -o tsv)"

echo "== Container Apps environment =="
az extension add --name containerapp --upgrade --only-show-errors -y || true
az containerapp env create \
  --resource-group "$RESOURCE_GROUP" --name "$CONTAINERAPPS_ENV" \
  --location "$LOCATION" --only-show-errors

echo "== Deploy the backend container app =="
az containerapp create \
  --resource-group "$RESOURCE_GROUP" --name "$CONTAINER_APP_NAME" \
  --environment "$CONTAINERAPPS_ENV" \
  --image "${ACR_LOGIN_SERVER}/marketplace-a-api:latest" \
  --registry-server "$ACR_LOGIN_SERVER" \
  --registry-username "$ACR_USERNAME" --registry-password "$ACR_PASSWORD" \
  --target-port 8080 --ingress external \
  --min-replicas 0 --max-replicas 1 \
  --cpu 0.25 --memory 0.5Gi \
  --env-vars \
    "Supabase__Url=${SUPABASE_URL}" \
    "Supabase__PublishableKey=${SUPABASE_PUBLISHABLE_KEY}" \
    "AppName=Application A" \
    "PartnerApi__BaseUrl=" \
    "Cors__AllowedOrigins__0=https://PLACEHOLDER.azurestaticapps.net" \
  --only-show-errors

API_URL="https://$(az containerapp show --resource-group "$RESOURCE_GROUP" --name "$CONTAINER_APP_NAME" --query 'properties.configuration.ingress.fqdn' -o tsv)"

echo
echo "================================================================"
echo "Backend deployed at: $API_URL"
echo "Database: Supabase (already live, no Azure resource created for it)"
echo "================================================================"
echo
echo "Next steps (manual, see azure/README.md for detail):"
echo "1. Create the Static Web App for the frontend (az staticwebapp create,"
echo "   or the 'Azure Static Web Apps' GitHub integration - easier)."
echo "2. Set VITE_API_BASE_URL=$API_URL in the frontend before building."
echo "3. Update this container app's Cors__AllowedOrigins__0 to your real"
echo "   Static Web App URL:"
echo "   az containerapp update --resource-group $RESOURCE_GROUP --name $CONTAINER_APP_NAME \\"
echo "     --set-env-vars Cors__AllowedOrigins__0=https://<your-swa>.azurestaticapps.net"
echo "4. Once your partner is deployed, set PartnerApi__BaseUrl the same way."

#!/bin/bash
set -e

# ============================================================
# Expense Management App - Deployment Script (with GenAI)
# ============================================================
# Prerequisites:
#   - Azure CLI logged in (az login)
#   - jq installed
#   - dotnet SDK installed
#   - Python 3 + pip3 installed
#   - ODBC Driver 18 for SQL Server installed
#
# Fill in the variables below before running:
#   ADMIN_OBJECT_ID - your Azure AD object ID (az ad signed-in-user show --query id -o tsv)
#   ADMIN_LOGIN     - your UPN e.g. user@domain.com

RESOURCE_GROUP="rg-expensemgmt-demo"
LOCATION="uksouth"
ADMIN_OBJECT_ID=""   # TODO: set to your Azure AD object ID
ADMIN_LOGIN=""       # TODO: set to your UPN e.g. user@domain.com

# ---- Validate required variables ----
if [ -z "$ADMIN_OBJECT_ID" ] || [ -z "$ADMIN_LOGIN" ]; then
  echo "ERROR: Please set ADMIN_OBJECT_ID and ADMIN_LOGIN at the top of this script before running."
  exit 1
fi

echo "================================================"
echo " Expense Management App Deployment (with GenAI)"
echo "================================================"
echo "Resource Group : $RESOURCE_GROUP"
echo "Location       : $LOCATION"
echo "Admin Login    : $ADMIN_LOGIN"
echo ""

# ---- Create resource group ----
echo "Creating resource group '$RESOURCE_GROUP'..."
az group create --name $RESOURCE_GROUP --location $LOCATION --output none
echo "  ✓ Resource group ready"

# ---- Deploy Bicep (with GenAI) ----
echo "Deploying infrastructure including Azure OpenAI and AI Search (this may take several minutes)..."
DEPLOYMENT_OUTPUT=$(az deployment group create \
  --resource-group $RESOURCE_GROUP \
  --template-file infra/main.bicep \
  --parameters location=$LOCATION adminObjectId=$ADMIN_OBJECT_ID adminLogin=$ADMIN_LOGIN deployGenAI=true \
  --query properties.outputs --output json)

echo "  ✓ Infrastructure deployed"

# ---- Extract deployment outputs ----
APP_SERVICE_NAME=$(echo $DEPLOYMENT_OUTPUT | jq -r '.appServiceName.value')
SQL_SERVER_FQDN=$(echo $DEPLOYMENT_OUTPUT | jq -r '.sqlServerFqdn.value')
DATABASE_NAME=$(echo $DEPLOYMENT_OUTPUT | jq -r '.databaseName.value')
MANAGED_IDENTITY_CLIENT_ID=$(echo $DEPLOYMENT_OUTPUT | jq -r '.managedIdentityClientId.value')
APP_SERVICE_URL=$(echo $DEPLOYMENT_OUTPUT | jq -r '.appServiceUrl.value')
MANAGED_IDENTITY_NAME=$(echo $DEPLOYMENT_OUTPUT | jq -r '.managedIdentityName.value' 2>/dev/null || echo "")
OPENAI_ENDPOINT=$(echo $DEPLOYMENT_OUTPUT | jq -r '.openAIEndpoint.value // ""')
OPENAI_MODEL_NAME=$(echo $DEPLOYMENT_OUTPUT | jq -r '.openAIModelName.value // ""')
SEARCH_ENDPOINT=$(echo $DEPLOYMENT_OUTPUT | jq -r '.searchEndpoint.value // ""')

echo ""
echo "Deployment outputs:"
echo "  App Service    : $APP_SERVICE_NAME"
echo "  SQL Server     : $SQL_SERVER_FQDN"
echo "  Database       : $DATABASE_NAME"
echo "  Identity       : $MANAGED_IDENTITY_NAME"
echo "  OpenAI         : $OPENAI_ENDPOINT"
echo "  AI Search      : $SEARCH_ENDPOINT"
echo ""

# ---- Configure App Service settings ----
echo "Configuring App Service settings..."
az webapp config appsettings set \
  --name $APP_SERVICE_NAME \
  --resource-group $RESOURCE_GROUP \
  --settings \
    "ConnectionStrings__DefaultConnection=Server=tcp:$SQL_SERVER_FQDN,1433;Database=$DATABASE_NAME;Authentication=Active Directory Managed Identity;User Id=$MANAGED_IDENTITY_CLIENT_ID;Encrypt=True;TrustServerCertificate=False;" \
    "AZURE_CLIENT_ID=$MANAGED_IDENTITY_CLIENT_ID" \
  --output none
echo "  ✓ Core App Service settings configured"

# ---- Configure GenAI settings ----
if [ -n "$OPENAI_ENDPOINT" ] && [ "$OPENAI_ENDPOINT" != "" ]; then
  echo "Configuring Azure OpenAI and AI Search settings..."
  az webapp config appsettings set \
    --name $APP_SERVICE_NAME \
    --resource-group $RESOURCE_GROUP \
    --settings \
      "OpenAI__Endpoint=$OPENAI_ENDPOINT" \
      "OpenAI__DeploymentName=$OPENAI_MODEL_NAME" \
      "ManagedIdentityClientId=$MANAGED_IDENTITY_CLIENT_ID" \
      "AzureSearch__Endpoint=$SEARCH_ENDPOINT" \
    --output none
  echo "  ✓ GenAI settings configured"
else
  echo "  ⚠ GenAI resources not deployed - chat UI will show dummy response"
fi

# ---- Wait for SQL Server to be ready ----
echo "Waiting 30 seconds for SQL Server to be ready..."
sleep 30

# ---- Add firewall rules ----
echo "Configuring SQL Server firewall rules..."
MY_IP=$(curl -s https://api.ipify.org)
SQL_SERVER_NAME=$(echo $SQL_SERVER_FQDN | cut -d'.' -f1)

az sql server firewall-rule create \
  --resource-group $RESOURCE_GROUP \
  --server $SQL_SERVER_NAME \
  --name "AllowAllAzureIPs" \
  --start-ip-address 0.0.0.0 \
  --end-ip-address 0.0.0.0 \
  --output none --only-show-errors

az sql server firewall-rule create \
  --resource-group $RESOURCE_GROUP \
  --server $SQL_SERVER_NAME \
  --name "AllowDeploymentIP" \
  --start-ip-address $MY_IP \
  --end-ip-address $MY_IP \
  --output none --only-show-errors

echo "  ✓ Firewall rules configured (deployment IP: $MY_IP)"
echo "Waiting 15 seconds for firewall rules to take effect..."
sleep 15

# ---- Install Python packages ----
echo "Installing Python packages..."
pip3 install --quiet pyodbc azure-identity
echo "  ✓ Python packages installed"

# ---- Update SQL scripts with actual server/database values ----
echo "Updating SQL scripts with deployment values..."

sed -i.bak "s/example.database.windows.net/$SQL_SERVER_FQDN/g" run-sql.py && rm -f run-sql.py.bak
sed -i.bak "s/database_name/$DATABASE_NAME/g" run-sql.py && rm -f run-sql.py.bak

sed -i.bak "s/example.database.windows.net/$SQL_SERVER_FQDN/g" run-sql-dbrole.py && rm -f run-sql-dbrole.py.bak
sed -i.bak "s/database_name/$DATABASE_NAME/g" run-sql-dbrole.py && rm -f run-sql-dbrole.py.bak

sed -i.bak "s/example.database.windows.net/$SQL_SERVER_FQDN/g" run-sql-stored-procs.py && rm -f run-sql-stored-procs.py.bak
sed -i.bak "s/database_name/$DATABASE_NAME/g" run-sql-stored-procs.py && rm -f run-sql-stored-procs.py.bak

# Update managed identity name in script.sql
sed -i.bak "s/MANAGED-IDENTITY/$MANAGED_IDENTITY_NAME/g" script.sql && rm -f script.sql.bak

echo "  ✓ Scripts updated"

# ---- Run database setup scripts ----
echo "Running database schema script..."
python3 run-sql.py

echo "Running database role assignment script..."
python3 run-sql-dbrole.py

echo "Running stored procedures script..."
python3 run-sql-stored-procs.py

echo "  ✓ Database setup complete"

# ---- Build and package the app ----
echo "Building application..."
cd app && dotnet publish -c Release -o publish
cd publish && zip -r ../../app.zip . && cd ../..
echo "  ✓ Application built and packaged"

# ---- Deploy app to Azure App Service ----
echo "Deploying application to App Service..."
az webapp deploy \
  --resource-group $RESOURCE_GROUP \
  --name $APP_SERVICE_NAME \
  --src-path ./app.zip
echo "  ✓ Application deployed"

echo ""
echo "================================================"
echo " Deployment Complete!"
echo "================================================"
echo "App is available at: https://$APP_SERVICE_URL/Index"

#!/bin/bash
# deploy-with-chat.sh - Deploy the Expense Management System WITH Azure OpenAI + AI Search
# Edit the RESOURCE_GROUP variable below before running.
set -e

# ============================================================
# CONFIGURATION - Edit these values before running
# ============================================================
RESOURCE_GROUP="rg-expensemgmt-demo"
LOCATION="uksouth"

# ============================================================
# Resolve Entra ID admin identity
# ============================================================
echo "Resolving Azure identity…"
ADMIN_LOGIN=$(az account show --query user.name -o tsv)
ADMIN_OBJECT_ID=$(az ad user show --id "$ADMIN_LOGIN" --query id -o tsv 2>/dev/null || \
                  az ad sp show --id "$ADMIN_LOGIN" --query id -o tsv 2>/dev/null || \
                  echo "")

if [ -z "$ADMIN_OBJECT_ID" ]; then
  echo "ERROR: Could not resolve object ID for $ADMIN_LOGIN"
  exit 1
fi
echo "Admin: $ADMIN_LOGIN ($ADMIN_OBJECT_ID)"

# ============================================================
# Create resource group
# ============================================================
echo "Creating resource group $RESOURCE_GROUP…"
az group create --name "$RESOURCE_GROUP" --location "$LOCATION" --output none

# ============================================================
# Deploy infrastructure (with GenAI)
# ============================================================
echo "Deploying infrastructure with GenAI (this may take several minutes)…"
DEPLOYMENT_OUTPUT=$(az deployment group create \
  --resource-group "$RESOURCE_GROUP" \
  --template-file infrastructure/main.bicep \
  --parameters \
      location="$LOCATION" \
      adminLogin="$ADMIN_LOGIN" \
      adminObjectId="$ADMIN_OBJECT_ID" \
      deployGenAI=true \
  --query properties.outputs \
  -o json)

APP_SERVICE_URL=$(echo "$DEPLOYMENT_OUTPUT"         | python3 -c "import sys,json; d=json.load(sys.stdin); print(d['appServiceUrl']['value'])")
SQL_SERVER_FQDN=$(echo "$DEPLOYMENT_OUTPUT"         | python3 -c "import sys,json; d=json.load(sys.stdin); print(d['sqlServerFqdn']['value'])")
DATABASE_NAME=$(echo "$DEPLOYMENT_OUTPUT"           | python3 -c "import sys,json; d=json.load(sys.stdin); print(d['databaseName']['value'])")
MANAGED_IDENTITY_CLIENT_ID=$(echo "$DEPLOYMENT_OUTPUT" | python3 -c "import sys,json; d=json.load(sys.stdin); print(d['managedIdentityClientId']['value'])")
MANAGED_IDENTITY_PRINCIPAL_ID=$(echo "$DEPLOYMENT_OUTPUT" | python3 -c "import sys,json; d=json.load(sys.stdin); print(d['managedIdentityPrincipalId']['value'])")
MANAGED_IDENTITY_NAME=$(echo "$DEPLOYMENT_OUTPUT"   | python3 -c "import sys,json; d=json.load(sys.stdin); print(d.get('managedIdentityName',{}).get('value',''))" 2>/dev/null || echo "")
APP_SERVICE_NAME=$(echo "$DEPLOYMENT_OUTPUT"        | python3 -c "import sys,json; d=json.load(sys.stdin); print(d.get('appServiceName',{}).get('value',''))" 2>/dev/null || echo "")
OPENAI_ENDPOINT=$(echo "$DEPLOYMENT_OUTPUT"         | python3 -c "import sys,json; d=json.load(sys.stdin); print(d.get('openAIEndpoint',{}).get('value',''))" 2>/dev/null || echo "")
OPENAI_MODEL_NAME=$(echo "$DEPLOYMENT_OUTPUT"       | python3 -c "import sys,json; d=json.load(sys.stdin); print(d.get('openAIModelName',{}).get('value',''))" 2>/dev/null || echo "")
SEARCH_ENDPOINT=$(echo "$DEPLOYMENT_OUTPUT"         | python3 -c "import sys,json; d=json.load(sys.stdin); print(d.get('searchEndpoint',{}).get('value',''))" 2>/dev/null || echo "")
SQL_SERVER_NAME=$(echo "$SQL_SERVER_FQDN" | cut -d'.' -f1)

echo ""
echo "Deployed resources:"
echo "  App Service:         $APP_SERVICE_URL"
echo "  SQL Server:          $SQL_SERVER_FQDN"
echo "  Database:            $DATABASE_NAME"
echo "  Managed Identity:    $MANAGED_IDENTITY_NAME"
echo "  App Service Name:    $APP_SERVICE_NAME"
echo "  OpenAI Endpoint:     $OPENAI_ENDPOINT"
echo "  OpenAI Model:        $OPENAI_MODEL_NAME"
echo "  Search Endpoint:     $SEARCH_ENDPOINT"

# ============================================================
# Configure App Service application settings
# ============================================================
echo ""
echo "Configuring App Service settings…"
az webapp config appsettings set \
  --resource-group "$RESOURCE_GROUP" \
  --name "$APP_SERVICE_NAME" \
  --settings \
    "ConnectionStrings__DefaultConnection=Server=tcp:$SQL_SERVER_FQDN;Database=$DATABASE_NAME;Authentication=Active Directory Managed Identity;User Id=$MANAGED_IDENTITY_CLIENT_ID;" \
    "ManagedIdentityClientId=$MANAGED_IDENTITY_CLIENT_ID" \
    "AZURE_CLIENT_ID=$MANAGED_IDENTITY_CLIENT_ID" \
    "OpenAI__Endpoint=$OPENAI_ENDPOINT" \
    "OpenAI__DeploymentName=$OPENAI_MODEL_NAME" \
    "SearchEndpoint=$SEARCH_ENDPOINT" \
  --output none
echo "App settings configured."

# ============================================================
# Wait for SQL Server to be fully ready
# ============================================================
echo "Waiting 30 seconds for SQL Server to be fully ready…"
sleep 30

# ============================================================
# SQL Firewall rules
# ============================================================
MY_IP=$(curl -s https://api.ipify.org)
echo "Adding firewall rules (current IP: $MY_IP)…"
az sql server firewall-rule create \
  --resource-group "$RESOURCE_GROUP" \
  --server "$SQL_SERVER_NAME" \
  --name "AllowAllAzureIPs" \
  --start-ip-address 0.0.0.0 \
  --end-ip-address 0.0.0.0 \
  --output none

az sql server firewall-rule create \
  --resource-group "$RESOURCE_GROUP" \
  --server "$SQL_SERVER_NAME" \
  --name "DeploymentMachine" \
  --start-ip-address "$MY_IP" \
  --end-ip-address "$MY_IP" \
  --output none
echo "Firewall rules added."

# ============================================================
# Install Python dependencies
# ============================================================
echo "Installing Python dependencies…"
pip3 install --quiet pyodbc azure-identity

# ============================================================
# Update connection details in Python scripts
# ============================================================
echo "Updating Python script configuration…"
sed -i.bak "s/YOUR-SERVER\.database\.windows\.net/$SQL_SERVER_FQDN/g" run-sql.py            && rm -f run-sql.py.bak
sed -i.bak "s/YOUR-SERVER\.database\.windows\.net/$SQL_SERVER_FQDN/g" run-sql-dbrole.py     && rm -f run-sql-dbrole.py.bak
sed -i.bak "s/YOUR-SERVER\.database\.windows\.net/$SQL_SERVER_FQDN/g" run-sql-stored-procs.py && rm -f run-sql-stored-procs.py.bak
sed -i.bak "s/ExpenseDB/$DATABASE_NAME/g" run-sql.py             && rm -f run-sql.py.bak
sed -i.bak "s/ExpenseDB/$DATABASE_NAME/g" run-sql-dbrole.py      && rm -f run-sql-dbrole.py.bak
sed -i.bak "s/ExpenseDB/$DATABASE_NAME/g" run-sql-stored-procs.py && rm -f run-sql-stored-procs.py.bak

# Replace managed identity name placeholder in script.sql
cp script.sql script.sql.orig
sed -i.bak "s/MANAGED-IDENTITY-NAME/$MANAGED_IDENTITY_NAME/g" script.sql && rm -f script.sql.bak

# ============================================================
# Import database schema
# ============================================================
echo ""
echo "Importing database schema…"
python3 run-sql.py

# ============================================================
# Configure database roles for managed identity
# ============================================================
echo ""
echo "Configuring database roles for managed identity…"
python3 run-sql-dbrole.py

# Restore script.sql placeholder form for re-runs
cp script.sql.orig script.sql && rm -f script.sql.orig

# ============================================================
# Deploy stored procedures
# ============================================================
echo ""
echo "Deploying stored procedures…"
python3 run-sql-stored-procs.py

# ============================================================
# Deploy application code
# ============================================================
echo ""
echo "Deploying application to App Service…"
az webapp deploy \
  --resource-group "$RESOURCE_GROUP" \
  --name "$APP_SERVICE_NAME" \
  --src-path ./app.zip \
  --type zip \
  --output none

# ============================================================
# Deploy Chat UI (Python Flask)
# ============================================================
echo ""
echo "Installing Chat UI dependencies…"
pip3 install --quiet -r chatui/requirements.txt

echo "Starting Chat UI on port 5001…"
OPENAI_ENDPOINT="$OPENAI_ENDPOINT" \
OPENAI_DEPLOYMENT_NAME="$OPENAI_MODEL_NAME" \
ManagedIdentityClientId="$MANAGED_IDENTITY_CLIENT_ID" \
EXPENSE_API_BASE_URL="$APP_SERVICE_URL" \
nohup python3 chatui/app.py > chatui.log 2>&1 &
CHATUI_PID=$!
echo "Chat UI started (PID: $CHATUI_PID). Log: chatui.log"

echo ""
echo "============================================================"
echo "✓ Deployment complete (with GenAI)!"
echo "✓ Application URL:   $APP_SERVICE_URL/Index"
echo "✓ Chat UI:           http://localhost:5001"
echo "✓ Swagger API docs:  $APP_SERVICE_URL/swagger"
echo "✓ OpenAI Endpoint:   $OPENAI_ENDPOINT"
echo "============================================================"

import os

# Azure OpenAI settings (read from environment variables)
OPENAI_ENDPOINT        = os.environ.get("OPENAI_ENDPOINT", "")
OPENAI_DEPLOYMENT_NAME = os.environ.get("OPENAI_DEPLOYMENT_NAME", "gpt-4o")
MANAGED_IDENTITY_CLIENT_ID = os.environ.get("ManagedIdentityClientId", os.environ.get("AZURE_CLIENT_ID", ""))

# Expense App API base URL (defaults to localhost for development)
EXPENSE_API_BASE_URL = os.environ.get("EXPENSE_API_BASE_URL", "http://localhost:5000")

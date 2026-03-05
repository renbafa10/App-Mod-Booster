# Architecture Overview

This document describes the architecture of the Expense Management App deployed on Azure.

## Components

| Component | Azure Service | Notes |
|---|---|---|
| Web Application | Azure App Service (Standard S1) | .NET 8, User-Assigned Managed Identity |
| Database | Azure SQL Database (Basic) | Entra ID-only auth, no passwords |
| AI Chat (optional) | Azure OpenAI (GPT-4o) | swedencentral region |
| AI Search (optional) | Azure AI Search (S0) | RAG pattern for chat |

## Architecture Diagram

```mermaid
graph TD
    Browser["🌐 User Browser"]
    AppService["⚙️ App Service\n(Managed Identity)"]
    SQL["🗄️ Azure SQL Database\n(expenses)"]
    OpenAI["🤖 Azure OpenAI\n(GPT-4o)"]
    Search["🔍 Azure AI Search"]

    Browser -->|HTTPS| AppService
    AppService -->|Entra ID token auth| SQL
    AppService -->|REST API\noptional| OpenAI
    AppService -->|REST API\noptional| Search
    OpenAI <-->|RAG - retrieval\naugmented generation| Search
```

## Authentication Flow

All service-to-service communication uses **passwordless authentication** via the User-Assigned Managed Identity:

- App Service → SQL: `Authentication=Active Directory Managed Identity`
- App Service → Azure OpenAI: `Cognitive Services OpenAI User` role
- App Service → AI Search: `Search Index Data Reader` + `Search Service Contributor` roles

## Deployment Modes

| Script | GenAI | Description |
|---|---|---|
| `deploy.sh` | ❌ | Core app: App Service + SQL only |
| `deploy-with-chat.sh` | ✅ | Full stack including Azure OpenAI and AI Search |

## Infrastructure as Code

All resources are defined in Bicep under the `infra/` directory:

```
infra/
├── main.bicep           # Entry point, orchestrates all modules
├── app-service.bicep    # App Service Plan, Web App, Managed Identity
├── azure-sql.bicep      # SQL Server + expenses database
└── genai.bicep          # Azure OpenAI + AI Search (optional)
```

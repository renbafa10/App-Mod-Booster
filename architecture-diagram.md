# Architecture Diagram

## Azure Cloud-Native Expense Management System

```mermaid
graph TB
    subgraph Internet["🌐 Internet"]
        USER[👤 End User / Browser]
        CHATUSER[💬 Chat UI User]
    end

    subgraph Azure_UK_South["☁️ Azure – UK South"]
        subgraph AppService["📦 Azure App Service (S1)"]
            WEBAPP["ASP.NET Core 8\nRazor Pages + REST API\nSwagger /swagger"]
            CHATAPP["Python Flask\nChat UI\n:5001"]
        end

        subgraph Identity["🔐 Managed Identity"]
            MI["User-Assigned\nManaged Identity\nmid-expensemgmt-*"]
        end

        subgraph SQL["🗄️ Azure SQL Database"]
            SQLSVR["Azure SQL Server\nsql-expensemgmt-*\n(Entra ID Only Auth)"]
            DB["ExpenseDB\n(Basic Tier)\nStored Procedures"]
        end
    end

    subgraph Azure_Sweden_Central["☁️ Azure – Sweden Central (GenAI)"]
        subgraph OpenAI["🤖 Azure OpenAI"]
            AOAI["aoai-*\nGPT-4o deployment\nCapacity: 8"]
        end

        subgraph Search["🔍 Azure AI Search"]
            AISEARCH["search-*\nS0 SKU"]
        end
    end

    %% User → App Service
    USER      -->|"HTTPS"| WEBAPP
    CHATUSER  -->|"HTTPS :5001"| CHATAPP

    %% Chat UI → App Service APIs
    CHATAPP   -->|"HTTP REST /api/*"| WEBAPP

    %% App Service → SQL (via Managed Identity)
    WEBAPP    -->|"Stored Procedures\n(SqlClient)"| DB
    MI        -.->|"Authenticates"| SQLSVR
    MI        -.->|"Authenticates"| AOAI
    MI        -.->|"Authenticates"| AISEARCH
    WEBAPP    -.->|"Uses"| MI
    CHATAPP   -.->|"Uses"| MI

    %% App Service → GenAI
    CHATAPP   -->|"Azure OpenAI SDK"| AOAI
    WEBAPP    -->|"Search queries"| AISEARCH

    %% SQL structure
    SQLSVR    --> DB

    %% Styling
    style Azure_UK_South    fill:#e8f4fd,stroke:#0078d4,stroke-width:2px
    style Azure_Sweden_Central fill:#fff3e0,stroke:#ff9800,stroke-width:2px
    style Internet          fill:#f5f5f5,stroke:#ccc,stroke-width:1px
    style AppService        fill:#dcedc8,stroke:#558b2f,stroke-width:1px
    style Identity          fill:#fce4ec,stroke:#c62828,stroke-width:1px
    style SQL               fill:#e3f2fd,stroke:#1565c0,stroke-width:1px
    style OpenAI            fill:#fff3e0,stroke:#e65100,stroke-width:1px
    style Search            fill:#f3e5f5,stroke:#6a1b9a,stroke-width:1px
```

## Component Summary

| Component | Azure Service | SKU | Region | Purpose |
|-----------|--------------|-----|--------|---------|
| Web App | App Service | S1 | UK South | ASP.NET Core 8 Razor Pages + REST API |
| Chat UI | App Service / Local | — | UK South | Python Flask AI chat interface |
| Database | Azure SQL Database | Basic | UK South | Expense data with stored procedures |
| SQL Server | Azure SQL Server | — | UK South | Entra ID-only authentication |
| Managed Identity | User-Assigned MI | — | UK South | Passwordless auth to SQL, OpenAI, Search |
| AI Language Model | Azure OpenAI | S0 (cap 8) | Sweden Central | GPT-4o for expense assistant |
| Search | Azure AI Search | S0 | UK South | Document/data search capabilities |

## Authentication Flow

```
App Service (with User-Assigned MI)
    │
    ├── Azure SQL Database
    │   └── Active Directory Managed Identity auth
    │       └── User Id = Managed Identity Client ID
    │
    ├── Azure OpenAI (Sweden Central)
    │   └── Role: Cognitive Services OpenAI User
    │       └── Assigned to MI Principal ID
    │
    └── Azure AI Search (UK South)
        └── Role: Search Index Data Reader
            └── Assigned to MI Principal ID
```

## Deployment Flow

```
1. az group create                    → Create Resource Group
2. az deployment group create         → Deploy Bicep IaC
   ├── app-service.bicep              → App Service Plan, App Service, Managed Identity
   ├── azure-sql.bicep                → SQL Server (Entra Only), ExpenseDB
   └── genai.bicep (optional)         → Azure OpenAI, AI Search, Role Assignments
3. python3 run-sql.py                 → Import database schema
4. python3 run-sql-dbrole.py          → Grant Managed Identity DB roles
5. python3 run-sql-stored-procs.py    → Deploy stored procedures
6. az webapp deploy --src-path app.zip → Deploy .NET 8 app
7. (Optional) python3 chatui/app.py   → Start Chat UI locally
```

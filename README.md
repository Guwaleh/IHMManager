# CalmOcean IHM Manager

CalmOcean is a web application for managing **Inventory of Hazardous Materials (IHM)** on vessels, built to support compliance with the EU Ship Recycling Regulation (EU SRR) and the Hong Kong Convention (HKC).

## What it does

- Manage a fleet of vessels and their registered components
- Declare hazardous materials per component using standardized IHM Annex I & II material types, with automatic flagging of regulatory threshold violations
- Upload and attach supporting documentation (SDoC, Material Declarations) to components, stored in Azure Blob Storage
- Export the IHM as a regulatory PDF document or as Excel, with Excel round-trip import for efficient data entry
- Receive purchase orders from external ERP systems via an API-key-protected machine-to-machine endpoint (MassTransit message queue)
- Full audit log tracking all changes made to vessel records
- Role-based access control (Spectator / Manager / Admin) with company-level data separation

## Tech stack

- **Frontend:** React 19 + TypeScript + Material UI (Vite)
- **Backend:** ASP.NET Core 8 (C#) REST API
- **Database:** PostgreSQL with Entity Framework Core
- **Auth:** OpenID Connect / OAuth2 via Zitadel
- **Storage:** Azure Blob Storage for document files
- **Messaging:** MassTransit (in-memory transport)

## Project structure

```
Api/          ASP.NET Core REST API (controllers, EF Core models, services)
Api.Tests/    xUnit test suite (FluentAssertions + Moq)
IhmManager/   React frontend
docs/         Project documentation and security test reports
```

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (and the `dotnet-ef` tool: `dotnet tool install -g dotnet-ef`)
- [Node.js](https://nodejs.org/) 20+
- PostgreSQL running locally (default: port 5432)
- For document storage, either an Azure Storage account **or** [Azurite](https://learn.microsoft.com/en-us/azure/storage/common/storage-use-azurite), the local emulator (no Azure account needed): `npm install -g azurite`

## Setup

### 1. Configure secrets

Secrets are kept out of `appsettings.json` using [.NET user-secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets). From the repository root:

```bash
cd Api
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=IhmDDb;Username=postgres;Password=<password>"
dotnet user-secrets set "AzureBlob:ConnectionString" "<your-azure-storage-connection-string>"
```

**Using Azurite instead of a real Azure account:** start the emulator in a separate terminal and use the development connection string:

```bash
mkdir -p ~/.azurite
azurite --silent --location ~/.azurite --skipApiVersionCheck
```

```bash
dotnet user-secrets set "AzureBlob:ConnectionString" "UseDevelopmentStorage=true"
```

The API creates the blob container automatically on startup. (`--skipApiVersionCheck` is needed because the Azure SDK used by the API is newer than the emulator's supported API version.)

### 2. Create the database

Migrations are generated locally (the `Migrations/` folder is not committed):

```bash
cd Api
dotnet ef migrations add InitialCreate
dotnet ef database update
```

### 3. Run the backend

```bash
cd Api
dotnet run
```

The API starts on `http://localhost:5290` with Swagger UI at `/swagger`.

### 4. Run the frontend

```bash
cd IhmManager
npm install
npm run dev
```

The app is served on `http://localhost:5173`. API requests to `/api` are proxied to the backend (see `vite.config.ts`).

### 5. First login

Log in through the frontend — a local user profile is created automatically from your Zitadel identity. Create a company and you become its admin, with full access to all vessel and component features.

**Optional — system admin:** a separate global flag gates the user-administration page and company deletion. It is deliberately not assignable through the API; if you need it, grant it directly in the database (`psql -h localhost -U postgres -d IhmDDb`):

```sql
SELECT id, name, email, is_admin FROM users;   -- find your row
UPDATE users SET is_admin = true WHERE id = 1; -- use your id
```

## Demo access

Log in with the demo account:

> **Email:** demo@example.com
> or
> **Username:** Demo
> **Password:** qenmyh-rizraX-pafqu7

After logging in, create a company (you automatically become its admin), then add a vessel via the global search — try searching for **"Kiowa"** — and add components with hazardous materials. This walks you through the core features: threshold violation flagging, the compliance dashboard, document handling, and PDF/Excel export.

Note that the database is local to your machine, so anything you create stays in your own sandbox.

## Running the tests

```bash
dotnet test Api.Tests/Api.Tests.csproj
```

The suite covers role-based permissions, cross-tenant document ownership, soft-delete filtering, hazmat threshold rules, Excel import, and PDF generation.

---
By Adrian Lian, Alexander Lian, Gustav Lehmann, Kristian Eide og Stian Dolonen
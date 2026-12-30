# NexaStore

**NexaStore** is an academic online shop built for the *Introduction to Computer Communications* course at SCE. It is an ASP.NET Core MVC application that runs locally, with a relational PostgreSQL database and a server-side AI shopping assistant.

## Technology

- C# / ASP.NET Core MVC on **.NET 10**
- Entity Framework Core with **PostgreSQL (Npgsql)**
- ASP.NET Core Identity (Customer and Administrator roles)
- Razor, Bootstrap and JavaScript
- Groq API, called **only from the MVC server** over HTTP

No Docker, Aspire, paid AI subscription, or real payment gateway is required.

## Features

- Database-backed catalog with **28 seeded products in four categories**, product details, images, search, filters and sorting.
- Administrator management of products, categories, inventory, prices, discounts, customers and order statuses.
- Customer registration/login, cart management, Buy Now, order history and simulated payment success/failure.
- Server-side stock/price checks, transactional checkout, conditional stock reduction and a unique checkout identifier to help prevent duplicate purchases.
- On-site AI assistant for product recommendations, factual questions and two-product comparisons. Displayed product data is checked against the database; API errors are handled without disabling the store.

Guests can browse the catalog and use the AI assistant. Purchasing and personal order history require a Customer account; management is restricted to Administrators.

## Local setup

### Prerequisites

1. Install the **.NET 10 SDK**.
2. Install and start a **PostgreSQL** server, and create a database for NexaStore.
3. Use Visual Studio 2026 on Windows, or a compatible .NET 10 development environment.
4. For command-line EF Core migrations, install the `dotnet-ef` tool if it is not already available:

   ```powershell
   dotnet tool install --global dotnet-ef --version 10.*
   ```

### Configuration (Development)

The application reads its database connection string and optional seed administrator credentials from configuration. Keep secrets **outside the repository**. For a local setup, run these commands from the repository root, replacing placeholders with your own values:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=NexaStore;Username=<db-user>;Password=<db-password>" --project NexaStore/NexaStore.csproj
dotnet user-secrets set "Groq:ApiKey" "<your-groq-api-key>" --project NexaStore/NexaStore.csproj
```

To create a local Administrator account on startup (if one does not already exist), also configure:

```powershell
dotnet user-secrets set "AdminAccount:Email" "<admin-email>" --project NexaStore/NexaStore.csproj
dotnet user-secrets set "AdminAccount:Password" "<admin-password>" --project NexaStore/NexaStore.csproj
```

Use your own strong password; do not commit passwords, API keys or private connection strings. The AI chat requires a valid Groq key; the rest of the shop can be used without one, with an error shown when AI is unavailable.

### Initialize the database

From the repository root, after PostgreSQL is running and the connection string is configured:

```powershell
dotnet restore NexaStore/NexaStore.csproj
dotnet ef database update --project NexaStore/NexaStore.csproj --startup-project NexaStore/NexaStore.csproj
```

The application seeds the **Administrator and Customer roles** and loads categories/products from `NexaStore/Data/SeedData/` on startup. The seed is designed not to duplicate existing product names or category names. Product images are included under `NexaStore/wwwroot/images/products/`.

### Run the application

```powershell
dotnet run --project NexaStore/NexaStore.csproj --launch-profile https
```

Open **https://localhost:7117** (the port configured in `launchSettings.json`). On a new machine, the .NET development HTTPS certificate may need to be trusted with `dotnet dev-certs https --trust`.

Alternatively, open `NexaStore.slnx` in Visual Studio, select the **https** launch profile and run the project. Each teammate needs their own local PostgreSQL connection and secrets.

## Suggested demonstration

1. Browse the catalog as a guest; search, filter, sort and view an item.
2. Register or sign in as a Customer; use the cart, Buy Now and simulated checkout, then view **My Orders**.
3. Sign in as an Administrator; manage products, discounts, stock and order statuses. Verify that Customer/Admin pages enforce role permissions.
4. Ask the AI to recommend products, compare two items, and answer a stock or specification question.
5. In browser **Developer Tools → Network**, inspect the `POST /AiChat/Ask` request, HTTPS, JSON payload/response and HTTP status. The Groq API request happens on the **server**, not in the browser.
6. Demonstrate an AI failure in a controlled local environment; the catalog should remain accessible.

**Important:** Simulated payments do not collect or store real card details. The project includes database transaction, stock-guard and checkout-uniqueness logic; concurrent last-unit and duplicate-checkout behavior should be demonstrated against a safe test database if requested during the defense. Automated/mock checks alone are not evidence of a live concurrent PostgreSQL test.

## Project structure

| Path | Purpose |
| --- | --- |
| `NexaStore/Controllers/` | MVC request handling, catalog, admin, cart, checkout and AI chat |
| `NexaStore/Models/` | Domain entities and order status |
| `NexaStore/ViewModels/` | Forms and response models |
| `NexaStore/Data/` | EF Core context, migrations and seed data |
| `NexaStore/Services/` | Pricing and AI integration/validation |
| `NexaStore/Views/` | Razor pages and shared layout |
| `NexaStore/wwwroot/` | CSS, JavaScript, libraries and product images |

This is a **course project**, intended for local demonstration rather than production e-commerce deployment.

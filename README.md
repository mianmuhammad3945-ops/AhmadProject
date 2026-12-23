# PeakPrints — Mountain & Nature Wall-Art Print Store

**PeakPrints** is an online wall-art print store with a mountain and nature
silhouette theme. Customers browse framed and unframed prints by category and
size, search, filter, page through the shop, add prints to a database cart and
check out with **Cash on Delivery** (prices in PKR, delivery Rs 500, free on
orders of Rs 15,000 or more). The admin manages products, categories, orders,
customers (including blocking), reviews (including hiding) and sales reports.

Built for the ASP.NET Core MVC semester project: **ASP.NET Core MVC 10, C#,
SQL Server, EF Core 10 code-first with migrations, ASP.NET Core Identity
(Admin/Customer), Bootstrap 5, Docker + Docker Compose, GitHub Actions CI and
xUnit tests.** Azure deployment was excluded by the instructor, so there is no
Azure job anywhere in this project.

## Run it in Visual Studio (easiest)

Prerequisites: Visual Studio 2022/2026 with the **ASP.NET and web development**
workload (includes SQL Server LocalDB and .NET 10).

1. Unzip `PeakPrints.zip`.
2. Open the inner `PeakPrints` folder (the one containing `PeakPrints.sln`).
3. Double-click **`PeakPrints.sln`**.
4. Make sure the startup project is **PeakPrints** and the profile is **https**.
5. Press **F5** (or the green ▶ https button).

The browser opens at **https://localhost:7123**. On first run in Development
the app automatically applies the EF Core migrations to SQL Server LocalDB
(database `PeakPrintsDb`) and seeds 4 categories, 12 prints with real photos,
the Admin/Customer roles and the demo accounts below. No manual
`Add-Migration` / `Update-Database` step is needed for the demo; the migration
files are in `PeakPrints/Data/Migrations/`.

### Demo accounts (Development only — change before any real use)

| Role | Email | Password |
| --- | --- | --- |
| Admin | `admin@peakprints.pk` | `Admin12345` |
| Customer | `customer@peakprints.pk` | `Customer12345` |

Passwords can be overridden with environment variables `Seed__AdminPassword`
and `Seed__CustomerPassword`.

Try the full flow: login as customer → Shop → open a print → Add to cart →
Checkout → add address → Place order → login as admin → Admin → Orders →
move the order step by step (Confirmed → Processing → Shipped → Delivered).
On Delivered, the Cash on Delivery payment becomes **Paid**.

## Run it with Docker

Prerequisites: Docker Desktop running. First prove containers can start on
your machine: `docker run --rm hello-world` should print "Hello from Docker"
(if it stays blank, check `wsl -l -v` — WSL must be installed).

1. In the folder containing `PeakPrints.sln`, copy `.env.example` to `.env`
   and set a strong `SA_PASSWORD` (never commit `.env`).
2. Run: `docker compose up --build`
3. Open **http://localhost:8080**

Compose starts two services: `web` (the ASP.NET app) and `db`
(SQL Server 2022, with a health check and a named data volume). The database
has **no host port** — the web service reaches it inside the Compose network,
which avoids a 1433 clash on Windows. First run downloads large images, so
keep the machine plugged in and online and do not close the window.

## Run the tests

```powershell
dotnet test PeakPrints.sln -c Release
```

xUnit tests cover delivery pricing, stock validation, order-number format,
cancel-restores-stock-once, the no-skip order status path, product validation
and the Admin-role requirement on admin controllers.

## Project structure

| Folder | What is in it |
| --- | --- |
| `PeakPrints/Controllers/` | Home, Products (shop), Cart, Checkout, Orders, Profile, Account, Admin, AdminProducts, AdminCategories |
| `PeakPrints/Models/` | Entities: ApplicationUser, CustomerProfile, Address, Category, Product (with Size), Cart, CartItem, Order, OrderItem, Payment, Review (with IsHidden) |
| `PeakPrints/Views/` | Razor pages, Bootstrap 5 |
| `PeakPrints/Data/` | ApplicationDbContext, DbInitializer (seed), Migrations |
| `PeakPrints/Services/` | OrderPricingService (delivery fee, totals, stock check) |
| `PeakPrints.Tests/` | xUnit tests |
| `docs/ER-diagram.md` | Database diagram (Mermaid) |

## Business rules worth knowing for the viva

- Order status path cannot skip: Pending → Confirmed → Processing → Shipped →
  Delivered. Cancelling is allowed before shipping and restores stock once.
- Delivered marks the Cash on Delivery payment as Paid.
- Stock is checked at cart and again at checkout; ordering more than stock is
  rejected. Blocked customers cannot place orders.
- Category names are unique; a category with products cannot be deleted.
- Customers can review prints they ordered; the admin can hide a review.
- No card details are collected or stored; no secrets are committed.

## CI

`.github/workflows/ci.yml` runs on push/pull request to `main`: restore,
build (Release), run tests, and on push to `main` build and publish the Docker
image to GitHub Container Registry (lowercase image name, built-in
`GITHUB_TOKEN`, no extra secrets needed). There is no Azure deployment job.

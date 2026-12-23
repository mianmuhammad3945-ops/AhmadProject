# PeakPrints — Viva Notes (easy answers)

**Project:** PeakPrints is an online wall-art print store (mountain/nature
theme). Customers browse prints by category and size, search, filter, use a
cart and pay Cash on Delivery. Admin manages products, categories, orders,
customers, reviews and reports.

**Stack:** ASP.NET Core MVC 10, C#, SQL Server, EF Core 10 code-first,
Identity (Admin/Customer), Bootstrap 5, Docker + Compose, GitHub Actions CI,
xUnit tests. Azure was excluded by the instructor.

**MVC:** Model = database entities, View = Razor pages, Controller = logic.

**Database/migrations:** Code-first. Model classes first, then
`Add-Migration`, then `Update-Database`. Migration files are in
`PeakPrints/Data/Migrations/`. In Development the app also applies migrations
and seeds demo data on startup.

**Order rules:** Status cannot skip (Pending → Confirmed → Processing →
Shipped → Delivered). Delivered makes the COD payment Paid. Cancel restores
stock once. Stock is checked at cart and checkout.

**Admin extras:** Hide reviews, block customers (blocked customers cannot
order), unique category names, category with products cannot be deleted.

**Docker:** Two containers — web and SQL Server. `Dockerfile` builds the app
image, `docker-compose.yml` runs both. `docker compose up --build`, then
http://localhost:8080. Secrets come from `.env` (git-ignored).

**CI:** GitHub Actions builds, tests and publishes the Docker image to GHCR on
push to main. No Azure job.

**Demo accounts:** admin@peakprints.pk / Admin12345 ·
customer@peakprints.pk / Customer12345 (Development only).

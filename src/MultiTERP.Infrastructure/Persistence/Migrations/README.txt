Migrations are intentionally empty for the demo. The app uses EnsureCreated so it runs with zero setup.
For production, install dotnet-ef and run:
  dotnet ef migrations add InitialCreate -p src/MultiTERP.Infrastructure -s src/MultiTERP.Web

# Databases

## PostgreSQL (ex. Supabase)

Assuming that you just obtained a valid connection string connecting to the database, the first thing to ensure is that the database is properly initialized.

```shell
# ensure that `dotnet ef` exists
dotnet tool install --global dotnet-ef

# from the repo root
# don't forget to change the migration name
dotnet ef migrations add Init --project src/SmartFinances --startup-project src/SmartFinances.Web
dotnet ef database update --project src/SmartFinances --startup-project src/SmartFinances.Web 
```
# Migrations

This folder is managed by EF Core.

## Generate the initial migration

After installing the .NET 8 SDK, run from the solution root:

```
cd VSBians.API
dotnet ef migrations add InitialCreate
dotnet ef database update
```

The migration will be auto-generated from ApplicationDbContext and all
IEntityTypeConfiguration classes in Data/Configurations/.

## Notes

- Never edit generated migration files manually unless absolutely necessary.
- Always run `dotnet build` before adding a migration.
- Use `dotnet ef migrations list` to verify migration state.

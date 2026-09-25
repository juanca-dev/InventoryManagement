# Sistema de Gestión de Inventario — .NET 8 + Angular 17

## Estructura
- `backend/` — ASP.NET Core Web API (EF Core, Identity + JWT, ClosedXML, QuestPDF)
- `frontend/` — componentes standalone de Angular (routing funcional, interceptor, guards)

## Backend — pasos para correr
1. `dotnet restore` dentro de `backend/`
2. Ajusta `appsettings.json`:
   - `ConnectionStrings:DefaultConnection` a tu SQL Server
   - `Jwt:Key` por una clave secreta larga y real (no usar la de ejemplo en producción)
3. Crea la migración inicial:
   ```
   dotnet ef migrations add InitialCreate
   dotnet ef database update
   ```
4. Crea manualmente (o vía seed adicional) un usuario y asígnale el rol `Admin` u `Operator` para poder loguear, ya que el `AuthController` no incluye registro público por diseño (alta de usuarios se maneja como tarea administrativa).
5. `dotnet run` — Swagger disponible en `/swagger` en modo Development.

## Frontend — pasos para correr
1. `npm install` dentro de `frontend/`
2. Verifica `src/environments/environment.ts` → `apiUrl` apunte a tu backend (por defecto `https://localhost:7000/api`)
3. Instala Chart.js si no viene en el `package.json` generado por Angular CLI: `npm install chart.js`
4. `ng serve`

## Notas de diseño
- El stock se actualiza de forma atómica en `MovementsController.CreateMovement` usando `IDbContextTransaction`: si algún producto no tiene stock suficiente en una salida (`Exit`), se hace rollback y se retorna 400 con el detalle de los productos afectados.
- `Product.RecalculateStatus()` centraliza la lógica de "Out of stock" (stock actual <= stock mínimo) para mantenerla consistente entre altas y movimientos.
- Los reportes (`ReportsController`) están restringidos a rol `Admin`; ajusta si `Operator` también debe exportarlos.
- El interceptor Angular añade el header `Authorization` automáticamente; los guards (`authGuard`, `roleGuard`) protegen rutas por sesión y por rol.
- Falta explícitamente en este entregable: pantalla de login Angular, componente raíz de layout completo (`app.component` incluye solo la navbar) y `AppModule`/`bootstrapApplication` — indícame si quieres que los agregue también.

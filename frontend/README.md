# FrontendSkeleton

This project was generated with [Angular CLI](https://github.com/angular/angular-cli) version 17.3.17.

## Development server

Run `ng serve` for a dev server. Navigate to `http://localhost:4200/`. The application will automatically reload if you change any of the source files.

## Code scaffolding

Run `ng generate component component-name` to generate a new component. You can also use `ng generate directive|pipe|service|class|guard|interface|enum|module`.

## Build

Run `ng build` to build the project. The build artifacts will be stored in the `dist/` directory.

## Running unit tests

Run `ng test` to execute the unit tests via [Karma](https://karma-runner.github.io).

## Running end-to-end tests

Run `ng e2e` to execute the end-to-end tests via a platform of your choice. To use this command, you need to first add a package that implements end-to-end testing capabilities.

## Further help

To get more help on the Angular CLI use `ng help` or go check out the [Angular CLI Overview and Command Reference](https://angular.io/cli) page.
----
---
# Negocios Jack

Sistema de gestión para negocios que integra **punto de venta (POS)**, **control de inventario** y **administración** en una sola plataforma web.

Desarrollado con **ASP.NET Core 8** en el backend y **Angular** en el frontend.

---

## ✨ Características

- **Venta (POS):** registro rápido de ventas desde una interfaz de punto de venta.
- **Cierre de caja:** resumen diario de tickets vendidos y total recaudado.
- **Inventario:**
  - Gestión de productos y stock.
  - Movimientos de entrada y salida (con gráfico de tendencia).
  - Alertas de **stock bajo** (producto, código, cantidad actual vs. mínima).
  - Alertas de **productos por vencer** (próximos 7 días).
  - Productos destacados.
- **Ventas:**
  - Historial de ventas.
  - Gestión de clientes.
  - Pedidos personalizados.
  - Galería del catálogo.
- **Administración:**
  - Panel administrativo.
  - Gestión de empleados.
- **Autenticación y seguridad:** JWT + ASP.NET Core Identity, con roles por tipo de usuario.
- **Reportes:** exportación a Excel (ClosedXML) y generación de PDF (QuestPDF).
- **Logging:** registro de eventos y errores con Serilog.

---

## 🛠️ Tecnologías

**Backend**
- ASP.NET Core 8 (Web API)
- Entity Framework Core 8 + SQL Server
- ASP.NET Core Identity + JWT Bearer Authentication
- Swashbuckle (Swagger) para documentación de la API
- ClosedXML (exportación a Excel)
- QuestPDF (generación de PDF)
- Serilog (logging a consola y archivo)

**Frontend**
- Angular
- TypeScript

---

## 📁 Estructura del proyecto

```
InventoryManagement/
├── backend/
│   ├── Controllers/       # Endpoints de la API
│   ├── Data/               # Contexto de base de datos (EF Core)
│   ├── DTOs/                # Objetos de transferencia de datos
│   ├── Entities/            # Modelos / entidades
│   ├── Logs/                 # Logs generados por Serilog
│   ├── Middleware/          # Middlewares personalizados (manejo de excepciones, etc.)
│   ├── Migrations/          # Migraciones de EF Core
│   ├── Services/            # Lógica de negocio
│   ├── Uploads/             # Archivos subidos por los usuarios
│   ├── appsettings.json
│   ├── Program.cs
│   └── InventoryDB.Api.csproj
└── frontend/                # Aplicación Angular
```

---

## 🚀 Puesta en marcha

### Requisitos previos
- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) y npm
- [Angular CLI](https://angular.dev/tools/cli) (`npm install -g @angular/cli`)
- SQL Server (local o remoto)

### Backend

```bash
cd backend
dotnet restore
dotnet ef database update   # aplica las migraciones a la base de datos
dotnet run
```

La API quedará disponible en la URL configurada en `Program.cs` / `appsettings.json` (Swagger habilitado para explorar los endpoints).

### Frontend

```bash
cd frontend
npm install
ng serve
```

La aplicación quedará disponible en `http://localhost:4200`.

---

## ⚙️ Configuración

Antes de ejecutar el proyecto, configura en `backend/appsettings.json` (o mediante variables de entorno / *user secrets*):

- Cadena de conexión a SQL Server (`ConnectionStrings`).
- Clave secreta y parámetros de JWT (`Jwt` / `Authentication`).

> ⚠️ No subas credenciales reales al repositorio. Usa `appsettings.Development.json` (ignorado por `.gitignore`) o *User Secrets* para datos sensibles.

---

## 📸 Capturas de pantalla

> Agrega aquí imágenes del Dashboard, Cierre de caja, Inventario y Administración para mostrar la interfaz del sistema.

---

## 📄 Licencia

Este proyecto es de uso privado / educativo. Ajusta esta sección según corresponda (MIT, propietaria, etc.).
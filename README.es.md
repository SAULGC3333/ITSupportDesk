# IT Support Desk

[English](README.md)

[![CI](https://github.com/SAULGC3333/ITSupportDesk/actions/workflows/ci.yml/badge.svg)](https://github.com/SAULGC3333/ITSupportDesk/actions/workflows/ci.yml)

Sistema de tickets para un servicio de soporte técnico: **API mínima de ASP.NET Core 10** + **React 19 / TypeScript** + **SQLite (EF Core)**, con autenticación por cookie, permisos por rol, paginación en el servidor e historial de auditoría por ticket.

![Dashboard](docs/screenshots/02-dashboard.png)

## Funciones

- **Gestión de tickets**: crear, editar, cambiar estado, buscar, filtrar (estado / prioridad) y eliminar.
- **Paginación en el servidor**: la búsqueda, los filtros y los conteos se hacen en la base de datos. Los contadores del dashboard son globales y no dependen de la página ni de los filtros.
- **Historial de auditoría**: cada alta, edición, cambio de estado y eliminación guarda *quién*, *qué cambió* (valor anterior → nuevo) y *cuándo*. El historial se conserva aunque se elimine el ticket.
- **Autenticación y roles**: `Administrador` y `Técnico`. Solo el administrador puede eliminar tickets y gestionar usuarios; el servidor lo exige y la interfaz oculta lo que el rol no puede hacer.
- **Gestión de usuarios** (admin): crear y eliminar cuentas, sin poder borrar la propia ni al último administrador.
- **Interfaz cuidada**: ventanas modales (`<dialog>` nativo), avisos en pantalla, prioridades con color y diseño adaptable hasta el ancho de un móvil.

## Tecnologías

| Capa | Tecnología |
|---|---|
| API | ASP.NET Core 10 (minimal APIs), EF Core 10, SQLite |
| Autenticación | Cookie (HttpOnly, SameSite=Strict), contraseñas con PBKDF2-SHA256 |
| Frontend | React 19, TypeScript, Vite |
| Pruebas de la API | xUnit + `WebApplicationFactory` (pipeline HTTP real y un archivo SQLite real por clase de pruebas) |
| Pruebas del frontend | Vitest + Testing Library |
| CI / entrega | GitHub Actions, Dockerfile multi-etapa |

## Cómo ejecutarlo

### Opción A — Docker

```bash
docker compose up --build
```

Abre <http://localhost:8080>. En el primer arranque se crean dos cuentas con **contraseñas aleatorias que se muestran una sola vez en los logs**:

```bash
docker compose logs app
```

Pon `Seed__DemoTickets: "true"` en `docker-compose.yml` para cargar tickets de ejemplo.

### Opción B — Desarrollo local (recarga en caliente)

Requisitos: SDK de .NET 10 y Node 22+.

```bash
# terminal 1 — API en http://localhost:5251
dotnet run --project api

# terminal 2 — web en http://localhost:5173 (redirige /api a la API)
cd web
npm install
npm run dev
```

La base de datos (`itsupportdesk.db`) se crea y migra sola. Las contraseñas iniciales de `admin` y `tecnico` aparecen una sola vez en la consola de la API.

Para cargar tickets de ejemplo: `Seed__DemoTickets=true` (PowerShell: `$env:Seed__DemoTickets = "true"`).

### Opción C — Un solo proceso (como producción)

```bash
cd web && npm install && npm run build   # genera api/wwwroot
cd .. && dotnet run --project api        # la API sirve la interfaz en http://localhost:5251
```

## Roles y permisos

| Acción | Técnico | Administrador |
|---|:---:|:---:|
| Iniciar sesión, ver tickets e historial | ✅ | ✅ |
| Crear / editar tickets, cambiar estado | ✅ | ✅ |
| Eliminar tickets | ❌ (403) | ✅ |
| Listar / crear / eliminar usuarios | ❌ (403) | ✅ |

## Estructura

```
api/                      API de ASP.NET Core
  Endpoints/              Auth, Tickets, Users, Meta (un archivo por área)
  Domain/                 Entidades y roles
  Data/                   DbContext, migraciones de EF, inicialización y datos de ejemplo
  Security/               Hash de contraseñas y bloqueo de intentos
  Validation/             Reglas de validación
  Services/               Registro del historial
web/                      React + TypeScript (Vite)
tests/                    Pruebas de integración y unitarias (xUnit)
.github/workflows/        Pipeline de CI
```

## Decisiones de diseño

- **El servidor manda.** Permisos, validación, paginación y la lista de valores permitidos (`/api/meta`) viven en la API; la interfaz no duplica reglas de negocio.
- **El historial no tiene clave foránea hacia los tickets, a propósito**, para que eliminar un ticket no borre el rastro de quién lo eliminó.
- **La búsqueda trata `%` y `_` como texto** (`LIKE` escapado), así que nadie puede colar comodines.
- **El login no revela qué usuarios existen**: verifica siempre contra un hash de relleno y devuelve el mismo error para «usuario inexistente» y «contraseña incorrecta».
- **XSS:** React escapa todo el contenido; una prueba comprueba que `<img onerror=…>` en un ticket se muestra como texto.
- **Las migraciones se aplican al arrancar**, y el CI falla si el modelo cambia sin su migración.

## Pruebas

```bash
dotnet test                 # 42 pruebas de la API (auth, permisos, validación, paginación, historial, seguridad)
cd web && npm test          # 19 pruebas del frontend (componentes, cliente de la API, login)
```

## Migraciones

```bash
dotnet tool restore
dotnet dotnet-ef migrations add <Nombre> --project api --output-dir Data/Migrations
```

## Limitaciones conocidas

- **SQLite** va bien para una sola instancia; con varias instancias se pasaría a PostgreSQL o SQL Server.
- **El bloqueo de intentos de login está en memoria**: se reinicia con la aplicación y no se comparte entre instancias.
- **No hay token CSRF**: la protección se apoya en cookies `SameSite=Strict`, suficiente si todo está en el mismo sitio.
- Todavía no hay cambio de contraseña ni desactivación de cuentas.

## Capturas

| | |
|---|---|
| ![Login](docs/screenshots/01-login.png) | ![Editar ticket](docs/screenshots/03-edit-modal.png) |
| ![Historial](docs/screenshots/04-history.png) | ![Confirmar eliminación](docs/screenshots/05-confirm-delete.png) |
| ![Usuarios](docs/screenshots/06-users.png) | ![Vista de técnico (sin eliminar ni usuarios)](docs/screenshots/07-technician-view.png) |

<img src="docs/screenshots/08-mobile.png" alt="Vista móvil" width="260">

# La Celeste — App de fidelización (implementación independiente)

MVP de fidelización para panadería: registro/login, puntos, premios con canje y cupones.
Inspirado funcionalmente en Club La Celeste, **sin afiliación ni compatibilidad** con la app
original ni con su infraestructura.

- Móvil: Flutter + Dart, Material 3, Riverpod, GoRouter, Dio, flutter_secure_storage
- Backend: ASP.NET Core Web API (.NET 10), EF Core 10, SQL Server 2022, JWT, FluentValidation, Serilog
- Infra: Docker Compose (API + SQL Server), SQL Server en contenedor para desarrollo

## Estructura

```
backend/          LaCeleste.Api | Application | Domain | Infrastructure | Tests
mobile/la_celeste Flutter app (lib/core, lib/features, lib/shared)
infrastructure/   docker/ + database/{scripts,seed}
docs/             architecture.md, database.md, api.md, screenshots/
```

## Requisitos

- .NET SDK 10
- Flutter 3.x (stable) + Android Studio / Xcode
- Docker Desktop

## Estado

Scaffold de directorios. Backend, app Flutter, Docker Compose y documentación todavía no
están implementados; las secciones de ejecución se completan en la Fase 1.

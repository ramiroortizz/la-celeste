# La Celeste — Programa de fidelidad

Aplicación de fidelización para una panadería. El cliente acumula puntos por sus compras, los
canjea por premios del catálogo y recibe cupones. El backend expone una API HTTP; la app móvil
consume esa API.

El proyecto es una implementación independiente inspirada funcionalmente en un club de
fidelización. No es un producto terminado: es un MVP con foco en corrección de reglas de negocio,
idempotencia y concurrencia.

## Qué hace

Verificado contra el código:

- **Registro y login** de clientes con email y contraseña (`POST /api/auth/register`, `POST /api/auth/login`).
- **Perfil y saldo** del cliente autenticado (`GET /api/me`, `PATCH /api/me`).
- **Puntos**: acreditación y débito por parte de Staff, e historial paginado para el cliente.
- **Catálogo de premios** activos, con costo en puntos y stock.
- **Canje de premios** con clave de idempotencia: reintentar el mismo canje no descuenta dos veces.
- **Historial de canjes** propios, y para Staff la lista de canjes pendientes, la entrega y la cancelación
  (la cancelación devuelve puntos y stock).
- **Cupones**: creación, asignación a un cliente, consulta de "mis cupones" y marcado de uso.
- **Salud del servicio**: `GET /health` valida la conexión a SQL Server.

La app Flutter cubre el camino del cliente: login, home con saldo, catálogo, canje, historial y
cupones. No hay pantallas de Staff en la app.

## Stack real

| Capa | Tecnología verificada |
|------|-----------------------|
| Backend | .NET 10 (`net10.0`), ASP.NET Core Minimal APIs |
| Persistencia | EF Core 10 con proveedor SQL Server |
| Base de datos | SQL Server 2022 en contenedor Docker |
| Autenticación | JWT Bearer HS256 (`Microsoft.AspNetCore.Authentication.JwtBearer`) |
| Hash de contraseñas | PBKDF2-SHA256, 210.000 iteraciones, salt de 16 bytes, hash de 32 bytes |
| Tests | xUnit 2.9.3 (`LaCeleste.Tests`) |
| Móvil | Flutter, Dart SDK `^3.14.2`, Material 3 |
| HTTP en móvil | paquete `http` |
| Persistencia local del token | `shared_preferences` |
| Estado en móvil | `StatefulWidget` + `FutureBuilder` |

No se usan Riverpod, GoRouter, Dio, `flutter_secure_storage`, FluentValidation, Serilog ni MediatR.
No hay un servicio de API dentro de Docker Compose.

## Estructura

```
backend/
  LaCeleste.Api/             Endpoints minimal, composición (Program.cs), JWT y autorización
  LaCeleste.Application/     Casos de uso, DTOs, Result<T>, contratos de persistencia y seguridad
  LaCeleste.Domain/          Entidades y enums; reglas invariantes
  LaCeleste.Infrastructure/  EF Core: DbContext, configuraciones, repositorios, migraciones, seguridad
  LaCeleste.Tests/           xUnit: tests de dominio y de aplicación con fakes en memoria
mobile/
  la_celeste/                App Flutter (lib/core, lib/features, lib/shared)
infrastructure/
  docker/docker-compose.yml  SQL Server 2022
  database/seed/             seed.ps1 (orquestador) + seed.sql (plantilla)
docs/
  architecture.md            Capas, flujos y decisiones técnicas
  api.md                     Catálogo de endpoints y contratos
  database.md                Modelo relacional, migraciones y seed
```

## Requisitos

- Git y Docker:
  - **Windows y macOS:** Docker Desktop.
  - **Linux:** Docker Engine con el plugin `docker compose` (Compose v2).
- .NET SDK 10 y la herramienta `dotnet-ef` 10.0.15 para aplicar migraciones desde el seed.
- PowerShell:
  - **Windows:** PowerShell 5.1 o superior (viene con el sistema).
  - **Linux y macOS:** PowerShell 7 (`pwsh`), porque el seed es un script `.ps1`.
- Flutter estable compatible con el constraint de Dart de `mobile/la_celeste/pubspec.yaml` y Android
  Studio con un emulador configurado. Flutter solo hace falta para ejecutar la app móvil.

## Quickstart

Seguí estos pasos desde un clon limpio. La API y SQL Server corren por separado: Compose levanta SQL Server, el script prepara el esquema y los datos, y `dotnet run` arranca la API.

### 1. Clonar el repositorio y preparar `.env`

Windows (PowerShell):

```powershell
git clone https://github.com/ramiroortizz/la-celeste.git
Set-Location la-celeste
Copy-Item .env.example .env
```

Linux y macOS (bash/zsh):

```bash
git clone https://github.com/ramiroortizz/la-celeste.git
cd la-celeste
cp .env.example .env
```

Abrí `.env` y configurá una contraseña segura para `MSSQL_SA_PASSWORD`. Usá esa misma contraseña en `ConnectionStrings__Default` y dejá `MSSQL_PORT=1433`, salvo que ese puerto ya esté ocupado. `.env` está ignorado por Git; no lo subas al repositorio.

### 2. Instalar Entity Framework CLI

El seed usa `dotnet ef` si la base aún no tiene las seis tablas del modelo. Instalá la herramienta global una vez:

```bash
dotnet tool install --global dotnet-ef --version 10.0.15
```

Si ya tenés otra versión instalada, actualizala con `dotnet tool update --global dotnet-ef --version 10.0.15`.

En Linux y macOS, si `dotnet ef` no se encuentra después de instalarlo, agregá el directorio de
herramientas al `PATH`:

```bash
export PATH="$PATH:$HOME/.dotnet/tools"
```

### 3. Arrancar SQL Server

Desde la raíz del repositorio, el mismo comando funciona en Windows, Linux y macOS:

```bash
docker compose -f infrastructure/docker/docker-compose.yml --env-file .env up -d
docker compose -f infrastructure/docker/docker-compose.yml ps
```

Esperá a que el servicio `sqlserver` figure como `healthy` antes de continuar. Compose solo levanta
SQL Server 2022; no levanta la API.

> En Linux, si `docker` pide permisos, agregá tu usuario al grupo `docker` (`sudo usermod -aG docker
> $USER`) y volvé a iniciar sesión. En macOS y Windows alcanza con Docker Desktop corriendo.

### 4. Crear el esquema y cargar datos de demo

Windows (PowerShell):

```powershell
powershell -ExecutionPolicy Bypass -File .\infrastructure\database\seed\seed.ps1
```

Linux y macOS (`pwsh`):

```bash
pwsh -File ./infrastructure/database/seed/seed.ps1
```

El seed se puede ejecutar desde cualquier directorio: resuelve las rutas a partir de su propia
ubicación. El script:

- verifica que el contenedor exista y esté corriendo;
- aplica las migraciones EF Core si faltan tablas (se puede omitir con `-SkipMigrations`);
- genera los hashes PBKDF2 de las contraseñas de demo en runtime;
- ejecuta `seed.sql` dentro del contenedor con `sqlcmd`;
- verifica que el saldo de Beto coincida con la suma de su ledger.

Es **idempotente**: se puede correr N veces sin duplicar filas. Si la base ya tenía movimientos de
Beto, el seed reconcilia `SaldoPuntos` contra el ledger (el ledger manda).

### 5. Configurar y arrancar la API

La API no carga `.env` automáticamente. Guardá la conexión y la clave JWT en User Secrets desde la raíz del repositorio. Reemplazá `<PASSWORD_DEL_ENV>` por la contraseña que pusiste en `.env` y `<CLAVE_ALEATORIA_DE_32_CARACTERES_O_MAS>` por una clave aleatoria propia de al menos 32 caracteres. Si cambiaste `MSSQL_PORT`, actualizá también el puerto de la cadena de conexión.

Windows (PowerShell):

```powershell
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost,1433;Database=LaCeleste;User Id=sa;Password=<PASSWORD_DEL_ENV>;TrustServerCertificate=True" --project backend\LaCeleste.Api\LaCeleste.Api.csproj
dotnet user-secrets set "Jwt:Issuer" "laceleste" --project backend\LaCeleste.Api\LaCeleste.Api.csproj
dotnet user-secrets set "Jwt:Audience" "laceleste-app" --project backend\LaCeleste.Api\LaCeleste.Api.csproj
dotnet user-secrets set "Jwt:Key" "<CLAVE_ALEATORIA_DE_32_CARACTERES_O_MAS>" --project backend\LaCeleste.Api\LaCeleste.Api.csproj
```

Linux y macOS (bash/zsh):

```bash
dotnet user-secrets set "ConnectionStrings:Default" 'Server=localhost,1433;Database=LaCeleste;User Id=sa;Password=<PASSWORD_DEL_ENV>;TrustServerCertificate=True' --project backend/LaCeleste.Api/LaCeleste.Api.csproj
dotnet user-secrets set "Jwt:Issuer" "laceleste" --project backend/LaCeleste.Api/LaCeleste.Api.csproj
dotnet user-secrets set "Jwt:Audience" "laceleste-app" --project backend/LaCeleste.Api/LaCeleste.Api.csproj
dotnet user-secrets set "Jwt:Key" "<CLAVE_ALEATORIA_DE_32_CARACTERES_O_MAS>" --project backend/LaCeleste.Api/LaCeleste.Api.csproj
```

Arrancá la API (igual en los tres sistemas):

```bash
dotnet run --project backend/LaCeleste.Api/LaCeleste.Api.csproj --urls http://localhost:5080
```

En otra terminal, verificá la conexión.

Windows (PowerShell):

```powershell
Invoke-RestMethod http://localhost:5080/health
```

Linux y macOS:

```bash
curl http://localhost:5080/health
```

La respuesta correcta es `status: ok`. La API falla al arrancar si falta la conexión o la configuración JWT, o si la clave JWT tiene menos de 32 caracteres.

### Comprobaciones del backend

Desde la raíz del repositorio, compilá toda la solución y ejecutá las pruebas unitarias (el mismo
comando sirve en Windows, Linux y macOS):

```bash
dotnet build backend/LaCeleste.slnx
dotnet test backend/LaCeleste.Tests/LaCeleste.Tests.csproj
```

La suite actual ejecuta 30 pruebas unitarias de dominio y aplicación. No incluye pruebas de integración con SQL Server ni pruebas HTTP.

### 6. Ejecutar la app móvil (opcional)

Iniciá un emulador Android desde Android Studio. Desde la raíz del repositorio, restaurá paquetes y
ejecutá la app (los comandos son iguales en Windows, Linux y macOS):

```bash
cd mobile/la_celeste
flutter pub get
flutter devices
flutter run -d <ID_DEL_EMULADOR>
```

Usá el ID que muestre `flutter devices`. En el emulador Android la app se conecta a
`http://10.0.2.2:5080`, que apunta al host donde corre la API. En el simulador de iOS (macOS), web o
desktop usa `http://localhost:5080`. En un teléfono físico conectado a la misma red, pasá la IP local
de la computadora que ejecuta la API:

```bash
flutter run -d <ID_DEL_DISPOSITIVO> --dart-define=API_BASE_URL=http://<IP_DE_LA_COMPUTADORA>:5080
```

El cliente Flutter usa HTTP para desarrollo; mantené la API y el dispositivo en una red de confianza.

## Credenciales de demo

| Usuario | Contraseña | Rol | Saldo |
|---------|------------|-----|-------|
| `ana@laceleste.com` | `Secreta123` | Staff | 0 |
| `beto@laceleste.com` | `Secreta123` | Cliente | 999 |

Datos que crea el seed:

- Premios: `Descuento` (300 pts, stock 5, activo), `Alfajor` (150 pts, stock 0, activo),
  `Café` (200 pts, stock 10, inactivo; no aparece en el catálogo).
- Cupones: `BIENVENIDA` (vigente), `VENCIDO` (vencido), `USADO` (vigente).
- Asignaciones de Beto: `BIENVENIDA` disponible, `VENCIDO` vencido, `USADO` usado.
- Ledger de Beto: crédito de 500 ("Compra inicial") + crédito de 499 ("Compra") = 999.

## Guion de demo (5 pasos)

1. **Login** con `beto@laceleste.com` / `Secreta123`. El home muestra 999 puntos y el rol `Cliente`.
2. **Catálogo**: aparecen `Descuento` (300 pts, stock 5) y `Alfajor` (sin stock, botón deshabilitado).
   `Café` no aparece porque está inactivo.
3. **Canje**: canjeá `Descuento`. El saldo baja a 699 y el stock a 4. Si se repite el request con la
   misma `idempotencyKey`, la API responde 200 con `repetido: true` y no vuelve a descontar.
4. **Historial**: se ve el débito "Canje de premio: Descuento" por 300 puntos, además de los dos
   créditos del seed.
5. **Cupones**: `BIENVENIDA` está disponible; usalo y pasa a `Usado`. `VENCIDO` figura como vencido y
   `USADO` como usado.

Para mostrar el lado Staff, iniciá sesión con `ana@laceleste.com` y usá la API (no hay UI de Staff):
acreditar puntos, crear premios o cupones, listar canjes pendientes y entregarlos.

## Documentación

- [Arquitectura](docs/architecture.md): capas, flujos de request y decisiones técnicas.
- [API](docs/api.md): endpoints, contratos, errores, idempotencia y paginación.
- [Base de datos](docs/database.md): modelo relacional, enums, migraciones y seed.

## Limitaciones conocidas

Verificadas en el código actual:

- **Sin tests de integración con SQL.** Los tests usan repositorios fake en memoria y un reloj fijo.
  No se ejercitan endpoints HTTP ni el proveedor de EF Core.
- **Token en `shared_preferences`.** Se guarda en texto plano del lado de la app, no en almacenamiento
  seguro del sistema.
- **Sin refresh token.** El JWT vence (60 minutos por defecto en `JwtOptions`) y hay que volver a
  loguearse. No hay rotación ni revocación.
- **Sin UI de Staff en la app.** Las operaciones de Staff existen solo en la API.
- **HTTP local sin TLS.** La app y la API se comunican por `http://` en desarrollo.
- **El seed reconcilia el saldo de Beto contra su ledger.** Si la base ya tenía movimientos, el saldo
  se ajusta a la suma del ledger; no se borra historial.
- **Credenciales de demo públicas.** `Secreta123` es solo para desarrollo; nunca usar en producción.
- **Sin CORS configurado.** La app nativa no lo necesita; un cliente web en otro origen fallaría.
- **Sin rate limiting, bloqueo por intentos fallidos, verificación de email ni recuperación de
  contraseña.**
- **Migraciones manuales.** La API no aplica migraciones al arrancar.
- **Compose no incluye la API.** Solo se containeriza SQL Server.

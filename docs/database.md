# Base de datos

La persistencia usa SQL Server 2022 y EF Core 10. El esquema se crea con migraciones y se puebla con
un seed idempotente. Este documento describe el modelo relacional real, los tipos, los índices y las
reglas que sostienen la lógica de negocio.

Fuente de verdad: entidades en `backend/LaCeleste.Domain/Entities`, configuraciones en
`backend/LaCeleste.Infrastructure/Persistence/Configurations` y migraciones en
`backend/LaCeleste.Infrastructure/Persistence/Migrations`.

## Modelo relacional

```
+----------------+          +----------------------+          +----------------+
|    Clientes    | 1      N |  MovimientosPuntos   |          |    Premios     |
|----------------|----------|----------------------|          |----------------|
| Id (PK)        |          | Id (PK)              |          | Id (PK)        |
| Nombre         |          | ClienteId (FK)       |          | Nombre         |
| Apellido       |          | Tipo                 |          | Descripcion    |
| Email (UQ)     |          | Cantidad             |          | CostoPuntos    |
| PasswordHash   |          | Descripcion          |          | Stock          |
| FechaRegistro  |          | ReferenciaOperacion  |          | Activo         |
| Activo         |          | FechaCreacionUtc     |          | RowVersion     |
| SaldoPuntos    |          +----------------------+          +-------+--------+
| Rol            |                                                    | 1
| RowVersion     |                                                    |
+-------+--------+                                                    | N
        | 1                                                           |
        |                                                             |
        | N                     +----------------------+              |
        +---------------------->|       Canjes         |<-------------+
        |                       |----------------------|
        |                       | Id (PK)              |
        |                       | ClienteId (FK)       |
        |                       | PremioId (FK)        |
        |                       | PuntosUtilizados     |
        |                       | FechaCanjeUtc        |
        |                       | Estado               |
        |                       | IdempotencyKey       |
        |                       | RowVersion           |
        |                       +----------------------+
        |
        | N                     +----------------------+          +----------------+
        +---------------------->|    ClienteCupones    | N      1 |    Cupones     |
                                |----------------------|----------|----------------|
                                | Id (PK)              |          | Id (PK)        |
                                | ClienteId (FK)       |          | Nombre         |
                                | CuponId (FK)         |          | Descripcion    |
                                | FechaAsignacionUtc   |          | Codigo (UQ)    |
                                | FechaUsoUtc (null)   |          | FechaInicioUtc |
                                | Estado               |          | FechaVenc.Utc  |
                                | RowVersion           |          | Activo         |
                                +----------------------+          +----------------+
```

Relaciones y borrado: todas las FK usan `DeleteBehavior.Restrict`. No hay borrado en cascada: los
registros históricos (movimientos, canjes, cupones asignados) no desaparecen al borrar un cliente o
premio.

## Tablas

Los tipos corresponden a SQL Server. Todas las columnas de fecha son `datetime2` y se escriben en UTC
(EF aplica un converter `UtcDateTime`).

### `Clientes`

| Columna | Tipo | Null | Notas |
|---------|------|------|-------|
| `Id` | `uniqueidentifier` | No | PK, GUID generado en la app |
| `Nombre` | `nvarchar(100)` | No | |
| `Apellido` | `nvarchar(100)` | No | |
| `Email` | `nvarchar(320)` | No | único, minúsculas |
| `PasswordHash` | `nvarchar(500)` | No | PBKDF2-SHA256 serializado |
| `FechaRegistroUtc` | `datetime2` | No | |
| `Activo` | `bit` | No | |
| `SaldoPuntos` | `int` | No | default `0`; es caché del ledger |
| `Rol` | `int` | No | default `0` (`Cliente`) |
| `RowVersion` | `rowversion` | No | concurrencia optimista |

Índices y constraints:

- PK `Id`.
- UQ `Email`.
- `CK_Clientes_SaldoPuntos`: `[SaldoPuntos] >= 0`.

### `Premios`

| Columna | Tipo | Null | Notas |
|---------|------|------|-------|
| `Id` | `uniqueidentifier` | No | PK |
| `Nombre` | `nvarchar(150)` | No | |
| `Descripcion` | `nvarchar(500)` | No | |
| `CostoPuntos` | `int` | No | |
| `Stock` | `int` | No | |
| `Activo` | `bit` | No | |
| `RowVersion` | `rowversion` | No | concurrencia optimista |

Constraints:

- `CK_Premios_CostoPuntos`: `[CostoPuntos] > 0`.
- `CK_Premios_Stock`: `[Stock] >= 0`.

No hay índice único por nombre: se pueden crear premios con el mismo nombre (el seed usa el nombre
como clave natural solo dentro de su propio script).

### `MovimientosPuntos`

Ledger append-only de puntos.

| Columna | Tipo | Null | Notas |
|---------|------|------|-------|
| `Id` | `uniqueidentifier` | No | PK |
| `ClienteId` | `uniqueidentifier` | No | FK a `Clientes` |
| `Tipo` | `int` | No | `1 = Credito`, `2 = Debito` |
| `Cantidad` | `int` | No | siempre positiva |
| `Descripcion` | `nvarchar(200)` | No | |
| `ReferenciaOperacion` | `nvarchar(100)` | Sí | deduplicación |
| `FechaCreacionUtc` | `datetime2` | No | |

Índices y constraints:

- FK `ClienteId` → `Clientes.Id` (Restrict).
- IX `(ClienteId, FechaCreacionUtc)` para el historial.
- **UQ filtrado** `ReferenciaOperacion` con filtro `[ReferenciaOperacion] IS NOT NULL`. Permite
  muchas referencias nulas, pero ninguna repetida.
- `CK_MovimientosPuntos_Cantidad`: `[Cantidad] > 0`.

> Insertar en esta tabla requiere `SET QUOTED_IDENTIFIER ON` por el índice filtrado. El seed lo hace
> explícito y `sqlcmd` se invoca con `-I`.

### `Canjes`

| Columna | Tipo | Null | Notas |
|---------|------|------|-------|
| `Id` | `uniqueidentifier` | No | PK |
| `ClienteId` | `uniqueidentifier` | No | FK a `Clientes` |
| `PremioId` | `uniqueidentifier` | No | FK a `Premios` |
| `PuntosUtilizados` | `int` | No | costo al momento del canje |
| `FechaCanjeUtc` | `datetime2` | No | |
| `Estado` | `int` | No | `1 = Pendiente`, `2 = Entregado`, `3 = Cancelado` |
| `IdempotencyKey` | `nvarchar(100)` | No | clave del cliente |
| `RowVersion` | `rowversion` | No | concurrencia optimista |

Índices y constraints:

- FKs `ClienteId` y `PremioId` (Restrict).
- **UQ `(ClienteId, IdempotencyKey)`**: garantiza un solo canje por clave y cliente.
- IX `(ClienteId, FechaCanjeUtc)` para el historial propio.
- IX `(Estado, FechaCanjeUtc)` para la lista de pendientes.
- `CK_Canjes_PuntosUtilizados`: `[PuntosUtilizados] > 0`.

### `Cupones`

Catálogo de cupones.

| Columna | Tipo | Null | Notas |
|---------|------|------|-------|
| `Id` | `uniqueidentifier` | No | PK |
| `Nombre` | `nvarchar(150)` | No | |
| `Descripcion` | `nvarchar(500)` | No | |
| `Codigo` | `nvarchar(50)` | No | único, mayúsculas |
| `FechaInicioUtc` | `datetime2` | No | |
| `FechaVencimientoUtc` | `datetime2` | No | |
| `Activo` | `bit` | No | |

Constraints:

- UQ `Codigo`.
- `CK_Cupones_Fechas`: `[FechaVencimientoUtc] > [FechaInicioUtc]`.

### `ClienteCupones`

Asignación de un cupón a un cliente.

| Columna | Tipo | Null | Notas |
|---------|------|------|-------|
| `Id` | `uniqueidentifier` | No | PK |
| `ClienteId` | `uniqueidentifier` | No | FK a `Clientes` |
| `CuponId` | `uniqueidentifier` | No | FK a `Cupones` |
| `FechaAsignacionUtc` | `datetime2` | No | |
| `FechaUsoUtc` | `datetime2` | Sí | se setea al usar |
| `Estado` | `int` | No | `1 = Disponible`, `2 = Usado`, `3 = Vencido` |
| `RowVersion` | `rowversion` | No | concurrencia optimista |

Índices:

- FKs `ClienteId` y `CuponId` (Restrict).
- **UQ `(ClienteId, CuponId)`**: un cliente no recibe dos veces el mismo cupón.
- IX `(ClienteId, Estado)`.

## Enums

Se guardan como `int`. Los valores son parte del contrato con la base:

| Enum | Valores |
|------|---------|
| `RolCliente` | `Cliente = 0`, `Staff = 1` |
| `TipoMovimiento` | `Credito = 1`, `Debito = 2` |
| `EstadoCanje` | `Pendiente = 1`, `Entregado = 2`, `Cancelado = 3` |
| `EstadoCuponCliente` | `Disponible = 1`, `Usado = 2`, `Vencido = 3` |

## Invariantes

Reglas que el modelo y la lógica mantienen:

- `SaldoPuntos >= 0` (CHECK) y un débito exige saldo suficiente antes de restar.
- `Cantidad > 0` en movimientos; `CostoPuntos > 0` y `Stock >= 0` en premios.
- **Ledger consistente:** `Clientes.SaldoPuntos` debe ser igual a
  `SUM(Credito.Cantidad) - SUM(Debito.Cantidad)` de sus movimientos. El saldo es una caché; el ledger
  es la fuente de verdad.
- **Idempotencia:** un `(ClienteId, IdempotencyKey)` produce un único canje.
- **Una sola asignación** por `(ClienteId, CuponId)`.
- **Transiciones de canje:** `Pendiente → Entregado` y `Pendiente → Cancelado`. Un entregado no se
  cancela y un cancelado no se entrega.
- **Transiciones de cupón asignado:** `Disponible → Usado` o `Disponible → Vencido`. Un cupón usado
  no vuelve a disponible.
- **Referencia de operación única** cuando no es nula.

## Concurrencia

`Clientes`, `Premios`, `Canjes` y `ClienteCupones` tienen `RowVersion` (`rowversion`). EF lo usa como
token de concurrencia optimista: si dos transacciones modifican la misma fila, la segunda recibe un
conflicto. Los servicios reintentan hasta 3 veces (canjes y puntos) o devuelven
`conflicto_concurrencia` si el choque persiste.

`MovimientosPuntos` y `Cupones` no tienen `rowversion`; su protección viene de la unicidad
(referencia de operación y código) y de las transiciones de estado de las asignaciones.

## Migraciones

Hay cinco migraciones, en orden:

| Migración | Qué agrega |
|-----------|------------|
| `20261207200029_InitialCreate` | Tablas `Clientes`, `Cupones`, `Premios`, `MovimientosPuntos`, `Canjes`, `ClienteCupones`, con claves, índices y `CHECK` base. `Clientes` y `Premios` ya tienen `RowVersion`. |
| `20261207223156_AddRolCliente` | Columna `Clientes.Rol` (`int`, default 0). |
| `20261207235210_AddConcurrenciaPremios` | `Premios.RowVersion`. |
| `20261208002302_AddConcurrenciaCanjes` | `Canjes.RowVersion` e índices `(ClienteId, FechaCanjeUtc)` y `(Estado, FechaCanjeUtc)`. |
| `20261208010705_AddConcurrenciaCupones` | `ClienteCupones.RowVersion`. |

Aplicarlas:

```powershell
# Opción A: por CLI, apuntando a la base del .env
dotnet ef database update `
  --project backend\LaCeleste.Infrastructure\LaCeleste.Infrastructure.csproj `
  --startup-project backend\LaCeleste.Api\LaCeleste.Api.csproj `
  --connection "Server=localhost,1433;Database=LaCeleste;User Id=sa;Password=<PASSWORD>;TrustServerCertificate=True"
```

```powershell
# Opción B: dejar que el seed las aplique si faltan tablas
powershell -ExecutionPolicy Bypass -File .\infrastructure\database\seed\seed.ps1
```

En Linux y macOS, reemplazá la Opción B por `pwsh -File ./infrastructure/database/seed/seed.ps1` y
usá separadores `/` en las rutas.

La API **no** aplica migraciones al arrancar. En un clon limpio, las aplica el seed o el comando
anterior.

## Seed de demo

Archivos:

- `infrastructure/database/seed/seed.ps1`: orquestador.
- `infrastructure/database/seed/seed.sql`: plantilla de datos con placeholders de hash.

Qué hace `seed.ps1`:

1. Verifica que Docker responda y que el contenedor `laceleste-sqlserver` esté corriendo. No lo
   levanta.
2. Lee `.env` de la raíz del repo (`MSSQL_SA_PASSWORD`, `MSSQL_PORT`,
   `ConnectionStrings__Default`). Si no se pasa `-Database`, deriva el nombre de la base de la cadena
   de conexión.
3. Cuenta las seis tablas del modelo; si faltan y no se usa `-SkipMigrations`, ejecuta
   `dotnet ef database update` contra `localhost,<puerto>`.
4. Genera los hashes PBKDF2-SHA256 de las contraseñas demo en runtime, con salt aleatorio distinto
   por usuario. No hay hashes hardcodeados.
5. Inyecta los hashes en `seed.sql`, lo copia al contenedor y lo ejecuta con `sqlcmd` (`-C`, `-b`,
   `-I`, UTF-8).
6. Verifica el invariante `SaldoPuntos == SUM(ledger)` para Beto.

Parámetros:

| Parámetro | Default | Uso |
|-----------|---------|-----|
| `-ContainerName` | `laceleste-sqlserver` | Nombre del contenedor |
| `-Database` | derivado de `ConnectionStrings__Default` | Base destino |
| `-SkipMigrations` | apagado | No intentar migraciones |

Es idempotente: usa `IF NOT EXISTS` por clave natural (email, nombre de premio, código de cupón,
`(cliente, cupón)` y referencia de movimiento), dentro de una transacción con `XACT_ABORT`. Se puede
correr N veces sin duplicar filas ni borrar datos existentes.

Datos que crea:

- Usuarios: `ana@laceleste.com` (Staff, activa, saldo 0) y `beto@laceleste.com` (Cliente, activo,
  saldo 999); ambos con contraseña `Secreta123`.
- Premios: `Descuento` (300 pts, stock 5, activo), `Alfajor` (150 pts, stock 0, activo), `Café`
  (200 pts, stock 10, inactivo).
- Cupones: `BIENVENIDA` (vigente), `VENCIDO` (vencido), `USADO` (vigente).
- Asignaciones de Beto: `BIENVENIDA` disponible, `VENCIDO` vencido, `USADO` usado.
- Ledger de Beto: crédito 500 (`seed:beto:compra-inicial`) + crédito 499 (`seed:beto:compra-499`) =
  999.

Resetear una base de demo (destructivo, solo desarrollo):

```powershell
# Borrar la base y volver a correr el seed: recrea esquema y datos desde cero
docker exec laceleste-sqlserver /opt/mssql-tools18/bin/sqlcmd `
  -S localhost -U sa -P <PASSWORD> -C `
  -Q "IF DB_ID('LaCeleste') IS NOT NULL DROP DATABASE LaCeleste;"

powershell -ExecutionPolicy Bypass -File .\infrastructure\database\seed\seed.ps1
```

En Linux y macOS, el último comando es `pwsh -File ./infrastructure/database/seed/seed.ps1`.

Si la base ya tenía movimientos de Beto, el seed **no borra historial**: reconcilia
`Clientes.SaldoPuntos` con la suma del ledger existente. Para una demo que muestre exactamente 999,
partir de una base vacía (drop + seed).

## Conexión

Variables relevantes del `.env` (nunca commitear valores reales):

| Variable | Uso |
|----------|-----|
| `MSSQL_SA_PASSWORD` | password del usuario `sa` |
| `MSSQL_PORT` | puerto publicado por Compose (default 1433) |
| `ConnectionStrings__Default` | cadena usada por el seed; dentro de Compose el host es `sqlserver` |
| `JWT__Issuer`, `JWT__Audience`, `JWT__Key`, `JWT__ExpirationMinutes` | configuración JWT (solo para el host de diseño de EF; la API usa User Secrets) |

Cadena de ejemplo con placeholders:

```
Server=localhost,1433;Database=LaCeleste;User Id=sa;Password=CAMBIAR_ESTA_PASSWORD;TrustServerCertificate=True
```

Dos contextos distintos:

- **Dentro de Docker/Compose:** `Server=sqlserver,1433`, porque resuelve por nombre de servicio.
- **Desde el host (API y `dotnet ef`):** `Server=localhost,<MSSQL_PORT>`.

La API no lee `.env`. Toma `ConnectionStrings:Default` y `Jwt:*` de User Secrets o variables de
entorno (`ConnectionStrings__Default`, `Jwt__Key`, etc.).

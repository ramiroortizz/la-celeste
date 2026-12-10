# Arquitectura

## Contexto y alcance

La Celeste es un MVP de fidelización para una panadería. El alcance implementado cubre:

- identidad de clientes con email/contraseña y JWT;
- acumulación y consumo de puntos;
- catálogo de premios con stock y canje idempotente;
- cupones asignados a clientes con ciclo de vida;
- operaciones de Staff (acreditar/debitar puntos, gestionar premios y cupones, entregar/cancelar canjes).

Quedan fuera del alcance actual: pagos, integración con un punto de venta, notificaciones,
recuperación de contraseña, multi-sucursal, auditoría de accesos y una UI de Staff.

## Diagrama de componentes

```
+-------------------+        HTTP/JSON         +----------------------+
|  App Flutter      |  --------------------->  |  LaCeleste.Api       |
|  (Android/Web)    |  Bearer JWT              |  Minimal APIs        |
|                   |  <---------------------  |  JWT + autorización  |
+---------+---------+                          +----------+-----------+
          |                                               |
          | shared_preferences                            | llamadas a servicios
          | (token)                                       v
          |                                    +----------------------+
          |                                    | LaCeleste.Application|
          |                                    | casos de uso + DTOs  |
          |                                    +----------+-----------+
          |                                               |
          |                                               | contratos
          |                                               v
          |                                    +----------------------+
          |                                    | LaCeleste.Domain     |
          |                                    | entidades + enums    |
          |                                    +----------+-----------+
          |                                               ^
          |                                               | implementa contratos
          |                                    +----------+-----------+
          +----------------------------------->|LaCeleste.Infrastructure|
                                               | EF Core + seguridad    |
                                               +----------+-----------+
                                                          |
                                                          v
                                               +----------------------+
                                               | SQL Server 2022      |
                                               | (contenedor Docker)  |
                                               +----------------------+
```

La app móvil no conoce EF Core ni la base: solo habla HTTP contra la API.

## Capas y regla de dependencias

```
Api  --->  Application  --->  Domain
 |                               ^
 +-------->  Infrastructure -----+
             (implementa contratos de Application)
```

Regla: **Api → Application → Domain**. Infrastructure depende de Application y Domain para
implementar sus contratos; Domain no depende de nadie. La Api referencia Infrastructure únicamente
para componer el grafo de dependencias en `Program.cs`.

| Proyecto | Responsabilidad | Archivos representativos |
|----------|-----------------|--------------------------|
| `LaCeleste.Domain` | Entidades con estado y transiciones válidas; enums. Sin dependencias externas. | `Entities/Cliente.cs`, `Entities/Canje.cs`, `Entities/ClienteCupon.cs`, `Enums/EstadoCanje.cs` |
| `LaCeleste.Application` | Casos de uso, validación de entrada, DTOs por caso de uso, `Result<T>`, contratos de persistencia y seguridad. | `Auth/AuthService.cs`, `Canjes/CanjesService.cs`, `Common/Result.cs`, `Abstractions/Persistence/ICanjeRepository.cs` |
| `LaCeleste.Infrastructure` | EF Core: `DbContext`, configuraciones, repositorios, migraciones; JWT y PBKDF2. | `Persistence/LaCelesteDbContext.cs`, `Persistence/Repositories/EfCanjeRepository.cs`, `Security/JwtTokenGenerator.cs` |
| `LaCeleste.Api` | Endpoints minimal, autenticación/autorización, mapeo de `Result<T>` a HTTP, composición DI. | `Program.cs`, `Endpoints/CanjesEndpoints.cs`, `Endpoints/ClaimsPrincipalExtensions.cs` |

Detalle de la dirección de dependencias en `backend\LaCeleste.Api\LaCeleste.Api.csproj`: referencia a
Infrastructure, Domain y Application. `LaCeleste.Tests` referencia solo Domain y Application: por eso
no puede tocar SQL ni la capa HTTP.

## Flujo de un request

### Login

```
Flutter                Api                       Application              Infrastructure
  |  POST /api/auth/login  |                            |                        |
  |----------------------->| AuthEndpoints              |                        |
  |                        |--------------------------->| AuthService.LoginAsync |
  |                        |                            | normaliza email        |
  |                        |                            |----------------------->| ClienteRepository
  |                        |                            |<-----------------------| (por email)
  |                        |                            | Pbkdf2.Verify          |
  |                        |                            | JwtTokenGenerator      |
  |                        |<---------------------------| LoginResponse          |
  |<-----------------------| 200 + accessToken          |                        |
  | guarda token en shared_preferences                  |                        |
```

Pasos exactos:

1. `AuthEndpoints` recibe `LoginRequest`.
2. `AuthService.LoginAsync` valida que email y password no estén vacíos.
3. Normaliza el email (`Trim().ToLowerInvariant()`) y busca el cliente.
4. Verifica el hash con `Pbkdf2PasswordHasher.Verify` (comparación de tiempo fijo).
5. Si el cliente no existe o la contraseña no coincide → `credenciales_invalidas` (401).
6. Si `Activo == false` → `cuenta_inactiva` (403).
7. `JwtTokenGenerator.Generar` emite un JWT con claims `sub`, `email`, `jti`, `nombre`, `apellido`
   y `rol`.
8. La API responde `200` con `LoginResponse`. Flutter guarda `accessToken` en `shared_preferences`.

### Canje idempotente

```
Flutter                          Api                         Application
  | genera idempotencyKey (UUID v4) |                              |
  | POST /api/canjes                |                              |
  | { premioId, idempotencyKey }    |                              |
  |-------------------------------->| identidad desde claim sub    |
  |                                 |----------------------------->| CanjesService.CanjearAsync
  |                                 |                              | 1. valida request
  |                                 |                              | 2. busca canje por (cliente, key)
  |                                 |                              |    -> si existe: repetido = true
  |                                 |                              | 3. loop max 3 intentos:
  |                                 |                              |    carga cliente y premio
  |                                 |                              |    valida activo/stock/saldo
  |                                 |                              |    crea Canje (Pendiente)
  |                                 |                              |    descuenta stock y saldo
  |                                 |                              |    agrega movimiento de debito
  |                                 |                              |    SaveChanges (1 transaccion)
  |                                 |<-----------------------------| CanjearResponse
  |<--------------------------------| 201 (nuevo) / 200 (repetido)
```

Puntos clave:

- La identidad del cliente sale del claim `sub`, no del body.
- La clave de idempotencia es obligatoria y tiene máximo 100 caracteres.
- El débito del ledger usa la referencia `canje:{canjeId}`; el índice único filtrado de
  `MovimientosPuntos.ReferenciaOperacion` impide duplicados.
- Si el índice único `(ClienteId, IdempotencyKey)` se viola por una carrera, el servicio descarta
  cambios, vuelve a buscar el canje existente y responde `200` con `repetido: true`.
- Si hay conflicto de concurrencia (`rowversion`), reintenta hasta 3 veces; si persiste, responde
  `409 conflicto_concurrencia`.
- Stock, saldo y movimiento se guardan en el mismo `SaveChangesAsync`, dentro de una transacción.

### Historial de puntos

1. `GET /api/puntos/historial?pagina=1&tamano=20`.
2. La API obtiene el `clienteId` del claim `sub`.
3. `PuntosService.HistorialAsync` valida `pagina >= 1` y `1 <= tamano <= 100`.
4. Cuenta el total y lista con `Skip((pagina - 1) * tamano).Take(tamano)`.
5. Orden: `FechaCreacionUtc DESC`, luego `Id DESC` como desempate.
6. Responde `HistorialResponse { pagina, tamano, total, items }`.

### Cupones

**Listar mis cupones**: `GET /api/cupones/mios`.

1. Identidad desde `sub`.
2. Se listan las asignaciones del cliente con join al cupón.
3. Al mapear, si la asignación está `Disponible` pero el cupón está inactivo o vencido, se muestra
   como `Vencido` sin escribir en la base.

**Usar un cupón**: `PATCH /api/cupones/mios/{clienteCuponId}/usar`.

1. Se busca la asignación por `Id` **y** `ClienteId` (evita usar cupones de otro cliente).
2. Si no existe → 404. Si el estado no es `Disponible` → 409 `cupon_no_disponible`.
3. Se carga el cupón y se evalúa vigencia con el reloj del servidor.
4. Si venció: se marca `Vencido`, se guarda y se responde 409 `cupon_vencido`.
5. Si está vigente: se marca `Usado` con `FechaUsoUtc`, se guarda y se responde 200.
6. Un conflicto de `rowversion` devuelve 409 `conflicto_concurrencia`.

## Decisiones técnicas

| Decisión | Contexto | Consecuencia | Alternativa descartada |
|----------|----------|--------------|------------------------|
| Clean Architecture en 4 proyectos | Se necesita aislar reglas de negocio de HTTP y de EF Core | Dominio y aplicación testeables sin SQL; más proyectos y mapeos | Proyecto único con controladores y EF acoplados |
| Minimal APIs con grupos de endpoints | Superficie chica, muchos endpoints comparten prefijo y autorización | Menos ceremonia; el mapeo de errores queda explícito en cada endpoint | MVC con controladores |
| DTOs por caso de uso | Los contratos HTTP no deben exponer entidades ni `PasswordHash` | Cambios de contrato sin tocar el dominio; más tipos | Devolver entidades directamente |
| Patrón `Result<T>` con `ErrorCode` | Los errores esperados (saldo, stock, duplicados) son parte del flujo | Sin excepciones para el camino feliz; la Api mapea códigos a HTTP | Excepciones de negocio y un middleware |
| ProblemDetails (RFC 7807) y mapeo 400/401/403/404/409 | El cliente necesita errores distinguibles | Contrato de error estándar; los códigos de negocio viajan en `title`/`detail` | Respuestas con strings sueltos |
| JWT stateless con claim `rol` y política `Staff` | No hay sesiones en servidor | Escala horizontal simple; no hay revocación inmediata | Sesiones con estado o cookies |
| PBKDF2 210k SHA256, salt 16 bytes | Evitar guardar contraseñas en claro con un esquema estándar de .NET | Hash lento ante fuerza bruta; el seed replica el mismo formato | bcrypt/Argon2 (no incluidos) |
| GUID como PK | IDs no adivinables y generables en la aplicación | Inserción no secuencial: fragmentación de índice clustered | `int identity` o GUID secuencial |
| Ledger append-only + saldo materializado | Se necesita historial y consulta rápida del saldo | `MovimientosPuntos` es la fuente de verdad; `Clientes.SaldoPuntos` es caché | Calcular el saldo con `SUM` en cada request |
| Idempotencia con índice único `(ClienteId, IdempotencyKey)` y replay 200 | Un reintento de red no debe cobrar dos veces | Replay determinista; el cliente distingue con `repetido` | Clave en memoria o en Redis |
| Concurrencia optimista con `rowversion` y reintento máximo 3 | Varios clientes pueden canjear el mismo premio | Sin locks pesimistas; conflictos reales devuelven 409 | `UPDLOCK`/transacciones serializables |
| Paginación offset con tamaño máximo 100 | Volumen bajo y UI simple | Fácil de implementar; puede desplazarse si hay inserciones concurrentes | Cursor/keyset pagination |
| Flutter sin state management pesado y un `ApiClient` único | App chica, un solo flujo de sesión | Menos dependencias; estado local con `setState` y `FutureBuilder` | Riverpod/Bloc/Provider |
| Token en `shared_preferences` | Simplicidad de desarrollo | Persistencia entre arranques; no es almacenamiento seguro | `flutter_secure_storage` |

## Estrategia de testing

`backend\LaCeleste.Tests` contiene 29 métodos de test (30 casos con los `InlineData` del theory de
`ClienteTests`), organizados en:

- **Dominio (14 métodos, 15 casos)**: transiciones de `Canje` (entregar, cancelar), `ClienteCupon`
  (usar, vencer), reglas de saldo de `Cliente`, vigencia de `Cupon` y stock de `Premio`.
- **Aplicación (15 métodos)**: `CanjesService` (éxito, idempotencia, sin stock, saldo insuficiente,
  premio inactivo, reintento por conflicto, tres conflictos, duplicado), `PuntosService` (acreditar,
  debitar, validación y orden del historial) y `CuponesService` (usar vencido, usar vigente).

Infraestructura de test:

- `Escenario` arma servicios con repositorios fake en memoria (`PersistenciaEnMemoria`).
- `RelojFijo` congela el tiempo en `2026-12-09T12:00:00Z`.
- `UnitOfWorkFalso` permite simular conflictos de concurrencia y violaciones de unicidad.
- Los repositorios fake clonan entidades para que un test no mute el estado "persistido" por
  accidente.

Lo que **no** cubre:

- integración real con SQL Server (índices, `rowversion`, transacciones, `CHECK`);
- endpoints HTTP, serialización JSON, autenticación y autorización;
- Flutter más allá de un widget test que verifica que se muestra el login sin sesión.

## Riesgos y próximos pasos

Riesgos actuales:

- La idempotencia y la concurrencia están probadas con fakes; el comportamiento real depende de los
  índices y del `rowversion` de SQL Server.
- El JWT no se puede revocar antes de su vencimiento.
- El token se guarda en `shared_preferences`, legible en un dispositivo comprometido.
- La paginación offset puede duplicar u omitir ítems si se insertan movimientos mientras se navega.
- El seed usa credenciales de demo conocidas y escribe en la base que apunte `ConnectionStrings__Default`.

Próximos pasos razonables (no implementados):

1. Tests de integración con SQL Server en contenedor (Testcontainers o similar).
2. Refresh token con rotación y revocación.
3. Almacenamiento seguro del token en móvil.
4. UI de Staff o una herramienta administrativa.
5. Paginación por cursor para el historial.
6. CORS explícito si se agrega un cliente web.

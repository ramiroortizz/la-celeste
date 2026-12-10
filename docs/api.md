# API

API HTTP de La Celeste. Está implementada con ASP.NET Core Minimal APIs y expone el backend que
consume la app Flutter. Este documento describe el contrato real: rutas, autenticación, cuerpos de
request/response, códigos de estado y errores.

La fuente de verdad es el código en `backend/LaCeleste.Api/Endpoints` y los DTOs en
`backend/LaCeleste.Application/**/Dtos`. En `Development` también se publica el documento OpenAPI en
`GET /openapi/v1.json` (no hay Swagger UI).

## Convenciones

- **Base URL de desarrollo:** `http://localhost:5080`. El emulador Android usa
  `http://10.0.2.2:5080`, que apunta al host.
- **Formato:** JSON con nombres en `camelCase` (por ejemplo `accessToken`, `saldoPuntos`,
  `fechaCanjeUtc`). Los `Content-Type` son `application/json` y, en errores, `application/problem+json`.
- **Fechas:** siempre en UTC con sufijo `Z` o `Kind = Utc`. Los campos se llaman `...Utc`.
- **Identidad:** los endpoints de cliente toman el `clienteId` del claim `sub` del JWT, nunca de un
  campo del body. Un cliente no puede operar sobre otro.
- **Dinero/puntos:** enteros. `CostoPuntos` y `Cantidad` son positivos; `SaldoPuntos` nunca negativo.

## Autenticación

`POST /api/auth/login` devuelve un JWT Bearer firmado con HS256. El token se envía en cada request
protegido:

```http
Authorization: Bearer <accessToken>
```

Configuración (`JwtOptions`):

| Parámetro | Valor por defecto | Nota |
|-----------|-------------------|------|
| Algoritmo | HS256 | `HmacSha256` |
| Expiración | 60 minutos | `Jwt:ExpirationMinutes` |
| Issuer / Audience | `Jwt:Issuer` / `Jwt:Audience` | Se validan |
| Clock skew | 30 segundos | Tolerancia de reloj |
| Claim de rol | `rol` | `Cliente` o `Staff` |

Claims emitidos: `sub` (id del cliente), `email`, `jti`, `nombre`, `apellido` y `rol`. La política de
autorización `Staff` exige el claim `rol = Staff`. `MapInboundClaims` está desactivado, por eso el
código lee `sub` directamente.

- **Sin token, token inválido o vencido:** `401 Unauthorized` (respuesta vacía del middleware JWT).
- **Token válido sin el rol requerido:** `403 Forbidden` (respuesta vacía).

La app guarda el token en `shared_preferences` y no hay refresh token: al vencer, hay que loguearse
de nuevo.

## Errores

Los errores de negocio esperados usan `ProblemDetails` (RFC 7807) con `type`, `title`, `status` y,
cuando aporta, `detail`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Sin stock",
  "detail": "No queda stock de ese premio.",
  "status": 409
}
```

Los errores de validación usan `ValidationProblem` (400) con un diccionario `errors` de campo a
lista de mensajes:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "cantidad": ["La cantidad debe ser mayor a cero."]
  }
}
```

Notas:

- Los `title` de validación y algunos `type` los genera ASP.NET Core en inglés; los `title`/`detail`
  de negocio están en español.
- No hay middleware global de excepciones: una excepción no controlada devuelve `500` sin el formato
  `ProblemDetails`. La API valida las reglas esperadas y devuelve `Result` en vez de lanzar.

### Códigos de estado usados

| Código | Uso |
|--------|-----|
| 200 | Operación exitosa; también replay idempotente de un canje |
| 201 | Recurso creado (registro, premio, cupón, asignación, canje nuevo) |
| 400 | Validación de entrada |
| 401 | Credenciales inválidas o falta/venció el token |
| 403 | Cuenta inactiva o rol insuficiente |
| 404 | Recurso no encontrado |
| 409 | Conflicto de negocio: stock, saldo, duplicado, estado o concurrencia |
| 503 | `/health` sin conexión a SQL |

## Endpoints

### Resumen

| Método | Ruta | Auth | Rol |
|--------|------|------|-----|
| POST | `/api/auth/register` | No | — |
| POST | `/api/auth/login` | No | — |
| GET | `/api/me` | Sí | Cliente o Staff |
| PATCH | `/api/me` | Sí | Cliente o Staff |
| POST | `/api/puntos/acreditar` | Sí | Staff |
| POST | `/api/puntos/debitar` | Sí | Staff |
| GET | `/api/puntos/historial` | Sí | Cliente o Staff |
| GET | `/api/premios` | Sí | Cliente o Staff |
| POST | `/api/premios` | Sí | Staff |
| PATCH | `/api/premios/{premioId}/stock` | Sí | Staff |
| PATCH | `/api/premios/{premioId}/estado` | Sí | Staff |
| POST | `/api/canjes` | Sí | Cliente o Staff |
| GET | `/api/canjes` | Sí | Cliente o Staff |
| GET | `/api/canjes/pendientes` | Sí | Staff |
| PATCH | `/api/canjes/{canjeId}/entregar` | Sí | Staff |
| PATCH | `/api/canjes/{canjeId}/cancelar` | Sí | Staff |
| POST | `/api/cupones` | Sí | Staff |
| GET | `/api/cupones` | Sí | Staff |
| POST | `/api/cupones/{cuponId}/asignar` | Sí | Staff |
| GET | `/api/cupones/mios` | Sí | Cliente o Staff |
| PATCH | `/api/cupones/mios/{clienteCuponId}/usar` | Sí | Cliente o Staff |
| GET | `/health` | No | — |

---

### Autenticación

#### POST `/api/auth/register`

Registra un cliente nuevo con rol `Cliente`, activo y saldo 0. Público.

Request:

```json
{
  "nombre": "Ana",
  "apellido": "Gómez",
  "email": "ana@example.com",
  "password": "Secreta123"
}
```

Validaciones: `nombre` y `apellido` obligatorios (máx. 100); `email` obligatorio, formato válido y
máx. 320; `password` entre 8 y 128 caracteres. El email se normaliza a minúsculas y es único.

Response `201`:

```json
{
  "clienteId": "0f8fad5b-d9cb-469f-a165-70867728950e",
  "email": "ana@example.com"
}
```

Errores: `400` de validación; un email ya registrado devuelve `400` con
`errors.email = ["Ya existe una cuenta registrada con ese correo."]`.

#### POST `/api/auth/login`

Autentica y emite el token. Público.

Request:

```json
{
  "email": "beto@laceleste.com",
  "password": "Secreta123"
}
```

Response `200`:

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "expiraUtc": "2026-12-09T18:00:00Z",
  "clienteId": "6b1a4c1e-3f2d-4c8a-9c1b-2a7d5e6f8a90",
  "nombre": "Beto",
  "apellido": "Rodríguez",
  "email": "beto@laceleste.com",
  "saldoPuntos": 999,
  "rol": "Cliente"
}
```

Errores: `400` si falta email o password; `401` con `title: "Credenciales inválidas"` si el email no
existe o la contraseña no coincide; `403` si la cuenta está inactiva.

---

### Perfil

#### GET `/api/me`

Devuelve el perfil del cliente autenticado.

Response `200`:

```json
{
  "id": "6b1a4c1e-3f2d-4c8a-9c1b-2a7d5e6f8a90",
  "nombre": "Beto",
  "apellido": "Rodríguez",
  "email": "beto@laceleste.com",
  "saldoPuntos": 699,
  "rol": "Cliente",
  "activo": true,
  "fechaRegistroUtc": "2026-11-14T10:00:00Z"
}
```

Errores: `401` si falta el token; `404` si el cliente del claim no existe.

#### PATCH `/api/me`

Actualiza nombre y apellido del cliente autenticado.

Request:

```json
{
  "nombre": "Beto",
  "apellido": "Rodríguez"
}
```

Response `200`: el mismo `PerfilResponse`.

Errores: `400` de validación (obligatorios, máx. 100); `404`; `409` por conflicto de concurrencia.

---

### Puntos

Los endpoints de acreditación y débito son de Staff y operan sobre el `clienteId` del body.

#### POST `/api/puntos/acreditar`

Request:

```json
{
  "clienteId": "6b1a4c1e-3f2d-4c8a-9c1b-2a7d5e6f8a90",
  "cantidad": 100,
  "descripcion": "Compra en mostrador",
  "referenciaOperacion": "venta-2026-0042"
}
```

`referenciaOperacion` es opcional; si se envía, es única (índice filtrado) y sirve para deduplicar.

Response `200`:

```json
{
  "saldoPuntos": 1099,
  "movimiento": {
    "id": "a1b2c3d4-0000-0000-0000-000000000000",
    "tipo": "Credito",
    "cantidad": 100,
    "descripcion": "Compra en mostrador",
    "referenciaOperacion": "venta-2026-0042",
    "fechaCreacionUtc": "2026-12-09T12:00:00Z"
  }
}
```

Errores: `400` de validación (`clienteId` vacío, `cantidad <= 0`, `descripcion` vacía o > 200,
`referenciaOperacion` > 100); `404` cliente inexistente; `403` cuenta inactiva; `409` referencia
duplicada; `409` conflicto de concurrencia.

#### POST `/api/puntos/debitar`

Mismo request y response que acreditar. Requiere saldo suficiente.

Errores adicionales: `409` con `title: "Saldo insuficiente"` cuando el saldo no alcanza.

#### GET `/api/puntos/historial`

Historial paginado del cliente autenticado, ordenado por fecha descendente.

Query: `pagina` (default 1, mínimo 1) y `tamano` (default 20, entre 1 y 100).

Response `200`:

```json
{
  "pagina": 1,
  "tamano": 20,
  "total": 3,
  "items": [
    {
      "id": "…",
      "tipo": "Debito",
      "cantidad": 300,
      "descripcion": "Canje de premio: Descuento",
      "referenciaOperacion": "canje:…",
      "fechaCreacionUtc": "2026-12-09T12:00:00Z"
    },
    {
      "id": "…",
      "tipo": "Credito",
      "cantidad": 499,
      "descripcion": "Compra",
      "referenciaOperacion": "seed:beto:compra-499",
      "fechaCreacionUtc": "2026-12-05T12:00:00Z"
    }
  ]
}
```

Errores: `400` si `pagina < 1` o `tamano` fuera de 1..100; `401` sin token.

---

### Premios

#### GET `/api/premios`

Lista el catálogo de premios **activos**, ordenado por `costoPuntos` y luego por nombre. Cualquier
usuario autenticado.

Response `200`:

```json
[
  {
    "id": "…",
    "nombre": "Alfajor",
    "descripcion": "Alfajor de maicena",
    "costoPuntos": 150,
    "stock": 0,
    "activo": true
  },
  {
    "id": "…",
    "nombre": "Descuento",
    "descripcion": "Descuento de $1.000",
    "costoPuntos": 300,
    "stock": 5,
    "activo": true
  }
]
```

Los premios inactivos (por ejemplo `Café` en el seed) no aparecen.

#### POST `/api/premios`

Staff. Crea un premio activo.

Request:

```json
{
  "nombre": "Budín",
  "descripcion": "Budín de limón",
  "costoPuntos": 250,
  "stock": 10
}
```

Response `201`: `PremioResponse` (`id`, `nombre`, `descripcion`, `costoPuntos`, `stock`, `activo`).
Errores: `400` de validación (`nombre`/`descripcion` obligatorios, `costoPuntos > 0`, `stock >= 0`).

#### PATCH `/api/premios/{premioId}/stock`

Staff. Suma unidades al stock.

Request:

```json
{ "cantidad": 5 }
```

Response `200`: `PremioResponse` actualizado. Errores: `400` si `cantidad <= 0`; `404`; `409`
conflicto de concurrencia.

#### PATCH `/api/premios/{premioId}/estado`

Staff. Activa o desactiva un premio.

Request:

```json
{ "activo": false }
```

Response `200`: `PremioResponse`. Errores: `404`; `409` conflicto de concurrencia.

---

### Canjes

#### POST `/api/canjes`

Cliente autenticado. Crea un canje idempotente. El `IdempotencyKey` lo genera el cliente (por ejemplo
un GUID) y debe ser único por cliente.

Request:

```json
{
  "premioId": "3c9f1e2a-1111-4222-8333-444455556666",
  "idempotencyKey": "8f14e45f-ceea-467f-a1f2-3b4c5d6e7f80"
}
```

Response:

- **`201 Created`** si el canje es nuevo.
- **`200 OK`** con `repetido: true` si ya existe un canje con ese `(clienteId, idempotencyKey)`; no
  descuenta saldo ni stock otra vez.

Cuerpo (`CanjearResponse`):

```json
{
  "id": "…",
  "premioId": "3c9f1e2a-1111-4222-8333-444455556666",
  "premio": "Descuento",
  "puntosUtilizados": 300,
  "saldoPuntos": 699,
  "estado": "Pendiente",
  "fechaCanjeUtc": "2026-12-09T12:00:00Z",
  "repetido": false
}
```

Efectos de un canje nuevo: descuenta `CostoPuntos` del saldo, descuenta 1 del stock y agrega un
movimiento `Debito` con descripción `"Canje de premio: <nombre>"` y referencia `"canje:<id>"`.

Errores: `400` de validación (`premioId` vacío, `idempotencyKey` vacía o > 100); `401`; `403` cuenta
inactiva; `404` cliente o premio inexistente; `409` `premio_inactivo`, `sin_stock`,
`saldo_insuficiente`, `referencia_duplicada` o `conflicto_concurrencia`.

#### GET `/api/canjes`

Historial de canjes del cliente autenticado, ordenado por fecha descendente.

Response `200` (`CanjeResponse[]`):

```json
[
  {
    "id": "…",
    "cliente": "Beto Rodríguez",
    "premio": "Descuento",
    "puntosUtilizados": 300,
    "estado": "Pendiente",
    "fechaCanjeUtc": "2026-12-09T12:00:00Z"
  }
]
```

#### GET `/api/canjes/pendientes`

Staff. Lista canjes en estado `Pendiente` de todos los clientes, ordenados por fecha ascendente.

Response `200`: `CanjeResponse[]`.

#### PATCH `/api/canjes/{canjeId}/entregar`

Staff. Pasa un canje de `Pendiente` a `Entregado`.

Response `200`: `CanjeResponse`. Errores: `404`; `409` `canje_no_entregable` (no está pendiente) o
conflicto de concurrencia.

#### PATCH `/api/canjes/{canjeId}/cancelar`

Staff. Cancela un canje pendiente. Devuelve los puntos al cliente, repone 1 de stock y registra un
movimiento `Credito` con descripción `"Devolución por canje cancelado: <nombre>"` y referencia
`"cancelacion:<id>"`.

Response `200`: `CanjeResponse`. Errores: `404` (canje, cliente o premio); `409` `canje_no_cancelable`
(solo se cancela un pendiente) o conflicto de concurrencia.

---

### Cupones

#### POST `/api/cupones`

Staff. Crea un cupón del catálogo. El código se normaliza a mayúsculas y es único.

Request:

```json
{
  "nombre": "2x1 en facturas",
  "descripcion": "Válido de lunes a viernes",
  "codigo": "FACTURAS2X1",
  "fechaInicioUtc": "2026-12-01T00:00:00Z",
  "fechaVencimientoUtc": "2027-01-01T00:00:00Z"
}
```

Response `201`: `CuponResponse` (`id`, `nombre`, `descripcion`, `codigo`, `fechaInicioUtc`,
`fechaVencimientoUtc`, `activo`). Errores: `400` de validación (incluye vencimiento posterior al
inicio); `409` `codigo_duplicado`.

#### GET `/api/cupones`

Staff. Lista todo el catálogo, ordenado por `fechaInicioUtc` descendente. Response `200`:
`CuponResponse[]`.

#### POST `/api/cupones/{cuponId}/asignar`

Staff. Asigna un cupón vigente a un cliente. Un cliente no puede tener dos veces el mismo cupón.

Request:

```json
{ "clienteId": "6b1a4c1e-3f2d-4c8a-9c1b-2a7d5e6f8a90" }
```

Response `201`:

```json
{
  "id": "…",
  "clienteId": "…",
  "cuponId": "…",
  "estado": "Disponible",
  "fechaAsignacionUtc": "2026-12-09T12:00:00Z"
}
```

Errores: `400` si `clienteId` está vacío; `404` cupón o cliente; `409` `cupon_no_vigente`
(vencido o inactivo) o `cupon_ya_asignado`.

#### GET `/api/cupones/mios`

Cupones asignados al cliente autenticado, ordenados por fecha de asignación descendente. El `estado`
se calcula al vuelo: una asignación `Disponible` cuyo cupón está inactivo o vencido se informa como
`Vencido`.

Response `200` (`MiCuponResponse[]`):

```json
[
  {
    "id": "…",
    "nombre": "Bienvenida",
    "descripcion": "10% en tu primera compra",
    "codigo": "BIENVENIDA",
    "estado": "Disponible",
    "fechaAsignacionUtc": "2026-12-09T12:00:00Z",
    "fechaVencimientoUtc": "2027-01-08T12:00:00Z",
    "fechaUsoUtc": null
  }
]
```

#### PATCH `/api/cupones/mios/{clienteCuponId}/usar`

Marca como usado un cupón disponible del cliente autenticado. Si el cupón ya no está vigente, lo pasa
a `Vencido` y devuelve `409`.

Response `200`: `MiCuponResponse` con `estado: "Usado"` y `fechaUsoUtc` seteada.

Errores: `404` si la asignación no existe o no pertenece al cliente; `409` `cupon_no_disponible`
(ya usado), `cupon_vencido` o conflicto de concurrencia.

---

### Salud

#### GET `/health`

Público. Abre una conexión real contra la cadena `ConnectionStrings:Default`.

Response `200`:

```json
{ "status": "ok" }
```

Si falta la cadena de conexión o SQL no responde: `503` con `ProblemDetails`
(`title: "Service unavailable"`).

---

## Idempotencia del canje

El canje es la única operación con idempotencia explícita de negocio:

1. La API busca un `Canje` existente por `(clienteId, idempotencyKey)`.
2. Si existe, responde `200` con `repetido: true` y el estado actual, sin mutar saldo ni stock.
3. Si no existe, intenta crearlo. La base tiene un índice único `(ClienteId, IdempotencyKey)`; si dos
   requests concurrentes chocan, la que pierde también devuelve el canje existente con
   `repetido: true`.
4. Los conflictos de concurrencia por `rowversion` se reintentan hasta 3 veces; si persisten,
   `409 conflicto_concurrencia`.

Regla práctica para el cliente: generar una `idempotencyKey` nueva por intención de canje y
reutilizarla exactamente igual al reintentar.

## Paginación

Solo `/api/puntos/historial` pagina:

- `pagina`: entero ≥ 1, default 1.
- `tamano`: entero entre 1 y 100, default 20.
- Offset aplicado: `(pagina - 1) * tamano`.
- Respuesta: `{ pagina, tamano, total, items }`.

El resto de los listados devuelve el conjunto completo sin paginar (volumen de demo).

## Ejemplos con PowerShell

Login y consulta de perfil:

```powershell
$login = Invoke-RestMethod -Method Post -Uri http://localhost:5080/api/auth/login `
  -ContentType 'application/json' `
  -Body ([Text.Encoding]::UTF8.GetBytes('{"email":"beto@laceleste.com","password":"Secreta123"}'))

$headers = @{ Authorization = "Bearer $($login.accessToken)" }
Invoke-RestMethod http://localhost:5080/api/me -Headers $headers
```

Canje idempotente (dos veces con la misma clave):

```powershell
$premios = Invoke-RestMethod http://localhost:5080/api/premios -Headers $headers
$premio  = $premios | Where-Object { $_.nombre -eq 'Descuento' }
$clave   = [guid]::NewGuid().ToString()

$payload = @{ premioId = $premio.id; idempotencyKey = $clave } | ConvertTo-Json
$body    = [Text.Encoding]::UTF8.GetBytes($payload)

$primero = Invoke-RestMethod -Method Post -Uri http://localhost:5080/api/canjes -Headers $headers -ContentType 'application/json' -Body $body
$segundo = Invoke-RestMethod -Method Post -Uri http://localhost:5080/api/canjes -Headers $headers -ContentType 'application/json' -Body $body

$primero | Select-Object saldoPuntos, repetido   # 699, False
$segundo | Select-Object saldoPuntos, repetido   # 699, True
```

> En PowerShell, enviar el JSON como bytes UTF-8 evita problemas con acentos. `Invoke-RestMethod`
> con `-Body` string usa la codificación por defecto y puede romper caracteres no ASCII.

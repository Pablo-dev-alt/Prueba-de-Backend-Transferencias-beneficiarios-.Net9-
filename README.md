# BankApp.api - Prueba tecnica backend

API REST demo inspirada en una banca digital. Permite administrar beneficiarios y registrar transferencias desde cuentas demo aplicando validaciones, idempotencia y limites diarios.

## Stack

- .NET 9
- ASP.NET Core Web API
- Dapper
- MySQL 8
- Swagger / OpenAPI
- xUnit + Moq + WebApplicationFactory
- Docker Compose

## Como correr con Docker

Requisitos:

- Docker Desktop

Desde la raiz del repo:

```bash
docker compose up --build
```

La API queda disponible en:

```text
http://localhost:5000
```

Swagger:

```text
http://localhost:5000/swagger
```

La base de datos MySQL queda disponible en `localhost:3306`.

Los scripts de `database/` se ejecutan automaticamente cuando el volumen de MySQL se crea por primera vez:

- `database/001_schema.sql`
- `database/002_seed.sql`

Si ya existe el volumen y quieres recrear la DB desde cero:

```bash
docker compose down -v
docker compose up --build
```

## Como correr local

Requisitos:

- .NET 9 SDK
- MySQL 8 corriendo localmente

Configura la conexion en `BankApp.api/appsettings.Development.json` o con variable de entorno:

```text
ConnectionStrings__DefaultConnection=Server=localhost;Database=bankapp;User=root;Password=root;
```

Crea la base de datos y ejecuta los scripts:

```bash
mysql -u root -proot -e "CREATE DATABASE IF NOT EXISTS bankapp;"
mysql -u root -proot bankapp < database/001_schema.sql
mysql -u root -proot bankapp < database/002_seed.sql
```

Levanta la API:

```bash
dotnet run --project BankApp.api/BankApp.api.csproj --launch-profile http
```

Swagger local:

```text
http://localhost:5246/swagger
```

## Como correr tests

```bash
dotnet test tests/BankApp.api.Tests/BankApp.api.Tests.csproj
```

La suite incluye:

- tests unitarios de reglas de negocio
- tests de idempotencia
- tests de limite diario
- tests de concurrencia optimista en beneficiarios
- tests de integracion HTTP con `WebApplicationFactory`

Los tests de integracion reemplazan los repositorios por implementaciones en memoria para validar el pipeline HTTP sin depender de MySQL.

## Como probar endpoints

El repo incluye ejemplos para VS Code REST Client:

- `BankApp.api/BankApp.api.http`
- `BankApp.api/requests.http`

Estos archivos incluyen requests para:

- crear/listar/editar/desactivar beneficiarios
- crear transferencias
- probar idempotencia
- probar limite diario excedido
- consultar historial
- consultar limites de cuenta

## Endpoints principales

### Beneficiarios

Crear:

```http
POST /api/v1/beneficiaries
```

Listar por cliente:

```http
GET /api/v1/beneficiaries?customerId=cust_demo_01
```

Obtener detalle:

```http
GET /api/v1/beneficiaries/{id}
```

Editar:

```http
PUT /api/v1/beneficiaries/{id}
```

Desactivar:

```http
DELETE /api/v1/beneficiaries/{id}
```

### Transferencias

Crear:

```http
POST /api/v1/transfers
```

Listar historial:

```http
GET /api/v1/transfers?customerId=cust_demo_01&status=COMPLETED&page=1&pageSize=20
```

Obtener detalle:

```http
GET /api/v1/transfers/{id}
```

Consultar limites:

```http
GET /api/v1/accounts/{accountId}/limits?currency=BOB
```

## Datos demo

El seed crea:

- `customerId`: `cust_demo_01`
- cuenta BOB: `acc_demo_bob_01`
- cuenta USD: `acc_demo_usd_01`
- beneficiario BOB: `ben_demo_01`
- beneficiario USD: `ben_demo_02`

Ejemplo para crear transferencia:

```json
{
  "customerId": "cust_demo_01",
  "clientRequestId": "9b4a1c2d-3d2f-4f8a-8f4e-111111111111",
  "fromAccountId": "acc_demo_bob_01",
  "beneficiaryId": "ben_demo_01",
  "amount": 250.50,
  "currency": "BOB",
  "description": "Pago alquiler"
}
```

## Reglas implementadas

- `amount` debe ser mayor a 0.
- `currency` soportada: `BOB` o `USD`.
- `description` es opcional y tiene maximo 140 caracteres.
- La cuenta origen debe existir y pertenecer al `customerId`.
- El beneficiario debe existir, pertenecer al `customerId` y estar activo.
- La moneda de la transferencia debe coincidir con la cuenta y el beneficiario.
- Limite diario por cuenta:
  - BOB: 20000
  - USD: 3000
- Idempotencia por `(customerId, clientRequestId)`.
- La revalidacion del limite se ejecuta dentro de la transaccion de creacion.
- Beneficiarios usan soft delete mediante `isActive = false`.
- Edicion de beneficiarios soporta concurrencia optimista con `updatedAt`.

## Persistencia

`database/001_schema.sql` crea:

- tablas `accounts`, `beneficiaries` y `transfers`
- constraint unica `(customer_id, client_request_id)` para idempotencia
- foreign keys desde transferencias hacia cuenta y beneficiario
- checks para moneda, status, monto positivo y strings requeridos
- indices para historial, filtros por status y calculo de limites diarios

`database/002_seed.sql` inserta cuentas y beneficiarios demo para `cust_demo_01`.

## Manejo de errores

La API usa `ProblemDetails` con `application/problem+json` para errores no controlados y errores de negocio/validacion.

Codigos usados:

- `400`: validaciones o reglas de negocio
- `404`: recursos no encontrados
- `409`: conflictos de concurrencia
- `500`: errores inesperados

## Decisiones tecnicas

- Se uso una separacion por capas: `Api`, `Application`, `Domain` e `Infrastructure`.
- Los controladores delegan reglas de negocio a servicios de aplicacion.
- El SQL esta encapsulado en repositorios Dapper.
- MySQL fue elegido por facilidad para levantarlo con Docker Compose.
- Se agrego una constraint unica para `(customer_id, client_request_id)` y soportar idempotencia.
- Se agregaron checks, foreign keys e indices para reforzar consistencia y consultas frecuentes.
- Se incluyeron tests unitarios y tests de integracion HTTP para cubrir reglas principales y comportamiento de API.

## Tradeoffs

- El balance de cuenta es informativo y no se descuenta al transferir, siguiendo la simplificacion permitida por la consigna.
- Las transferencias se marcan como `COMPLETED` directamente para mantener el flujo simple.
- Los tests de integracion no levantan MySQL real; usan repositorios en memoria para que la suite sea rapida y no dependa de infraestructura externa.
- La API no implementa autenticacion porque la consigna se enfoca en persistencia, reglas e idempotencia.

## Que haria con mas tiempo

- Agregar tests de integracion contra MySQL real usando Testcontainers.
- Agregar migraciones versionadas o un runner de scripts.
- Agregar correlation id explicito en responses y logs.
- Agregar una coleccion Postman mas completa.
- Agregar validaciones con FluentValidation para estandarizar errores por campo.

## Verificacion realizada

Se valido el proyecto con:

```bash
dotnet build BankApp.api.slnx --no-restore
dotnet test tests/BankApp.api.Tests/BankApp.api.Tests.csproj --no-build
docker compose down -v
docker compose up -d --build
```

Tambien se probo contra MySQL en Docker:

- Swagger en `http://localhost:5000/swagger`
- carga de schema y seed
- listado de beneficiarios
- consulta de limites
- creacion de transferencia
- idempotencia
- error por limite diario excedido
- historial de transferencias

## Uso de IA

Use asistencia de IA para acelerar estructura, revisiones y generacion de pruebas. Verifique el resultado ejecutando:

```bash
dotnet build BankApp.api.slnx --no-restore
dotnet test tests/BankApp.api.Tests/BankApp.api.Tests.csproj
```

/* ============================================================================
   La Celeste - Datos de demo (SQL Server 2022)
   ----------------------------------------------------------------------------
   Proposito: dejar la base LaCeleste con datos listos para una demo o una
   revision tecnica, de forma IDEMPOTENTE: se puede ejecutar N veces sin
   duplicar filas ni pisar datos existentes.

   NO ejecutar directo con sqlcmd: los hashes de password se generan e
   inyectan en runtime con seed.ps1. Este archivo solo existe como plantilla
   del orquestador.

   Credenciales de demo:
     ana@laceleste.com   / Secreta123   (Staff, activa)
     beto@laceleste.com  / Secreta123   (Cliente, activo, 999 puntos)

   Notas tecnicas:
   - Todo en UTC (SYSUTCDATETIME()), ids con NEWID().
   - Columnas rowversion (Clientes, Premios, ClienteCupones, Canjes) NO se
     insertan: las genera SQL Server.
   - Las columnas con nombre natural (Email, Codigo, Nombre de premio,
     (ClienteId, CuponId), ReferenciaOperacion) se usan como clave de
     idempotencia, igual que sus indices.
   - El saldo de Beto se reconcilia al final contra el ledger
     (MovimientosPuntos), que es la fuente de verdad del invariante.
   ============================================================================ */

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

/* ---------------------------------------------------------------------------
   Hashes PBKDF2-SHA256 inyectados por seed.ps1.
   Formato: pbkdf2-sha256:210000:<saltBase64>:<hashBase64>
   --------------------------------------------------------------------------- */
DECLARE @AnaPasswordHash  nvarchar(500) = N'@@ANA_PASSWORD_HASH@@';
DECLARE @BetoPasswordHash nvarchar(500) = N'@@BETO_PASSWORD_HASH@@';

IF @AnaPasswordHash LIKE N'@@%' OR @BetoPasswordHash LIKE N'@@%'
    THROW 50001, 'seed.sql: los placeholders de password no fueron reemplazados. Ejecutar via seed.ps1.', 1;

DECLARE @Ahora datetime2(7) = SYSUTCDATETIME();

BEGIN TRY
    BEGIN TRANSACTION;

    /* -----------------------------------------------------------------------
       Clientes
       ----------------------------------------------------------------------- */
    IF NOT EXISTS (SELECT 1 FROM dbo.Clientes WHERE Email = N'ana@laceleste.com')
    BEGIN
        INSERT INTO dbo.Clientes
            (Id, Nombre, Apellido, Email, PasswordHash, FechaRegistroUtc, Activo, SaldoPuntos, Rol)
        VALUES
            (NEWID(), N'Ana', N'Gonzalez', N'ana@laceleste.com', @AnaPasswordHash,
             DATEADD(DAY, -30, @Ahora), 1, 0, 1); -- Rol 1 = Staff
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Clientes WHERE Email = N'beto@laceleste.com')
    BEGIN
        INSERT INTO dbo.Clientes
            (Id, Nombre, Apellido, Email, PasswordHash, FechaRegistroUtc, Activo, SaldoPuntos, Rol)
        VALUES
            (NEWID(), N'Beto', N'Rodriguez', N'beto@laceleste.com', @BetoPasswordHash,
             DATEADD(DAY, -25, @Ahora), 1, 999, 0); -- Rol 0 = Cliente
    END;

    DECLARE @BetoId uniqueidentifier = (SELECT Id FROM dbo.Clientes WHERE Email = N'beto@laceleste.com');

    IF @BetoId IS NULL
        THROW 50002, 'seed.sql: no se pudo resolver el cliente de demo beto@laceleste.com.', 1;

    /* -----------------------------------------------------------------------
       Premios
         1. Descuento  - disponible, stock 5
         2. Alfajor    - disponible con stock 0 (demo del boton deshabilitado)
         3. Cafe       - inactivo (no debe aparecer en el catalogo)
       ----------------------------------------------------------------------- */
    IF NOT EXISTS (SELECT 1 FROM dbo.Premios WHERE Nombre = N'Descuento')
    BEGIN
        INSERT INTO dbo.Premios (Id, Nombre, Descripcion, CostoPuntos, Stock, Activo)
        VALUES (NEWID(), N'Descuento', N'10% de descuento en la proxima compra', 300, 5, 1);
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Premios WHERE Nombre = N'Alfajor')
    BEGIN
        INSERT INTO dbo.Premios (Id, Nombre, Descripcion, CostoPuntos, Stock, Activo)
        VALUES (NEWID(), N'Alfajor', N'Alfajor artesanal de dulce de leche', 150, 0, 1);
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Premios WHERE Nombre = N'Café')
    BEGIN
        INSERT INTO dbo.Premios (Id, Nombre, Descripcion, CostoPuntos, Stock, Activo)
        VALUES (NEWID(), N'Café', N'Cafe con leche y medialunas', 200, 10, 0);
    END;

    /* -----------------------------------------------------------------------
       Cupones (catalogo)
         BIENVENIDA - vigente (inicio -1 dia, vence +30 dias), activo
         VENCIDO    - vigencia terminada (inicio -60 dias, vence -10 dias)
         USADO      - vigente
       ----------------------------------------------------------------------- */
    IF NOT EXISTS (SELECT 1 FROM dbo.Cupones WHERE Codigo = N'BIENVENIDA')
    BEGIN
        INSERT INTO dbo.Cupones (Id, Nombre, Descripcion, Codigo, FechaInicioUtc, FechaVencimientoUtc, Activo)
        VALUES (NEWID(), N'Bienvenida', N'10% de descuento en tu primera compra', N'BIENVENIDA',
                DATEADD(DAY, -1, @Ahora), DATEADD(DAY, 30, @Ahora), 1);
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Cupones WHERE Codigo = N'VENCIDO')
    BEGIN
        INSERT INTO dbo.Cupones (Id, Nombre, Descripcion, Codigo, FechaInicioUtc, FechaVencimientoUtc, Activo)
        VALUES (NEWID(), N'Cupon vencido de demo', N'Cupon de demo con vigencia terminada', N'VENCIDO',
                DATEADD(DAY, -60, @Ahora), DATEADD(DAY, -10, @Ahora), 1);
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Cupones WHERE Codigo = N'USADO')
    BEGIN
        INSERT INTO dbo.Cupones (Id, Nombre, Descripcion, Codigo, FechaInicioUtc, FechaVencimientoUtc, Activo)
        VALUES (NEWID(), N'Cupon ya utilizado', N'Cupon de demo con uso registrado', N'USADO',
                DATEADD(DAY, -20, @Ahora), DATEADD(DAY, 20, @Ahora), 1);
    END;

    DECLARE @CuponBienvenidaId uniqueidentifier = (SELECT Id FROM dbo.Cupones WHERE Codigo = N'BIENVENIDA');
    DECLARE @CuponVencidoId    uniqueidentifier = (SELECT Id FROM dbo.Cupones WHERE Codigo = N'VENCIDO');
    DECLARE @CuponUsadoId      uniqueidentifier = (SELECT Id FROM dbo.Cupones WHERE Codigo = N'USADO');

    IF @CuponBienvenidaId IS NULL OR @CuponVencidoId IS NULL OR @CuponUsadoId IS NULL
        THROW 50003, 'seed.sql: no se pudieron resolver los cupones de demo.', 1;

    /* -----------------------------------------------------------------------
       Asignaciones de cupones a Beto
         BIENVENIDA -> Disponible (1), sin fecha de uso
         VENCIDO    -> Vencido    (3)
         USADO      -> Usado      (2), con fecha de uso en el pasado
       ----------------------------------------------------------------------- */
    IF NOT EXISTS (SELECT 1 FROM dbo.ClienteCupones WHERE ClienteId = @BetoId AND CuponId = @CuponBienvenidaId)
    BEGIN
        INSERT INTO dbo.ClienteCupones (Id, ClienteId, CuponId, FechaAsignacionUtc, FechaUsoUtc, Estado)
        VALUES (NEWID(), @BetoId, @CuponBienvenidaId, DATEADD(DAY, -1, @Ahora), NULL, 1);
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.ClienteCupones WHERE ClienteId = @BetoId AND CuponId = @CuponVencidoId)
    BEGIN
        INSERT INTO dbo.ClienteCupones (Id, ClienteId, CuponId, FechaAsignacionUtc, FechaUsoUtc, Estado)
        VALUES (NEWID(), @BetoId, @CuponVencidoId, DATEADD(DAY, -60, @Ahora), NULL, 3);
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.ClienteCupones WHERE ClienteId = @BetoId AND CuponId = @CuponUsadoId)
    BEGIN
        INSERT INTO dbo.ClienteCupones (Id, ClienteId, CuponId, FechaAsignacionUtc, FechaUsoUtc, Estado)
        VALUES (NEWID(), @BetoId, @CuponUsadoId, DATEADD(DAY, -20, @Ahora), DATEADD(DAY, -2, @Ahora), 2);
    END;

    /* -----------------------------------------------------------------------
       Ledger de puntos de Beto: solo creditos, suma exacta 999
         500 "Compra inicial" + 499 "Compra" = 999
       ReferenciaOperacion es unica (indice filtrado NOT NULL), por eso cada
       movimiento del seed usa una referencia distinta y no nula.
       ----------------------------------------------------------------------- */
    IF NOT EXISTS (SELECT 1 FROM dbo.MovimientosPuntos WHERE ReferenciaOperacion = N'seed:beto:compra-inicial')
    BEGIN
        INSERT INTO dbo.MovimientosPuntos
            (Id, ClienteId, Tipo, Cantidad, Descripcion, ReferenciaOperacion, FechaCreacionUtc)
        VALUES
            (NEWID(), @BetoId, 1, 500, N'Compra inicial', N'seed:beto:compra-inicial',
             DATEADD(DAY, -25, @Ahora)); -- Tipo 1 = Credito
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.MovimientosPuntos WHERE ReferenciaOperacion = N'seed:beto:compra-499')
    BEGIN
        INSERT INTO dbo.MovimientosPuntos
            (Id, ClienteId, Tipo, Cantidad, Descripcion, ReferenciaOperacion, FechaCreacionUtc)
        VALUES
            (NEWID(), @BetoId, 1, 499, N'Compra', N'seed:beto:compra-499',
             DATEADD(DAY, -7, @Ahora)); -- Tipo 1 = Credito
    END;

    /* -----------------------------------------------------------------------
       Invariante del proyecto: SaldoPuntos == suma del ledger del cliente.
       Si el seed se re-ejecuta sobre datos ya usados por la app, el ledger
       manda y el saldo se corrige (nunca se borra historial).
       ----------------------------------------------------------------------- */
    DECLARE @SaldoLedger int = (
        SELECT ISNULL(SUM(CASE WHEN Tipo = 1 THEN Cantidad ELSE -Cantidad END), 0)
        FROM dbo.MovimientosPuntos
        WHERE ClienteId = @BetoId);

    IF @SaldoLedger < 0
        THROW 50004, 'seed.sql: el ledger de puntos de demo quedo con saldo negativo.', 1;

    UPDATE dbo.Clientes
    SET SaldoPuntos = @SaldoLedger
    WHERE Id = @BetoId AND SaldoPuntos <> @SaldoLedger;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;

/* ---------------------------------------------------------------------------
   Resumen para el log de ejecucion (no falla si los datos ya existian).
   --------------------------------------------------------------------------- */
SELECT
    c.Email,
    c.Rol,
    c.Activo,
    c.SaldoPuntos,
    l.SumaLedger,
    l.Creditos,
    l.Debitos,
    cupones.Asignados,
    cupones.Disponibles
FROM dbo.Clientes AS c
CROSS APPLY (
    SELECT
        ISNULL(SUM(CASE WHEN m.Tipo = 1 THEN m.Cantidad ELSE -m.Cantidad END), 0) AS SumaLedger,
        ISNULL(SUM(CASE WHEN m.Tipo = 1 THEN m.Cantidad ELSE 0 END), 0) AS Creditos,
        ISNULL(SUM(CASE WHEN m.Tipo = 2 THEN m.Cantidad ELSE 0 END), 0) AS Debitos
    FROM dbo.MovimientosPuntos AS m
    WHERE m.ClienteId = c.Id
) AS l
CROSS APPLY (
    SELECT
        COUNT(*) AS Asignados,
        SUM(CASE WHEN cc.Estado = 1 THEN 1 ELSE 0 END) AS Disponibles
    FROM dbo.ClienteCupones AS cc
    WHERE cc.ClienteId = c.Id
) AS cupones
WHERE c.Email IN (N'ana@laceleste.com', N'beto@laceleste.com')
ORDER BY c.Email;

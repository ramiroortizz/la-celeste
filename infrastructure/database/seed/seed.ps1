#requires -Version 5.1
<#
.SYNOPSIS
    Aplica el seed de demo de La Celeste sobre SQL Server en Docker.

.DESCRIPTION
    Orquesta el arranque de datos de demo sin intervencion manual:

      1. Verifica que el contenedor 'laceleste-sqlserver' exista y este corriendo.
      2. Aplica las migraciones EF Core si la base o las tablas no existen.
      3. Genera los hashes PBKDF2-SHA256 de las passwords de demo en runtime.
      4. Inyecta los hashes en seed.sql y lo ejecuta dentro del contenedor con sqlcmd.
      5. Verifica el invariante SaldoPuntos == suma del ledger.

    No levanta Docker ni el contenedor: si falta algo, aborta con instrucciones.
    No modifica codigo de produccion. El seed es idempotente: se puede correr N veces.

    Credenciales de demo:
      ana@laceleste.com  / Secreta123  (Staff, activa)
      beto@laceleste.com / Secreta123  (Cliente, activo, 999 puntos)

    Lee la configuracion desde <repo>\.env:
      MSSQL_SA_PASSWORD, MSSQL_PORT, ConnectionStrings__Default.
    La password del SA nunca se imprime.

.PARAMETER ContainerName
    Nombre del contenedor SQL Server. Default: laceleste-sqlserver.

.PARAMETER Database
    Nombre de la base. Default: LaCeleste.

.PARAMETER SkipMigrations
    Omite el paso de migraciones (util si ya sabes que la base esta migrada).

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\infrastructure\database\seed\seed.ps1
#>

[CmdletBinding()]
param(
    [string]$ContainerName = 'laceleste-sqlserver',
    [string]$Database = '',
    [switch]$SkipMigrations
)

$ErrorActionPreference = 'Stop'

$script:SqlcmdPath   = '/opt/mssql-tools18/bin/sqlcmd'
$script:Container    = $ContainerName
$script:DbName       = $Database
$script:RepoRoot     = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../..'))
$script:SeedSqlPath  = Join-Path $PSScriptRoot 'seed.sql'
$script:InfraProject = [System.IO.Path]::Combine($script:RepoRoot, 'backend', 'LaCeleste.Infrastructure', 'LaCeleste.Infrastructure.csproj')
$script:ApiProject   = [System.IO.Path]::Combine($script:RepoRoot, 'backend', 'LaCeleste.Api', 'LaCeleste.Api.csproj')
$script:SaPassword   = $null

function Write-Step {
    param([string]$Message)
    Write-Host ''
    Write-Host "==> $Message" -ForegroundColor Cyan
}

function Write-Detail {
    param([string]$Message)
    Write-Host "    $Message" -ForegroundColor Gray
}

function Stop-Seed {
    param([string]$Message, [string]$Hint)
    Write-Host ''
    Write-Host "ERROR: $Message" -ForegroundColor Red
    if ($Hint) {
        Write-Host "       $Hint" -ForegroundColor Yellow
    }
    exit 1
}

function Invoke-Process {
    <#
        Ejecuta un proceso externo sin que PowerShell 5.1 converta stderr en
        excepcion terminante (pitfall de $ErrorActionPreference = 'Stop' con
        comandos nativos). Devuelve ExitCode y la salida combinada.
    #>
    param(
        [Parameter(Mandatory = $true)][string]$FilePath,
        [Parameter(Mandatory = $true)][string[]]$Arguments
    )

    $previousPreference = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'

    try {
        $rawOutput = & $FilePath @Arguments 2>&1
        $exitCode  = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $previousPreference
    }

    $lines = New-Object System.Collections.ArrayList

    foreach ($item in $rawOutput) {
        if ($null -eq $item) { continue }
        if ($item -is [System.Management.Automation.ErrorRecord]) {
            [void]$lines.Add($item.ToString())
        }
        else {
            [void]$lines.Add([string]$item)
        }
    }

    return [pscustomobject]@{
        ExitCode = $exitCode
        Lines    = $lines.ToArray()
        Text     = ($lines -join [Environment]::NewLine)
    }
}

function Read-DotEnv {
    param([string]$Path)

    $values = @{}

    if (-not (Test-Path -LiteralPath $Path)) {
        return $values
    }

    foreach ($line in [System.IO.File]::ReadAllLines($Path)) {
        $trimmed = $line.Trim()

        if ($trimmed.Length -eq 0) { continue }
        if ($trimmed.StartsWith('#')) { continue }

        $separator = $trimmed.IndexOf('=')
        if ($separator -lt 1) { continue }

        $key   = $trimmed.Substring(0, $separator).Trim()
        $value = $trimmed.Substring($separator + 1).Trim()

        # Quita comillas envolventes (MSSQL_SA_PASSWORD="..." es valido en .env).
        if ($value.Length -ge 2) {
            $first = $value.Substring(0, 1)
            $last  = $value.Substring($value.Length - 1, 1)
            if (($first -eq '"' -and $last -eq '"') -or ($first -eq "'" -and $last -eq "'")) {
                $value = $value.Substring(1, $value.Length - 2)
            }
        }

        $values[$key] = $value
    }

    return $values
}

function Get-ConnectionStringPassword {
    param([string]$ConnectionString)

    $match = [regex]::Match($ConnectionString, '(?i)(?:^|;)\s*(?:Password|Pwd)\s*=\s*([^;]+)')
    if ($match.Success) {
        return $match.Groups[1].Value.Trim()
    }

    return $null
}

function ConvertTo-HostConnectionString {
    <#
        El .env usa el nombre del servicio de compose ('Server=sqlserver,1433'),
        que solo resuelve dentro de la red de Docker. Para dotnet ef en el host
        hay que apuntar a localhost con el puerto publicado (MSSQL_PORT).
    #>
    param(
        [string]$ConnectionString,
        [string]$FallbackPort
    )

    $pattern = '(?i)\b(Server|Data Source)\s*=\s*([^;]+)'
    $match   = [regex]::Match($ConnectionString, $pattern)

    if (-not $match.Success) {
        return $ConnectionString
    }

    $serverValue = $match.Groups[2].Value.Trim()
    $segments    = $serverValue -split ','
    $hostName    = $segments[0].Trim()
    $port        = '1433'

    if ($segments.Count -gt 1 -and $segments[1].Trim()) {
        $port = $segments[1].Trim()
    }
    elseif (-not [string]::IsNullOrWhiteSpace($FallbackPort)) {
        $port = $FallbackPort.Trim()
    }

    if ($hostName -ieq 'sqlserver' -or $hostName -ieq 'mssql' -or $hostName -ieq 'database') {
        $hostName = 'localhost'
    }

    $valueIndex = $match.Groups[2].Index
    $prefix     = $ConnectionString.Substring(0, $valueIndex)
    $suffix     = $ConnectionString.Substring($valueIndex + $match.Groups[2].Length)

    return $prefix + $hostName + ',' + $port + $suffix
}

function Get-JwtEnvironmentOverrides {
    <#
        Program.cs valida Jwt:Issuer, Jwt:Audience y Jwt:Key (>= 32 chars) al
        construir el host. En un clone limpio eso no existe en user-secrets, y
        el .env del repo usa JWT__SigningKey (no JWT__Key), asi que se normaliza
        aca solo para el proceso de dotnet ef.
    #>
    param([hashtable]$EnvironmentValues)

    $issuer = $EnvironmentValues['JWT__Issuer']
    if ([string]::IsNullOrWhiteSpace($issuer)) { $issuer = 'laceleste' }

    $audience = $EnvironmentValues['JWT__Audience']
    if ([string]::IsNullOrWhiteSpace($audience)) { $audience = 'laceleste-app' }

    $key = $EnvironmentValues['JWT__Key']
    if ([string]::IsNullOrWhiteSpace($key)) { $key = $EnvironmentValues['JWT__SigningKey'] }

    if ([string]::IsNullOrWhiteSpace($key) -or $key.Length -lt 32) {
        # Placeholder de un solo uso para el host de diseno de EF, nunca emite tokens.
        $key = [Guid]::NewGuid().ToString('N') + [Guid]::NewGuid().ToString('N')
    }

    return @{
        'JWT__Issuer'   = $issuer
        'JWT__Audience' = $audience
        'JWT__Key'      = $key
    }
}

function New-Pbkdf2PasswordHash {
    <#
        Mismo formato que Pbkdf2PasswordHasher:
        pbkdf2-sha256:210000:<saltBase64>:<hashBase64>
        Salt aleatorio de 16 bytes por usuario, hash de 32 bytes.
    #>
    param([string]$Password)

    $salt = New-Object byte[] 16
    $rng  = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        $rng.GetBytes($salt)
    }
    finally {
        $rng.Dispose()
    }

    $derive = [System.Security.Cryptography.Rfc2898DeriveBytes]::new(
        $Password,
        $salt,
        210000,
        [System.Security.Cryptography.HashAlgorithmName]::SHA256)
    try {
        $hash = $derive.GetBytes(32)
    }
    finally {
        $derive.Dispose()
    }

    $saltBase64 = [Convert]::ToBase64String($salt)
    $hashBase64 = [Convert]::ToBase64String($hash)

    return ('pbkdf2-sha256:210000:' + $saltBase64 + ':' + $hashBase64)
}

function Invoke-SqlcmdInContainer {
    param(
        [Parameter(Mandatory = $false)][string]$Query,
        [Parameter(Mandatory = $false)][string]$InputFile,
        [Parameter(Mandatory = $false)][string]$Database = ''
    )

    if ([string]::IsNullOrWhiteSpace($Query) -and [string]::IsNullOrWhiteSpace($InputFile)) {
        throw 'Invoke-SqlcmdInContainer requiere -Query o -InputFile.'
    }

    if ([string]::IsNullOrWhiteSpace($Database)) {
        $Database = $script:DbName
    }

    $dockerArgs = @(
        'exec', $script:Container,
        $script:SqlcmdPath,
        '-S', 'localhost',
        '-U', 'sa',
        '-P', $script:SaPassword,
        '-C',
        '-b',
        '-I',
        '-f', '65001'
    )

    if ($InputFile) {
        $dockerArgs += @('-d', $Database, '-i', $InputFile)
    }
    else {
        $dockerArgs += @('-d', $Database, '-h', '-1', '-W', '-Q', $Query)
    }

    $result = Invoke-Process -FilePath 'docker' -Arguments $dockerArgs

    if ($result.ExitCode -ne 0) {
        throw "sqlcmd fallo con exit code $($result.ExitCode).$([Environment]::NewLine)$($result.Text)"
    }

    return $result.Text
}

function Get-DemoSchemaTableCount {
    <#
        Cuenta las tablas esperadas del modelo. 6 = esquema completo.
        Si la base no existe, devuelve 0 (no falla).
    #>
    $existsQuery = @"
SET NOCOUNT ON;
SELECT COUNT(*) FROM sys.databases WHERE name = N'$($script:DbName)';
"@

    $existsText = (Invoke-SqlcmdInContainer -Query $existsQuery -Database 'master').Trim()
    $exists = 0

    foreach ($line in ($existsText -split "`r?`n")) {
        $candidate = $line.Trim()
        if ($candidate.Length -gt 0 -and [int]::TryParse($candidate, [ref]$exists)) {
            break
        }
    }

    if ($exists -eq 0) {
        return 0
    }

    $query = @"
SET NOCOUNT ON;
SELECT COUNT(*)
FROM sys.tables
WHERE name IN (N'Clientes', N'Cupones', N'Premios', N'MovimientosPuntos', N'ClienteCupones', N'Canjes');
"@

    $text    = (Invoke-SqlcmdInContainer -Query $query).Trim()
    $parsed  = 0

    foreach ($line in ($text -split "`r?`n")) {
        $candidate = $line.Trim()
        if ($candidate.Length -gt 0 -and [int]::TryParse($candidate, [ref]$parsed)) {
            return [int]$parsed
        }
    }

    return 0
}

function Invoke-EfMigrations {
    param(
        [string]$ConnectionString,
        [hashtable]$EnvironmentOverrides = @{}
    )

    $dotnetArgs = @(
        'ef', 'database', 'update',
        '--project', $script:InfraProject,
        '--startup-project', $script:ApiProject,
        '--connection', $ConnectionString
    )

    # El startup project valida ConnectionStrings:Default y Jwt:* al construir el
    # host de diseno. En un clone limpio esos valores no estan en user-secrets,
    # asi que se inyectan como variables de entorno solo para este proceso.
    $overrides = @{
        'ConnectionStrings__Default' = $ConnectionString
    }
    foreach ($key in $EnvironmentOverrides.Keys) {
        $overrides[$key] = $EnvironmentOverrides[$key]
    }

    $previousValues = @{}
    foreach ($key in $overrides.Keys) {
        $previousValues[$key] = [Environment]::GetEnvironmentVariable($key, 'Process')
        [Environment]::SetEnvironmentVariable($key, [string]$overrides[$key], 'Process')
    }

    try {
        Push-Location $script:RepoRoot
        try {
            $result = Invoke-Process -FilePath 'dotnet' -Arguments $dotnetArgs
        }
        finally {
            Pop-Location
        }
    }
    finally {
        foreach ($key in $previousValues.Keys) {
            [Environment]::SetEnvironmentVariable($key, $previousValues[$key], 'Process')
        }
    }

    if ($result.Text) {
        Write-Host $result.Text
    }

    return $result.ExitCode
}

# ---------------------------------------------------------------------------
# Precondiciones
# ---------------------------------------------------------------------------
Write-Step "Verificando precondiciones"

if (-not (Test-Path -LiteralPath $script:SeedSqlPath)) {
    Stop-Seed "No se encontro seed.sql en '$($script:SeedSqlPath)'."
}

$envPath = Join-Path $script:RepoRoot '.env'
if (-not (Test-Path -LiteralPath $envPath)) {
    Stop-Seed ".env no existe en '$($script:RepoRoot)'." "Copialo desde .env.example y completa MSSQL_SA_PASSWORD y ConnectionStrings__Default."
}

$envValues = Read-DotEnv -Path $envPath

if (-not $envValues.ContainsKey('ConnectionStrings__Default') -or [string]::IsNullOrWhiteSpace($envValues['ConnectionStrings__Default'])) {
    Stop-Seed ".env no define ConnectionStrings__Default."
}

$connectionString = $envValues['ConnectionStrings__Default']

# Si no se pasa -Database, la base sale de la cadena de conexion del .env:
# una sola fuente de verdad y compatible con bases con otro nombre.
if ([string]::IsNullOrWhiteSpace($script:DbName)) {
    $dbMatch = [regex]::Match($connectionString, '(?i)\b(?:Database|Initial Catalog)\s*=\s*([^;]+)')

    if (-not $dbMatch.Success) {
        Stop-Seed "No se pudo determinar la base de datos." "Pasa -Database o define Database=... en ConnectionStrings__Default del .env."
    }

    $script:DbName = $dbMatch.Groups[1].Value.Trim()
}

if ($envValues.ContainsKey('MSSQL_SA_PASSWORD') -and -not [string]::IsNullOrWhiteSpace($envValues['MSSQL_SA_PASSWORD'])) {
    $script:SaPassword = $envValues['MSSQL_SA_PASSWORD']
}
else {
    $script:SaPassword = Get-ConnectionStringPassword -ConnectionString $connectionString
}

if ([string]::IsNullOrWhiteSpace($script:SaPassword)) {
    Stop-Seed "No se pudo resolver MSSQL_SA_PASSWORD (ni desde .env ni desde la cadena de conexion)."
}

if ($script:SaPassword.Contains('"')) {
    Stop-Seed "MSSQL_SA_PASSWORD contiene comillas dobles; no se puede pasar a sqlcmd de forma segura." "Cambiala en .env por una password sin comillas."
}

# El constructor de PBKDF2 con HashAlgorithmName requiere .NET Framework 4.7.2+.
$pbkdf2Ctor = [System.Security.Cryptography.Rfc2898DeriveBytes].GetConstructor(
    [type[]]@([string], [byte[]], [int], [System.Security.Cryptography.HashAlgorithmName]))
if ($null -eq $pbkdf2Ctor) {
    Stop-Seed "Esta version de PowerShell/.NET no soporta PBKDF2-SHA256 (falta .NET Framework 4.7.2+)." "Ejecuta el script con PowerShell 7 o actualiza .NET Framework."
}

$dockerVersion = Invoke-Process -FilePath 'docker' -Arguments @('version', '--format', '{{.Server.Version}}')
if ($dockerVersion.ExitCode -ne 0) {
    Stop-Seed "Docker no responde." "Abre Docker Desktop y vuelve a intentar."
}
Write-Detail "Docker OK (server $($dockerVersion.Text.Trim()))"

$containerState = Invoke-Process -FilePath 'docker' -Arguments @('inspect', '--format', '{{.State.Running}}', $script:Container)
if ($containerState.ExitCode -ne 0) {
    Stop-Seed "El contenedor '$($script:Container)' no existe." "Levantalo con: docker compose -f infrastructure/docker/docker-compose.yml up -d"
}

if ($containerState.Text.Trim() -ne 'true') {
    Stop-Seed "El contenedor '$($script:Container)' existe pero no esta corriendo." "Levantalo con: docker compose -f infrastructure/docker/docker-compose.yml up -d"
}

Write-Detail "Contenedor '$($script:Container)' corriendo"

# SQL Server puede tardar unos segundos en aceptar conexiones despues del arranque.
$ready = $false
for ($attempt = 1; $attempt -le 30; $attempt++) {
    $probe = Invoke-Process -FilePath 'docker' -Arguments @(
        'exec', $script:Container, $script:SqlcmdPath,
        '-S', 'localhost', '-U', 'sa', '-P', $script:SaPassword,
        '-C', '-b', '-Q', 'SELECT 1')

    if ($probe.ExitCode -eq 0) {
        $ready = $true
        break
    }
    Start-Sleep -Seconds 2
}

if (-not $ready) {
    Stop-Seed "SQL Server no acepta conexiones todavia (60s)." "Revisa: docker logs $($script:Container)"
}

Write-Detail "SQL Server acepta conexiones"

# ---------------------------------------------------------------------------
# Migraciones
# ---------------------------------------------------------------------------
Write-Step "Verificando esquema de la base '$($script:DbName)'"

$tableCount = Get-DemoSchemaTableCount
Write-Detail "Tablas del modelo encontradas: $tableCount de 6"

if ($tableCount -lt 6 -and -not $SkipMigrations) {
    Write-Step "Aplicando migraciones EF Core"

    $hostConnectionString = ConvertTo-HostConnectionString -ConnectionString $connectionString -FallbackPort ($envValues['MSSQL_PORT'])

    if (-not (Test-Path -LiteralPath $script:InfraProject) -or -not (Test-Path -LiteralPath $script:ApiProject)) {
        Stop-Seed "No se encontraron los proyectos EF esperados." "Revisa: $($script:InfraProject) y $($script:ApiProject)"
    }

    $efExitCode = Invoke-EfMigrations -ConnectionString $hostConnectionString -EnvironmentOverrides (Get-JwtEnvironmentOverrides -EnvironmentValues $envValues)

    $tableCount = Get-DemoSchemaTableCount

    if ($efExitCode -ne 0 -and $tableCount -lt 6) {
        $displayConnection = $hostConnectionString -replace '(?i)(Password|Pwd)=[^;]*', '$1=***'
        Stop-Seed "dotnet ef database update fallo (exit $efExitCode) y el esquema sigue incompleto." "Cadena usada: $displayConnection. Revisa la salida anterior; si el error es de conexion, confirma que MSSQL_PORT en .env sea el puerto publicado por el contenedor."
    }

    if ($efExitCode -ne 0) {
        Write-Host "    Aviso: dotnet ef devolvio exit $efExitCode, pero el esquema ya esta completo. Continuo." -ForegroundColor Yellow
    }

    Write-Detail "Tablas del modelo encontradas: $tableCount de 6"
}

if ($tableCount -lt 6) {
    Stop-Seed "El esquema esta incompleto ($tableCount de 6 tablas)." "Aplica migraciones con: dotnet ef database update (o vuelve a correr este script sin -SkipMigrations)."
}

# ---------------------------------------------------------------------------
# Hashes de las passwords de demo
# ---------------------------------------------------------------------------
Write-Step "Generando hashes PBKDF2-SHA256 (210000 iteraciones)"

$anaHash  = New-Pbkdf2PasswordHash -Password 'Secreta123'
$betoHash = New-Pbkdf2PasswordHash -Password 'Secreta123'

if ($anaHash -eq $betoHash) {
    Stop-Seed "Los salts generados se repitieron; abortando por seguridad."
}

Write-Detail "Hashes generados con salts aleatorios distintos"

# ---------------------------------------------------------------------------
# Inyeccion + ejecucion del seed
# ---------------------------------------------------------------------------
Write-Step "Ejecutando seed dentro del contenedor"

$template = [System.IO.File]::ReadAllText($script:SeedSqlPath, [System.Text.Encoding]::UTF8)

$sql = $template.Replace('@@ANA_PASSWORD_HASH@@', $anaHash).Replace('@@BETO_PASSWORD_HASH@@', $betoHash)

if ($sql.Contains('@@ANA_PASSWORD_HASH@@') -or $sql.Contains('@@BETO_PASSWORD_HASH@@')) {
    Stop-Seed "No se pudieron inyectar los hashes en seed.sql."
}

$tempFile = Join-Path ([System.IO.Path]::GetTempPath()) ("laceleste-seed-{0}.sql" -f [Guid]::NewGuid().ToString('N'))

try {
    [System.IO.File]::WriteAllText($tempFile, $sql, [System.Text.UTF8Encoding]::new($false))

    $copyResult = Invoke-Process -FilePath 'docker' -Arguments @('cp', $tempFile, "$($script:Container):/tmp/seed.sql")
    if ($copyResult.ExitCode -ne 0) {
        Stop-Seed "docker cp del seed fallo (exit $($copyResult.ExitCode))." $copyResult.Text
    }

    $seedOutput = Invoke-SqlcmdInContainer -InputFile '/tmp/seed.sql'
    Write-Host $seedOutput
}
finally {
    if (Test-Path -LiteralPath $tempFile) {
        Remove-Item -LiteralPath $tempFile -Force -ErrorAction SilentlyContinue
    }
    [void](Invoke-Process -FilePath 'docker' -Arguments @('exec', '-u', '0', $script:Container, 'rm', '-f', '/tmp/seed.sql'))
}

# ---------------------------------------------------------------------------
# Verificacion del invariante saldo == ledger
# ---------------------------------------------------------------------------
Write-Step "Verificando invariante SaldoPuntos == ledger"

$invariantQuery = @"
SET NOCOUNT ON;
SELECT COUNT(*)
FROM dbo.Clientes AS c
WHERE c.Email = N'beto@laceleste.com'
  AND c.SaldoPuntos <> ISNULL((
        SELECT SUM(CASE WHEN m.Tipo = 1 THEN m.Cantidad ELSE -m.Cantidad END)
        FROM dbo.MovimientosPuntos AS m
        WHERE m.ClienteId = c.Id), 0);
"@

$mismatchText = (Invoke-SqlcmdInContainer -Query $invariantQuery).Trim()
$mismatch     = -1

foreach ($line in ($mismatchText -split "`r?`n")) {
    $candidate = $line.Trim()
    if ($candidate.Length -gt 0 -and [int]::TryParse($candidate, [ref]$mismatch)) {
        break
    }
}

if ($mismatch -lt 0) {
    Stop-Seed "No se pudo leer el resultado de la verificacion del ledger." $mismatchText
}

if ($mismatch -ne 0) {
    Stop-Seed "Se detectaron $mismatch clientes de demo con SaldoPuntos distinto de la suma del ledger."
}

Write-Detail "OK: saldo de beto@laceleste.com coincide con su ledger"

Write-Host ''
Write-Host 'Seed de demo aplicado.' -ForegroundColor Green
Write-Host ''
Write-Host 'Credenciales de demo:'
Write-Host '  ana@laceleste.com   / Secreta123   (Staff, activa)'
Write-Host '  beto@laceleste.com  / Secreta123   (Cliente, activo, 999 puntos)'
Write-Host ''
Write-Host 'Premios: Descuento (300 pts, stock 5), Alfajor (150 pts, stock 0), Cafe (inactivo)'
Write-Host 'Cupones: BIENVENIDA (disponible), VENCIDO (vencido), USADO (usado)'

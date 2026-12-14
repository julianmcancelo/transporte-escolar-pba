[CmdletBinding()]
param(
    [string]$Profile = "GestionAWS",
    [string]$Region = "us-east-2",
    [string]$FunctionName = "transporte-escolar-web",
    [string]$TableName = "TransporteEscolar",
    [string]$RoleName = "transporte-escolar-lambda-role",
    [string]$ResendApiKey = "",
    [string]$ResendFrom = ""
)

$ErrorActionPreference = "Stop"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$csproj = Join-Path $repoRoot "src\TransporteEscolar.Web\TransporteEscolar.Web.csproj"
$publishDir = Join-Path $repoRoot "publish-lambda"
$zipPath = Join-Path $repoRoot "lambda-package.zip"
$logGroupName = "/aws/lambda/$FunctionName"

$dotnet = Join-Path $env:LOCALAPPDATA "Microsoft\dotnet\dotnet.exe"
if (-not (Test-Path $dotnet)) { $dotnet = "C:\Users\jcanc\AppData\Local\Microsoft\dotnet\dotnet.exe" }
if (-not (Test-Path $dotnet)) { $dotnet = "dotnet" }

$aws = "C:\Program Files\Amazon\AWSCLIV2\aws.exe"
if (-not (Test-Path $aws)) { $aws = "aws" }

function Invoke-AwsRaw {
    param([string[]]$Arguments)
    $prev = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    try {
        $output = & $aws @Arguments 2>&1
        $code = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $prev
    }
    return [pscustomobject]@{
        ExitCode = $code
        Output = ($output | ForEach-Object { $_.ToString() }) -join "`n"
    }
}

function Invoke-AwsChecked {
    param([string[]]$Arguments, [string]$Contexto)
    $res = Invoke-AwsRaw -Arguments $Arguments
    if ($res.ExitCode -ne 0) {
        throw "Error en AWS ($Contexto): $($res.Output)"
    }
    return $res.Output
}

Write-Host "1/6 Publicando TransporteEscolar.Web (.NET 9 linux-arm64 self-contained)..." -ForegroundColor Cyan
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }

& $dotnet publish $csproj -c Release -r linux-arm64 --self-contained true -p:PublishReadyToRun=false -o $publishDir
if ($LASTEXITCODE -ne 0) {
    throw "Falló dotnet publish."
}

$totalBytes = (Get-ChildItem -Path $publishDir -Recurse -File | Measure-Object -Property Length -Sum).Sum
$totalMb = [math]::Round($totalBytes / 1MB, 2)
Write-Host "   Tamaño descomprimido: $totalMb MB (límite Lambda zip: 250 MB)"
if ($totalBytes -ge 250MB) {
    throw "El paquete descomprimido ($totalMb MB) supera el límite de 250 MB de AWS Lambda."
}

Write-Host "2/6 Generando bootstrap Unix LF y empaquetando lambda-package.zip con permisos Unix..." -ForegroundColor Cyan
$bootstrapContent = @'
#!/bin/sh
exec ./TransporteEscolar.Web "$@"
'@.Replace("`r`n", "`n") + "`n"
$bootstrapPath = Join-Path $publishDir "bootstrap"
[System.IO.File]::WriteAllText($bootstrapPath, $bootstrapContent, [System.Text.UTF8Encoding]::new($false))

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$permExec = ([Convert]::ToInt32("100755", 8)) -shl 16
$permFile = ([Convert]::ToInt32("100644", 8)) -shl 16

$zipStream = [System.IO.File]::Open($zipPath, [System.IO.FileMode]::Create)
try {
    $archive = [System.IO.Compression.ZipArchive]::new($zipStream, [System.IO.Compression.ZipArchiveMode]::Create, $false)
    try {
        $archivos = Get-ChildItem -Path $publishDir -Recurse -File
        foreach ($archivo in $archivos) {
            $rel = $archivo.FullName.Substring($publishDir.Length).TrimStart('\', '/').Replace('\', '/')
            $entry = $archive.CreateEntry($rel, [System.IO.Compression.CompressionLevel]::Optimal)
            $nombre = $archivo.Name
            if ($rel -eq "bootstrap" -or $rel -eq "TransporteEscolar.Web" -or $nombre.EndsWith(".so")) {
                $entry.ExternalAttributes = $permExec
            }
            else {
                $entry.ExternalAttributes = $permFile
            }

            $entryStream = $entry.Open()
            try {
                $fileStream = [System.IO.File]::OpenRead($archivo.FullName)
                try {
                    $fileStream.CopyTo($entryStream)
                }
                finally {
                    $fileStream.Dispose()
                }
            }
            finally {
                $entryStream.Dispose()
            }
        }
    }
    finally {
        $archive.Dispose()
    }
}
finally {
    $zipStream.Dispose()
}

$zipBytes = (Get-Item $zipPath).Length
$zipMb = [math]::Round($zipBytes / 1MB, 2)
Write-Host "   Paquete ZIP generado: $zipMb MB ($zipPath)"

$accountId = (Invoke-AwsChecked -Arguments @("sts", "get-caller-identity", "--profile", $Profile, "--query", "Account", "--output", "text") -Contexto "sts get-caller-identity").Trim()
$resolucionesBucket = "transporte-escolar-resoluciones-$accountId-$Region"
Write-Host "3/6 Verificando recursos Always Free en $Region (proyecto $accountId)..." -ForegroundColor Cyan

# Bucket S3 privado para PDFs de resoluciones (Block Public Access + SSE-S3)
$s3Check = Invoke-AwsRaw -Arguments @("s3api", "head-bucket", "--bucket", $resolucionesBucket, "--region", $Region, "--profile", $Profile)
if ($s3Check.ExitCode -ne 0) {
    Write-Host "   Creando bucket S3 privado '$resolucionesBucket' en $Region..."
    Invoke-AwsChecked -Arguments @("s3api", "create-bucket", "--bucket", $resolucionesBucket, "--region", $Region, "--create-bucket-configuration", "LocationConstraint=$Region", "--profile", $Profile) -Contexto "s3 create-bucket resoluciones" | Out-Null
    Invoke-AwsChecked -Arguments @("s3api", "put-public-access-block", "--bucket", $resolucionesBucket, "--public-access-block-configuration", "BlockPublicAcls=true,IgnorePublicAcls=true,BlockPublicPolicy=true,RestrictPublicBuckets=true", "--region", $Region, "--profile", $Profile) -Contexto "s3 block public access" | Out-Null
}

# Tabla DynamoDB (Standard, Provisioned 20 RCU / 20 WCU, dentro de los 25 RCU/WCU Always Free)
$tblCheck = Invoke-AwsRaw -Arguments @("dynamodb", "describe-table", "--table-name", $TableName, "--region", $Region, "--profile", $Profile)
if ($tblCheck.ExitCode -ne 0) {
    Write-Host "   Creando tabla DynamoDB '$TableName' (20 RCU / 20 WCU, Always Free)..."
    Invoke-AwsChecked -Arguments @(
        "dynamodb", "create-table",
        "--table-name", $TableName,
        "--attribute-definitions", "AttributeName=PK,AttributeType=S", "AttributeName=SK,AttributeType=S",
        "--key-schema", "AttributeName=PK,KeyType=HASH", "AttributeName=SK,KeyType=RANGE",
        "--provisioned-throughput", "ReadCapacityUnits=20,WriteCapacityUnits=20",
        "--table-class", "STANDARD",
        "--region", $Region,
        "--profile", $Profile
    ) -Contexto "dynamodb create-table" | Out-Null

    Invoke-AwsChecked -Arguments @("dynamodb", "wait", "table-exists", "--table-name", $TableName, "--region", $Region, "--profile", $Profile) -Contexto "dynamodb wait table-exists" | Out-Null
}
else {
    Write-Host "   Tabla DynamoDB '$TableName' ya existe."
}

# Log Group con retención de 7 días (Always Free 5 GB/mes)
$lgRes = Invoke-AwsRaw -Arguments @("logs", "create-log-group", "--log-group-name", $logGroupName, "--region", $Region, "--profile", $Profile)
if ($lgRes.ExitCode -ne 0 -and $lgRes.Output -notmatch "ResourceAlreadyExistsException") {
    throw "Error creando Log Group '$logGroupName': $($lgRes.Output)"
}
Invoke-AwsChecked -Arguments @("logs", "put-retention-policy", "--log-group-name", $logGroupName, "--retention-in-days", "7", "--region", $Region, "--profile", $Profile) -Contexto "logs put-retention-policy" | Out-Null

# Rol IAM con política de mínimo privilegio
$tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("te-aws-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $tempDir -Force | Out-Null

try {
    $trustPath = Join-Path $tempDir "trust.json"
    $policyPath = Join-Path $tempDir "policy.json"
    $envPath = Join-Path $tempDir "env.json"

    $trustJson = @{
        Version = "2012-10-17"
        Statement = @(
            @{
                Effect = "Allow"
                Principal = @{ Service = "lambda.amazonaws.com" }
                Action = "sts:AssumeRole"
            }
        )
    } | ConvertTo-Json -Depth 5
    [System.IO.File]::WriteAllText($trustPath, $trustJson, [System.Text.UTF8Encoding]::new($false))

    $policyJson = @{
        Version = "2012-10-17"
        Statement = @(
            @{
                Sid = "DynamoDbTablaTransporteEscolar"
                Effect = "Allow"
                Action = @(
                    "dynamodb:GetItem",
                    "dynamodb:PutItem",
                    "dynamodb:UpdateItem",
                    "dynamodb:Query",
                    "dynamodb:BatchWriteItem",
                    "dynamodb:BatchGetItem"
                )
                Resource = "arn:aws:dynamodb:${Region}:${accountId}:table/${TableName}"
            },
            @{
                Sid = "CloudWatchLogsTransporteEscolar"
                Effect = "Allow"
                Action = @(
                    "logs:CreateLogStream",
                    "logs:PutLogEvents"
                )
                Resource = "arn:aws:logs:${Region}:${accountId}:log-group:${logGroupName}:*"
            },
            @{
                Sid = "S3ResolucionesPdf"
                Effect = "Allow"
                Action = @(
                    "s3:GetObject",
                    "s3:PutObject"
                )
                Resource = "arn:aws:s3:::${resolucionesBucket}/resoluciones/*"
            }
        )
    } | ConvertTo-Json -Depth 5
    [System.IO.File]::WriteAllText($policyPath, $policyJson, [System.Text.UTF8Encoding]::new($false))

    $jwtSigningKey = $null
    $existingKeyRes = Invoke-AwsRaw -Arguments @(
        "lambda", "get-function-configuration",
        "--function-name", $FunctionName,
        "--region", $Region,
        "--profile", $Profile,
        "--query", "Environment.Variables.JWT_SIGNING_KEY",
        "--output", "text"
    )
    if ($existingKeyRes.ExitCode -eq 0) {
        $candidateKey = $existingKeyRes.Output.Trim()
        if (-not [string]::IsNullOrWhiteSpace($candidateKey) -and $candidateKey -ne "None") {
            $jwtSigningKey = $candidateKey
            Write-Host "   Reutilizando JWT_SIGNING_KEY existente en Lambda."
        }
    }
    if ([string]::IsNullOrWhiteSpace($jwtSigningKey)) {
        $keyBytes = [byte[]]::new(32)
        $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
        try {
            $rng.GetBytes($keyBytes)
        }
        finally {
            $rng.Dispose()
        }
        $jwtSigningKey = [System.BitConverter]::ToString($keyBytes).Replace("-", "").ToLowerInvariant()
        Write-Host "   Generada nueva JWT_SIGNING_KEY (64 caracteres hex) para Lambda."
    }

    $resendKeyFinal = $ResendApiKey.Trim()
    if ([string]::IsNullOrWhiteSpace($resendKeyFinal)) {
        $existingResend = Invoke-AwsRaw -Arguments @(
            "lambda", "get-function-configuration",
            "--function-name", $FunctionName,
            "--region", $Region,
            "--profile", $Profile,
            "--query", "Environment.Variables.RESEND_API_KEY",
            "--output", "text"
        )
        if ($existingResend.ExitCode -eq 0) {
            $cand = $existingResend.Output.Trim()
            if (-not [string]::IsNullOrWhiteSpace($cand) -and $cand -ne "None") {
                $resendKeyFinal = $cand
                Write-Host "   Reutilizando RESEND_API_KEY existente en Lambda."
            }
        }
    }

    $resendFromFinal = $ResendFrom.Trim()
    if ([string]::IsNullOrWhiteSpace($resendFromFinal)) {
        $existingFrom = Invoke-AwsRaw -Arguments @(
            "lambda", "get-function-configuration",
            "--function-name", $FunctionName,
            "--region", $Region,
            "--profile", $Profile,
            "--query", "Environment.Variables.RESEND_FROM",
            "--output", "text"
        )
        if ($existingFrom.ExitCode -eq 0) {
            $candFrom = $existingFrom.Output.Trim()
            if (-not [string]::IsNullOrWhiteSpace($candFrom) -and $candFrom -ne "None") {
                $resendFromFinal = $candFrom
            }
        }
    }

    $envVars = @{
        ASPNETCORE_ENVIRONMENT = "Production"
        DYNAMODB_TABLE = $TableName
        DOTNET_SYSTEM_GLOBALIZATION_INVARIANT = "1"
        DOTNET_SYSTEM_GLOBALIZATION_PREDEFINED_CULTURES_ONLY = "false"
        TZ = "America/Argentina/Buenos_Aires"
        JWT_SIGNING_KEY = $jwtSigningKey
        RESOLUCIONES_S3_BUCKET = $resolucionesBucket
        PUBLIC_BASE_HOST = "transporte.juliancancelo.com.ar"
    }
    if (-not [string]::IsNullOrWhiteSpace($resendKeyFinal)) {
        $envVars["RESEND_API_KEY"] = $resendKeyFinal
        $envVars["RESEND_FROM"] = if ([string]::IsNullOrWhiteSpace($resendFromFinal)) { "Transporte Escolar <onboarding@resend.dev>" } else { $resendFromFinal }
    }

    $envJson = @{
        Variables = $envVars
    } | ConvertTo-Json -Depth 5
    [System.IO.File]::WriteAllText($envPath, $envJson, [System.Text.UTF8Encoding]::new($false))

    $roleCheck = Invoke-AwsRaw -Arguments @("iam", "get-role", "--role-name", $RoleName, "--profile", $Profile)
    $rolRecienCreado = $false
    if ($roleCheck.ExitCode -ne 0) {
        Write-Host "   Creando rol IAM '$RoleName'..."
        Invoke-AwsChecked -Arguments @("iam", "create-role", "--role-name", $RoleName, "--assume-role-policy-document", "file://$trustPath", "--profile", $Profile) -Contexto "iam create-role" | Out-Null
        $rolRecienCreado = $true
    }

    Invoke-AwsChecked -Arguments @("iam", "put-role-policy", "--role-name", $RoleName, "--policy-name", "TransporteEscolarMinPrivilege", "--policy-document", "file://$policyPath", "--profile", $Profile) -Contexto "iam put-role-policy" | Out-Null
    $roleArn = (Invoke-AwsChecked -Arguments @("iam", "get-role", "--role-name", $RoleName, "--profile", $Profile, "--query", "Role.Arn", "--output", "text") -Contexto "iam get-role").Trim()

    if ($rolRecienCreado) {
        Write-Host "   Esperando propagación IAM (10s)..."
        Start-Sleep -Seconds 10
    }

    Write-Host "4/6 Desplegando código en AWS Lambda ($FunctionName, arm64, provided.al2023)..." -ForegroundColor Cyan
    $tempBucket = $null
    $s3Key = "lambda-package.zip"
    $usaS3 = $zipBytes -gt 52428800

    try {
        if ($usaS3) {
            $tempBucket = "te-deploy-$accountId-$Region-$(Get-Date -Format 'yyyyMMddHHmmss')"
            Write-Host "   ZIP > 50 MB ($zipMb MB): usando bucket S3 temporal '$tempBucket' en $Region..."
            Invoke-AwsChecked -Arguments @("s3api", "create-bucket", "--bucket", $tempBucket, "--region", $Region, "--create-bucket-configuration", "LocationConstraint=$Region", "--profile", $Profile) -Contexto "s3 create-bucket" | Out-Null
            Invoke-AwsChecked -Arguments @("s3", "cp", $zipPath, "s3://$tempBucket/$s3Key", "--region", $Region, "--profile", $Profile) -Contexto "s3 cp" | Out-Null
        }

        $fnCheck = Invoke-AwsRaw -Arguments @("lambda", "get-function", "--function-name", $FunctionName, "--region", $Region, "--profile", $Profile)
        if ($fnCheck.ExitCode -ne 0) {
            for ($intento = 1; $intento -le 5; $intento++) {
                $createArgs = @(
                    "lambda", "create-function",
                    "--function-name", $FunctionName,
                    "--runtime", "provided.al2023",
                    "--architectures", "arm64",
                    "--role", $roleArn,
                    "--handler", "TransporteEscolar.Web",
                    "--memory-size", "512",
                    "--timeout", "60",
                    "--environment", "file://$envPath",
                    "--region", $Region,
                    "--profile", $Profile
                )
                if ($usaS3) {
                    $createArgs += @("--code", "S3Bucket=$tempBucket,S3Key=$s3Key")
                }
                else {
                    $createArgs += @("--zip-file", "fileb://$zipPath")
                }

                $createRes = Invoke-AwsRaw -Arguments $createArgs
                if ($createRes.ExitCode -eq 0) {
                    break
                }
                if ($createRes.Output -match "cannot be assumed by Lambda" -and $intento -lt 5) {
                    Write-Host "   Esperando propagación del rol IAM (intento $intento/5)..."
                    Start-Sleep -Seconds 6
                    continue
                }
                throw "Error creando función Lambda: $($createRes.Output)"
            }

            Invoke-AwsChecked -Arguments @("lambda", "wait", "function-active-v2", "--function-name", $FunctionName, "--region", $Region, "--profile", $Profile) -Contexto "wait function-active-v2" | Out-Null
        }
        else {
            if ($usaS3) {
                Invoke-AwsChecked -Arguments @("lambda", "update-function-code", "--function-name", $FunctionName, "--s3-bucket", $tempBucket, "--s3-key", $s3Key, "--region", $Region, "--profile", $Profile) -Contexto "update-function-code" | Out-Null
            }
            else {
                Invoke-AwsChecked -Arguments @("lambda", "update-function-code", "--function-name", $FunctionName, "--zip-file", "fileb://$zipPath", "--region", $Region, "--profile", $Profile) -Contexto "update-function-code" | Out-Null
            }

            Invoke-AwsChecked -Arguments @("lambda", "wait", "function-updated-v2", "--function-name", $FunctionName, "--region", $Region, "--profile", $Profile) -Contexto "wait function-updated-v2 code" | Out-Null

            Invoke-AwsChecked -Arguments @(
                "lambda", "update-function-configuration",
                "--function-name", $FunctionName,
                "--runtime", "provided.al2023",
                "--role", $roleArn,
                "--handler", "TransporteEscolar.Web",
                "--memory-size", "512",
                "--timeout", "60",
                "--environment", "file://$envPath",
                "--region", $Region,
                "--profile", $Profile
            ) -Contexto "update-function-configuration" | Out-Null

            Invoke-AwsChecked -Arguments @("lambda", "wait", "function-updated-v2", "--function-name", $FunctionName, "--region", $Region, "--profile", $Profile) -Contexto "wait function-updated-v2 config" | Out-Null
        }
    }
    finally {
        if ($tempBucket) {
            Write-Host "   Limpiando bucket S3 temporal '$tempBucket'..."
            Invoke-AwsRaw -Arguments @("s3", "rm", "s3://$tempBucket/$s3Key", "--region", $Region, "--profile", $Profile) | Out-Null
            Invoke-AwsRaw -Arguments @("s3api", "delete-bucket", "--bucket", $tempBucket, "--region", $Region, "--profile", $Profile) | Out-Null
        }
    }

    Write-Host "5/6 Configurando Lambda Function URL pública HTTPS..." -ForegroundColor Cyan
    $furlCheck = Invoke-AwsRaw -Arguments @("lambda", "get-function-url-config", "--function-name", $FunctionName, "--region", $Region, "--profile", $Profile)
    if ($furlCheck.ExitCode -ne 0) {
        Invoke-AwsChecked -Arguments @("lambda", "create-function-url-config", "--function-name", $FunctionName, "--auth-type", "NONE", "--invoke-mode", "BUFFERED", "--region", $Region, "--profile", $Profile) -Contexto "create-function-url-config" | Out-Null
    }

    $perm1 = Invoke-AwsRaw -Arguments @("lambda", "add-permission", "--function-name", $FunctionName, "--statement-id", "FunctionUrlPublicAccess", "--action", "lambda:InvokeFunctionUrl", "--principal", "*", "--function-url-auth-type", "NONE", "--region", $Region, "--profile", $Profile)
    if ($perm1.ExitCode -ne 0 -and $perm1.Output -notmatch "ResourceConflictException") {
        throw "Error asignando permiso FunctionUrlPublicAccess: $($perm1.Output)"
    }

    $perm2 = Invoke-AwsRaw -Arguments @("lambda", "add-permission", "--function-name", $FunctionName, "--statement-id", "FunctionUrlInvokeFunctionPublicAccess", "--action", "lambda:InvokeFunction", "--principal", "*", "--invoked-via-function-url", "--region", $Region, "--profile", $Profile)
    if ($perm2.ExitCode -ne 0 -and $perm2.Output -notmatch "ResourceConflictException" -and $perm2.Output -notmatch "Unknown options") {
        Write-Warning "Aviso opcional en permiso invoked-via-function-url: $($perm2.Output)"
    }

    $functionUrl = (Invoke-AwsChecked -Arguments @("lambda", "get-function-url-config", "--function-name", $FunctionName, "--region", $Region, "--profile", $Profile, "--query", "FunctionUrl", "--output", "text") -Contexto "get-function-url-config").Trim()

    Write-Host "6/6 Despliegue completado en $Region." -ForegroundColor Green
    Write-Host "URL Pública HTTPS: $functionUrl" -ForegroundColor Yellow
}
finally {
    if (Test-Path $tempDir) { Remove-Item $tempDir -Recurse -Force -ErrorAction SilentlyContinue }
}

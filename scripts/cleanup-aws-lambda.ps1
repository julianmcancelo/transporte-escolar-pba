[CmdletBinding()]
param(
    [string]$Profile = "GestionAWS",
    [string]$Region = "us-east-2",
    [string]$FunctionName = "transporte-escolar-web",
    [string]$TableName = "TransporteEscolar",
    [string]$RoleName = "transporte-escolar-lambda-role"
)

$ErrorActionPreference = "Stop"

$aws = "C:\Program Files\Amazon\AWSCLIV2\aws.exe"
if (-not (Test-Path $aws)) { $aws = "aws" }

function Invoke-AwsIgnoreNotFound {
    param([string[]]$Arguments, [string]$Label)
    $prev = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    try {
        $output = & $aws @Arguments 2>&1
        $code = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $prev
    }

    if ($code -eq 0) {
        Write-Host "[OK] Eliminado: $Label" -ForegroundColor Green
    }
    else {
        $txt = ($output | ForEach-Object { $_.ToString() }) -join "`n"
        if ($txt -match "ResourceNotFoundException|NoSuchEntity|NotFound") {
            Write-Host "[OMITIDO] No existe: $Label" -ForegroundColor DarkGray
        }
        else {
            Write-Warning "[AVISO] No se pudo eliminar $Label : $txt"
        }
    }
}

Write-Host "Limpiando recursos de TransporteEscolar en $Region (perfil $Profile)..." -ForegroundColor Cyan

Invoke-AwsIgnoreNotFound -Arguments @("lambda", "delete-function-url-config", "--function-name", $FunctionName, "--region", $Region, "--profile", $Profile) -Label "Lambda Function URL ($FunctionName)"
Invoke-AwsIgnoreNotFound -Arguments @("lambda", "delete-function", "--function-name", $FunctionName, "--region", $Region, "--profile", $Profile) -Label "Función Lambda ($FunctionName)"
Invoke-AwsIgnoreNotFound -Arguments @("dynamodb", "delete-table", "--table-name", $TableName, "--region", $Region, "--profile", $Profile) -Label "Tabla DynamoDB ($TableName)"
Invoke-AwsIgnoreNotFound -Arguments @("logs", "delete-log-group", "--log-group-name", "/aws/lambda/$FunctionName", "--region", $Region, "--profile", $Profile) -Label "Log Group (/aws/lambda/$FunctionName)"
Invoke-AwsIgnoreNotFound -Arguments @("iam", "delete-role-policy", "--role-name", $RoleName, "--policy-name", "TransporteEscolarMinPrivilege", "--profile", $Profile) -Label "Política IAM inline (TransporteEscolarMinPrivilege)"
Invoke-AwsIgnoreNotFound -Arguments @("iam", "delete-role", "--role-name", $RoleName, "--profile", $Profile) -Label "Rol IAM ($RoleName)"

Write-Host "Limpieza finalizada." -ForegroundColor Green

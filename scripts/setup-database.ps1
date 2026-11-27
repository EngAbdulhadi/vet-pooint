<#
 VET POOINT - veritabani kurulumu (PowerShell)
 Kullanim (repo kokunden):
   .\scripts\setup-database.ps1 -PgPassword "postgres_sifreniz"
   .\scripts\setup-database.ps1 -PgPassword "..." -RestoreFromCore   # business_core_dev verisini de kopyalar
 Gereken: PostgreSQL, .NET SDK 10, dotnet-ef (dotnet tool install --global dotnet-ef)
#>
param(
    [string]$PgHost = "localhost",
    [int]$PgPort = 5432,
    [string]$PgUser = "postgres",
    [Parameter(Mandatory = $true)][string]$PgPassword,
    [string]$Database = "vet_pooint",
    [string]$CoreDatabase = "business_core_dev",
    [switch]$RestoreFromCore
)
$ErrorActionPreference = "Stop"

if (-not (Get-Command psql -ErrorAction SilentlyContinue)) {
    $pg = Get-ChildItem "C:\Program Files\PostgreSQL" -Directory -ErrorAction SilentlyContinue | Sort-Object Name -Descending |
        ForEach-Object { Join-Path $_.FullName "bin" } | Where-Object { Test-Path (Join-Path $_ "psql.exe") } | Select-Object -First 1
    if (-not $pg) { throw "PostgreSQL bin klasoru bulunamadi. psql.exe'nin bulundugu klasoru PATH'e ekleyin." }
    $env:Path = "$pg;$env:Path"
    Write-Host "PostgreSQL bulundu: $pg"
}
$root = Split-Path -Parent $PSScriptRoot
$web = Join-Path $root "src\VetPooint.Web"
$infra = Join-Path $root "src\BusinessCore.Infrastructure"
$env:PGPASSWORD = $PgPassword

Write-Host "1) '$Database' veritabani olusturuluyor (varsa atlanir)..."
$exists = & psql -h $PgHost -p $PgPort -U $PgUser -tAc "SELECT 1 FROM pg_database WHERE datname='$Database'"
if ($exists -ne "1") { & createdb -h $PgHost -p $PgPort -U $PgUser $Database }

if ($RestoreFromCore) {
    Write-Host "2) '$CoreDatabase' icerigi '$Database' icine kopyalaniyor..."
    $dump = Join-Path $env:TEMP "core.dump"
    & pg_dump -h $PgHost -p $PgPort -U $PgUser -Fc -f $dump $CoreDatabase
    & pg_restore -h $PgHost -p $PgPort -U $PgUser -d $Database --clean --if-exists --no-owner $dump
    Remove-Item $dump
} else {
    Write-Host "2) Veri kopyalanmadi (sema migration ile olusacak). Cekirdek verisini de istiyorsaniz -RestoreFromCore kullanin."
}

Write-Host "3) Baglanti bilgisi User Secrets'a yaziliyor (Git'e girmez)..."
$conn = "Host=$PgHost;Port=$PgPort;Database=$Database;Username=$PgUser;Password=$PgPassword"
& dotnet user-secrets set "ConnectionStrings:BusinessCore" $conn --project $web

$migrations = Join-Path $infra "Persistence\Migrations"
$hasVet = Select-String -Path (Join-Path $migrations "*.cs") -Pattern "AddVeterinaryProduct" -Quiet
if (-not $hasVet) {
    Write-Host "4) Veteriner tablolari icin migration uretiliyor..."
    & dotnet ef migrations add AddVeterinaryProduct --project $infra --startup-project $web
}
Write-Host "5) Migration'lar uygulaniyor..."
& dotnet ef database update --project $infra --startup-project $web

Write-Host "6) lock_active_business fonksiyonu olusturuluyor..."
$env:PGPASSWORD = $PgPassword
& psql -h $PgHost -p $PgPort -U $PgUser -d $Database -v ON_ERROR_STOP=1 -f (Join-Path $PSScriptRoot "create-lock-function.sql")

Write-Host "`nHazir. Calistirmak icin: dotnet run --project src\VetPooint.Web --launch-profile https"
Write-Host "Adres: https://localhost:7100  (demo hesaplar: admin@/elif@/ayse@vetpooint.example, sifre Demo123!)"

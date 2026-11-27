<#
 VET POOINT - splits the current working tree into logical local commits.
 Run from anywhere inside the repo:   .\scripts\create-commit-history.ps1
 Safety: never pushes, never resets/cleans/amends, uses your local git identity,
 creates a backup branch first, stops on the first error.
#>
$ErrorActionPreference = "Stop"

function Run-Git { & git.exe @args; if ($LASTEXITCODE -ne 0) { throw "git $($args -join ' ') failed" } }

$root = (& git.exe rev-parse --show-toplevel).Trim()
if (-not $root) { throw "Not inside a git repository." }
Set-Location $root

$branch = (& git.exe rev-parse --abbrev-ref HEAD).Trim()
if ($branch -ne "main") { throw "Expected branch 'main' but on '$branch'." }

$first = (& git.exe rev-list --max-parents=0 HEAD).Trim()
if (-not $first.StartsWith("78694a7")) { throw "Initial commit is not 78694a7 (found $first)." }
if ((& git.exe rev-list --count HEAD).Trim() -ne "1") { throw "History already has more than the initial commit. Aborting." }

$name = (& git.exe config user.name); $mail = (& git.exe config user.email)
if (-not $name -or -not $mail) { throw "Set your identity first: git config user.name `"Your Name`"; git config user.email you@example.com" }
Write-Host "Committing as: $name <$mail>"

if (Test-Path ".git/index.lock") { throw ".git/index.lock exists - remove it first." }
if (& git.exe diff --cached --name-only) { throw "Something is already staged. Unstage it first." }

# Safety net: refuse to commit anything that looks like a secret.
$bad = & git.exe ls-files -o -m --exclude-standard | Where-Object { $_ -match '(^|/)(\.env|secrets\.json)$|\.(pfx|pem|key)$|/(bin|obj)/' }
if ($bad) { throw "Refusing: suspicious files present: $($bad -join ', ')" }

Run-Git branch backup/before-commit-history
Write-Host "Backup branch created: backup/before-commit-history"

$trailer = "`n`nCo-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`nClaude-Session: https://claude.ai/code/session_012QUp27jbrWDXXt675VtxWo"

function Step([string]$msg, [string[]]$paths) {
    Run-Git add -A -- @paths
    if (-not (& git.exe diff --cached --name-only)) { throw "Nothing staged for: $msg" }
    $n = (& git.exe diff --cached --name-only | Measure-Object).Count
    Run-Git commit -q -m ($msg + $trailer)
    Write-Host ("OK  [{0,3} files] {1}" -f $n, ($msg -split "`n")[0])
}

Step "chore: add .gitignore, global.json and BusinessCore design docs" @(
    ".gitignore", "global.json", "docs/core")

Step "feat(domain): BusinessCore domain entities (business, catalog, staff, scheduling, appointments, audit)" @(
    "src/BusinessCore.Domain", ":(exclude)src/BusinessCore.Domain/Veterinary")

Step "feat(application): service contracts for identity, memberships, catalog, scheduling and appointments" @(
    "src/BusinessCore.Application")

Step "feat(domain): veterinary entities (pets and vaccine records)" @(
    "src/BusinessCore.Domain/Veterinary")

Step "feat(infrastructure): EF Core DbContext, identity, entity configurations and persistence services" @(
    "src/BusinessCore.Infrastructure", ":(exclude)src/BusinessCore.Infrastructure/Persistence/Migrations")

Step "feat(db): EF Core migrations and database setup scripts" @(
    "src/BusinessCore.Infrastructure/Persistence/Migrations", "scripts")

Step "feat(web): VetPooint.Web foundation - config, models, services, demo seed data" @(
    "src/VetPooint.Web/VetPooint.Web.csproj", "src/VetPooint.Web/appsettings.json",
    "src/VetPooint.Web/appsettings.Development.json", "src/VetPooint.Web/Properties",
    "src/VetPooint.Web/Models", "src/VetPooint.Web/Services", "src/VetPooint.Web/Infrastructure")

Step "feat(api): REST API controllers and MCP server (6 tools)" @(
    "src/VetPooint.Web/Controllers/Api", "src/VetPooint.Web/Mcp")

Step "feat(web): MVC controllers, Razor views, responsive UI, TR/EN localization and app startup" @(
    "src/VetPooint.Web")

Step "docs: solution file, requirements and README with setup and run guide" @(
    "VetPooint.slnx", "README.md", "docs/requirements.md")

Write-Host ""
Run-Git log --oneline --stat --no-decorate
Write-Host ""
Run-Git status --short
Write-Host "`nDone. Nothing was pushed. When ready:  git push origin main"


param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug"
)

$ErrorActionPreference = "Stop"

Push-Location $PSScriptRoot

try {
    Write-Host "`n=== ARCANUM ASCENDANT VALIDATION ===" `
        -ForegroundColor Cyan

    Write-Host "Configuration: $Configuration"

    Write-Host "`n=== GIT DIFF CHECK ===" `
        -ForegroundColor Cyan

    git diff --check

    if ($LASTEXITCODE -ne 0) {
        throw "Git diff validation failed."
    }

    Write-Host "`n=== BUILD ===" `
        -ForegroundColor Cyan

    dotnet build .\ArcanumAscendant.sln `
        --configuration $Configuration

    if ($LASTEXITCODE -ne 0) {
        throw "Solution build failed."
    }

    Write-Host "`n=== TESTS ===" `
        -ForegroundColor Cyan

    dotnet test `
        .\ArcanumAscendant.Tests\ArcanumAscendant.Tests.csproj `
        --configuration $Configuration `
        --no-build `
        --no-restore

    if ($LASTEXITCODE -ne 0) {
        throw "Automated tests failed."
    }

    Write-Host "`n=== ASSEMBLY VALIDATION ===" `
        -ForegroundColor Cyan

    $OutputDirectory = Join-Path `
        $PSScriptRoot `
        "ArcanumAscendant\bin\$Configuration\Mods\mod"

    $RequiredAssemblies = @(
        "ArcanumAscendant.dll",
        "ArcanumAscendant.Core.dll"
    )

    foreach ($Assembly in $RequiredAssemblies) {
        $AssemblyPath = Join-Path `
            $OutputDirectory $Assembly

        if (-not (Test-Path `
            -LiteralPath $AssemblyPath `
            -PathType Leaf)) {
            throw "Missing assembly: $Assembly"
        }

        Write-Host "PASS: $Assembly" `
            -ForegroundColor Green
    }

    Write-Host "`n=== ALL VALIDATIONS PASSED ===" `
        -ForegroundColor Green
}
finally {
    Pop-Location
}

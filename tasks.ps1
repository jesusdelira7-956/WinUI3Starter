[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [ValidateSet("verify", "build", "publish", "run", "lint", "clean")]
    [string]$Task = "verify"
)

$ErrorActionPreference = "Stop"

$hasGlobalDotnet10 = Test-Path "C:\Program Files\dotnet\sdk\10.*"
if (-not $hasGlobalDotnet10) {
    $userDotnet = Join-Path $env:LOCALAPPDATA "Microsoft\dotnet"
    if (Test-Path (Join-Path $userDotnet "dotnet.exe")) {
        $env:DOTNET_ROOT = $userDotnet
        if ($env:Path -notlike "$userDotnet*") {
            $env:Path = "$userDotnet;$env:Path"
        }
    }
}

switch ($Task) {
    "verify" {
        pwsh -File .\scripts\verify-winui.ps1
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }
    "build" {
        if (-not $IsWindows -and $env:OS -ne "Windows_NT") {
            Write-Warning "Non-Windows host detected: running dotnet restore only (WinUI XAML compiler requires Windows)."
            dotnet restore .\src\WinUI3Starter.csproj -r win-x64
            if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
        } else {
            dotnet build .\src\WinUI3Starter.csproj -c Release -r win-x64 -p:PublishAot=true -p:EnableTrimAnalyzer=true
            if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
        }
    }
    "publish" {
        if (-not $IsWindows -and $env:OS -ne "Windows_NT") {
            Write-Warning "Non-Windows host detected: Native AOT WinUI 3 publish requires Windows."
            exit 0
        }
        dotnet publish .\src\WinUI3Starter.csproj -c Release -r win-x64 -p:PublishAot=true
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }
    "run" {
        if (-not $IsWindows -and $env:OS -ne "Windows_NT") {
            Write-Warning "Non-Windows host detected: WinUI 3 execution requires Windows 11."
            exit 0
        }
        winapp run .\src\WinUI3Starter.csproj -c Release -r win-x64 --devtools off --detach
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }
    "lint" {
        Get-ChildItem -Path .\src -Include *.xaml,*.cs -Recurse | ForEach-Object {
            $text = Get-Content $_.FullName -Raw
            if ($_.Extension -eq ".xaml" -and $text -match '\{Binding\b') {
                throw "Guardrail Violation in $($_.FullName): Replace {Binding} with compiled {x:Bind}."
            }
        }
        Write-Host "Static XAML/C# guardrail check passed." -ForegroundColor Green
    }
    "clean" {
        Remove-Item -Path .\src\bin, .\src\obj, .\artifacts -Recurse -Force -ErrorAction SilentlyContinue
        Write-Host "Cleaned build and trace artifacts." -ForegroundColor Green
    }
}

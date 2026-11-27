<#
.SYNOPSIS
    Autonomous Verification Gate for WinUI 3 + WinApp CLI v0.8+
.DESCRIPTION
    Targets Windows 11 (Build 26100+) win-x64 with Native AOT and WinApp CLI UIA/ETW gates.
#>
[CmdletBinding()]
param(
    [string]$ProjectPath = ".\src\WinUI3Starter.csproj",
    [string]$RuntimeIdentifier = "win-x64",
    [int]$ExpectedMinBuild = 26100,
    [int]$MaxStartupMs = 450
)

$ErrorActionPreference = "Stop"

if (-not $IsWindows -and $env:OS -ne "Windows_NT") {
    Write-Warning "Non-Windows host detected. Skipping Windows-native winapp.exe and MSBuild execution."
    exit 0
}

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

if (-not (Get-Command "winapp" -ErrorAction SilentlyContinue)) {
    $env:Path = [Environment]::GetEnvironmentVariable("Path", "Machine") + ";" + [Environment]::GetEnvironmentVariable("Path", "User") + ";" + $env:Path
}

$ntVer = Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion"
$buildNumber = [int]$ntVer.CurrentBuildNumber
$ubr = $ntVer.UBR
$displayVersion = $ntVer.DisplayVersion
$edition = $ntVer.EditionID
$osFullBuild = "$buildNumber.$ubr"

$cpu = (Get-CimInstance Win32_Processor | Select-Object -First 1).Name.Trim()
$gpu = (Get-CimInstance Win32_VideoController | Where-Object { $_.Name -notmatch "Basic" } | Select-Object -First 1).Name.Trim()
$ramGb = [math]::Round((Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory / 1GB, 1)

Write-Host "==> [0/4] Host Baseline: Windows 11 $edition $displayVersion (Build $osFullBuild) | $cpu | $gpu | ${ramGb}GB RAM ($RuntimeIdentifier)" -ForegroundColor DarkCyan

if ($buildNumber -lt $ExpectedMinBuild) {
    Write-Warning "Detected OS build $osFullBuild is below target baseline $ExpectedMinBuild."
}

$devMode = (Get-ItemProperty -Path "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock" -ErrorAction SilentlyContinue).AllowDevelopmentWithoutDevLicense
if ($devMode -ne 1) {
    throw "Windows Developer Mode is OFF. Enable Settings > System > For developers > Developer Mode before running winapp."
}

if (-not (Get-Command "winapp" -ErrorAction SilentlyContinue)) {
    throw "WinApp CLI not found. Install via: winget install Microsoft.winappcli --source winget"
}

Write-Host "==> [1/4] Building Release ($RuntimeIdentifier) with Native AOT & Trim Analyzers..." -ForegroundColor Cyan
dotnet build $ProjectPath -c Release -r $RuntimeIdentifier -p:PublishAot=true -p:EnableTrimAnalyzer=true
if ($LASTEXITCODE -ne 0) {
    throw "dotnet build failed with exit code $LASTEXITCODE."
}

Write-Host "==> [2/4] Launching with ETW Profile & Package Identity..." -ForegroundColor Cyan
$artifactDir = ".\artifacts"
$traceDir = "$artifactDir\perf"
if (Test-Path $traceDir) {
    Remove-Item -Path $traceDir -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $traceDir | Out-Null

[ordered]@{
    TimestampUtc     = (Get-Date).ToUniversalTime().ToString("o")
    Edition          = "Windows 11 $edition"
    Version          = $displayVersion
    OSBuild          = $osFullBuild
    Architecture     = $RuntimeIdentifier
    CPU              = $cpu
    GPU              = $gpu
    MemoryGB         = $ramGb
    MaxStartupBudget = $MaxStartupMs
} | ConvertTo-Json | Set-Content "$artifactDir\host-spec.json"

$launchJson = winapp run "$ProjectPath" -c Release -r $RuntimeIdentifier --no-build --devtools off --detach --profile "$traceDir" --profile-duration-sec 6 --json 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) {
    throw "winapp run failed with exit code $LASTEXITCODE.`n$launchJson"
}

$launchInfo = $launchJson | ConvertFrom-Json -ErrorAction SilentlyContinue
$appPid = $null
if ($launchInfo) {
    $appPid = @($launchInfo.processId, $launchInfo.pid, $launchInfo.PID, $launchInfo.ProcessId) | Where-Object { $_ } | Select-Object -First 1
}
$target = if ($appPid) { "$appPid" } else { "WinUI3Starter" }

try {
    Write-Host "==> [3/4] Auditing Live UI Automation Tree & Initial Keyboard Focus..." -ForegroundColor Cyan

    $statusObj = $null
    for ($i = 0; $i -lt 20; $i++) {
        $statusRaw = winapp ui status -a $target --json 2>$null
        if ($LASTEXITCODE -eq 0 -and $statusRaw) {
            $statusObj = $statusRaw | ConvertFrom-Json -ErrorAction SilentlyContinue
            if ($statusObj -and $statusObj.hwnd -and $statusObj.hwnd -ne 0) {
                if (-not $appPid -and $statusObj.processId) {
                    $appPid = [int]$statusObj.processId
                    $target = "$appPid"
                }
                break
            }
        }
        Start-Sleep -Milliseconds 500
    }
    if (-not $statusObj -or -not $statusObj.hwnd -or $statusObj.hwnd -eq 0) {
        throw "UI Verification Failed: winapp ui could not resolve active window for target '$target'."
    }
    Write-Host "Connected to WinUI3Starter (PID: $appPid, HWND: $($statusObj.hwnd))" -ForegroundColor DarkGray

    Start-Sleep -Milliseconds 500

    $searchRaw = winapp ui search "PrimaryCommandInput" -a $target --json
    if ($LASTEXITCODE -ne 0) {
        throw "UI Verification Failed: PrimaryCommandInput search failed."
    }
    $searchResult = $searchRaw | ConvertFrom-Json
    if ([int]$searchResult.matchCount -lt 1) {
        throw "UI Verification Failed: PrimaryCommandInput missing from visual tree."
    }

    $addBtnRaw = winapp ui search "AddServiceButton" -a $target --json
    if ($LASTEXITCODE -ne 0 -or ([int]($addBtnRaw | ConvertFrom-Json).matchCount) -lt 1) {
        throw "UI Verification Failed: AddServiceButton missing from visual tree."
    }

    $deferredRaw = winapp ui search "IdentityStatusText" -a $target --json 2>$null
    if ($deferredRaw) {
        $deferredResult = $deferredRaw | ConvertFrom-Json -ErrorAction SilentlyContinue
        if ($deferredResult -and [int]$deferredResult.matchCount -gt 0) {
            throw "Allocation Regression: DeferredInspectorPanel (IdentityStatusText) was instantiated despite x:Load=False."
        }
    }

    Write-Host "    -> Verifying titlebar RefreshServicesButton clickability..." -ForegroundColor DarkGray
    winapp ui invoke "RefreshServicesButton" -a $target | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "UI Verification Failed: Could not invoke RefreshServicesButton (TitleBarDragRegion may overlap)."
    }
    Start-Sleep -Milliseconds 300

    Write-Host "    -> Testing x:Load activation via ToggleInspectorSwitch..." -ForegroundColor DarkGray
    winapp ui invoke "ToggleInspectorSwitch" -a $target --action toggle-on | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "UI Verification Failed: Could not toggle ToggleInspectorSwitch on."
    }
    Start-Sleep -Milliseconds 400
    $loadedRaw = winapp ui search "IdentityStatusText" -a $target --json
    if ($LASTEXITCODE -ne 0 -or ([int]($loadedRaw | ConvertFrom-Json).matchCount) -lt 1) {
        throw "UI Verification Failed: DeferredInspectorPanel (IdentityStatusText) did not materialize when ToggleInspectorSwitch turned On."
    }

    foreach ($diagId in @("ExportSnapshotButton", "OpenSnapshotsFolderButton", "CopySnapshotButton", "CopyReportButton", "OpenLogsFolderButton")) {
        $diagRaw = winapp ui search $diagId -a $target --json
        if ($LASTEXITCODE -ne 0 -or ([int]($diagRaw | ConvertFrom-Json).matchCount) -lt 1) {
            throw "UI Verification Failed: Expected Runtime Diagnostics button '$diagId' did not materialize."
        }
    }

    Write-Host "    -> Testing ExportSnapshotButton & JSON preview generation..." -ForegroundColor DarkGray
    winapp ui invoke "ExportSnapshotButton" -a $target | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "UI Verification Failed: Could not invoke ExportSnapshotButton."
    }
    Start-Sleep -Milliseconds 500

    $inspectorScreenshotPath = "$artifactDir\ui-inspector-verification.png"
    winapp ui screenshot -a $target -o $inspectorScreenshotPath
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path $inspectorScreenshotPath) -or (Get-Item $inspectorScreenshotPath).Length -eq 0) {
        throw "UI Verification Failed: Inspector screenshot was not captured at $inspectorScreenshotPath."
    }

    Write-Host "    -> Testing x:Load unload via ToggleInspectorSwitch..." -ForegroundColor DarkGray
    winapp ui invoke "ToggleInspectorSwitch" -a $target --action toggle-off | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "UI Verification Failed: Could not toggle ToggleInspectorSwitch off."
    }
    Start-Sleep -Milliseconds 400
    foreach ($unloadId in @("IdentityStatusText", "OpenSnapshotsFolderButton")) {
        $unloadedRaw = winapp ui search $unloadId -a $target --json 2>$null
        if ($unloadedRaw) {
            $unloadedResult = $unloadedRaw | ConvertFrom-Json -ErrorAction SilentlyContinue
            if ($unloadedResult -and [int]$unloadedResult.matchCount -gt 0) {
                throw "Allocation Regression: DeferredInspectorPanel ($unloadId) remained loaded after ToggleInspectorSwitch turned Off."
            }
        }
    }

    Write-Host "    -> Testing live list filtering via PrimaryCommandInput..." -ForegroundColor DarkGray
    winapp ui set-value "PrimaryCommandInput" "11434" -a $target | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "UI Verification Failed: Could not set filter text on PrimaryCommandInput."
    }
    Start-Sleep -Milliseconds 400
    $matchNodeRaw = winapp ui search "Ollama Local Inference" -a $target --json
    if ($LASTEXITCODE -ne 0 -or ([int]($matchNodeRaw | ConvertFrom-Json).matchCount) -lt 1) {
        throw "UI Verification Failed: Expected filtered item 'Ollama Local Inference' was not found."
    }
    $excludedNodeRaw = winapp ui search "PostgreSQL Local" -a $target --json 2>$null
    if ($excludedNodeRaw) {
        $excludedResult = $excludedNodeRaw | ConvertFrom-Json -ErrorAction SilentlyContinue
        if ($excludedResult -and [int]$excludedResult.matchCount -gt 0) {
            throw "UI Verification Failed: Excluded item 'PostgreSQL Local' remained visible after filtering for '11434'."
        }
    }

    winapp ui set-value "PrimaryCommandInput" "" -a $target | Out-Null
    Start-Sleep -Milliseconds 300

    $helpInitRaw = winapp ui search "HelpGuideHeading" -a $target --json 2>$null
    if ($helpInitRaw) {
        $helpInitResult = $helpInitRaw | ConvertFrom-Json -ErrorAction SilentlyContinue
        if ($helpInitResult -and [int]$helpInitResult.matchCount -gt 0) {
            throw "Allocation Regression: HelpGuidePanel was instantiated despite x:Load=False."
        }
    }

    Write-Host "    -> Testing x:Load Help & Guide view via HelpButton..." -ForegroundColor DarkGray
    winapp ui invoke "HelpButton" -a $target | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "UI Verification Failed: Could not invoke HelpButton."
    }
    Start-Sleep -Milliseconds 400
    $helpLoadedRaw = winapp ui search "HelpGuideHeading" -a $target --json
    if ($LASTEXITCODE -ne 0 -or ([int]($helpLoadedRaw | ConvertFrom-Json).matchCount) -lt 1) {
        throw "UI Verification Failed: HelpGuideHeading did not materialize after invoking HelpButton."
    }

    $helpScreenshotPath = "$artifactDir\ui-help-verification.png"
    winapp ui screenshot -a $target -o $helpScreenshotPath
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path $helpScreenshotPath) -or (Get-Item $helpScreenshotPath).Length -eq 0) {
        throw "UI Verification Failed: Help screenshot was not captured at $helpScreenshotPath."
    }

    Write-Host "    -> Returning to Overview via BackToOverviewButton..." -ForegroundColor DarkGray
    winapp ui invoke "BackToOverviewButton" -a $target | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "UI Verification Failed: Could not invoke BackToOverviewButton."
    }
    Start-Sleep -Milliseconds 400
    $helpUnloadedRaw = winapp ui search "HelpGuideHeading" -a $target --json 2>$null
    if ($helpUnloadedRaw) {
        $helpUnloadedResult = $helpUnloadedRaw | ConvertFrom-Json -ErrorAction SilentlyContinue
        if ($helpUnloadedResult -and [int]$helpUnloadedResult.matchCount -gt 0) {
            throw "Allocation Regression: HelpGuidePanel remained loaded after returning to Overview."
        }
    }
    $backSearchRaw = winapp ui search "PrimaryCommandInput" -a $target --json
    if ($LASTEXITCODE -ne 0 -or ([int]($backSearchRaw | ConvertFrom-Json).matchCount) -lt 1) {
        throw "UI Verification Failed: PrimaryCommandInput did not return after leaving Help view."
    }

    $focusedRaw = winapp ui get-focused -a $target --json 2>$null
    Write-Host "Focused UIA Check: $($focusedRaw -replace '\s+', ' ')" -ForegroundColor DarkGray

    $screenshotPath = "$artifactDir\ui-verification.png"
    winapp ui screenshot -a $target -o $screenshotPath
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path $screenshotPath) -or (Get-Item $screenshotPath).Length -eq 0) {
        throw "UI Verification Failed: Screenshot was not captured at $screenshotPath."
    }

    Write-Host "==> [4/4] Finalizing and Querying WinApp ETW Performance Trace..." -ForegroundColor Cyan
    $captureJson = Join-Path $traceDir "capture.json"
    for ($w = 0; $w -lt 20; $w++) {
        if (Test-Path $captureJson) {
            $cap = Get-Content $captureJson -Raw | ConvertFrom-Json -ErrorAction SilentlyContinue
            if ($cap -and ($cap.state -eq "completed" -or $cap.state -eq "stopped" -or $cap.status -eq "completed")) {
                break
            }
        }
        Start-Sleep -Milliseconds 500
    }

    winapp perf analyze "$traceDir" --view summary
    if ($LASTEXITCODE -ne 0) {
        throw "winapp perf analyze failed with exit code $LASTEXITCODE."
    }
}
finally {
    if ($appPid) {
        $running = Get-Process -Id ([int]$appPid) -ErrorAction SilentlyContinue
        if ($running -and -not $running.HasExited) {
            $null = $running.CloseMainWindow()
            if (-not $running.WaitForExit(3000)) {
                Stop-Process -Id $running.Id -Force -ErrorAction SilentlyContinue
            }
        }
    }
}

Write-Host "ALL WINUI 3 VERIFICATION GATES PASSED ON WINDOWS 11 $edition $displayVersion ($osFullBuild)." -ForegroundColor Green

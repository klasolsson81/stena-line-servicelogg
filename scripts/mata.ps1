# Measures M-1 and M-2 (docs/06, Mätvärden) in a running Servicelogg API, as the route manager, and compares them with
# the goals. Written for PowerShell: Windows PowerShell 5.1 and PowerShell 7. Only run it against our own app, never
# against Stena Line's systems.
#
#   .\scripts\mata.ps1
#   .\scripts\mata.ps1 -BaseUrl http://localhost:5080
#   .\scripts\mata.ps1 -OutFile matning-utdata\mata.txt
#
# The script only reads, apart from one login (POST /api/auth/login), which the API stores a refresh token for. The
# figures come from GET /api/metrics, which counts them from the problems in the database. The open problems are read
# from GET /api/problems, to tell how many of them have a shift that is still running and so cannot be judged yet.
param(
    [string] $BaseUrl = 'https://servicelogg-demo-api.onrender.com',
    [string] $Email = 'eva.nyman@servicelogg.test',
    # Writes the same text to this file as well, and creates its folder. matning-utdata/ is in .gitignore.
    [string] $OutFile
)

$ErrorActionPreference = 'Stop'

# The made-up password of all test accounts, SeedAccounts.Password. It is no secret: all data is made up.
$Password = 'Servicelogg-Demo-2026'

# The goals in docs/06: M-1 at least 80 % fixed within the shift and at most 5 % of the High problems open over a
# shift, M-2 at least 50 % fewer repeated reports.
$FixedWithinShiftGoal = 80
$HighOpenOverShiftGoal = 5
$ReductionGoal = 50
$TerminalShiftHours = 8

if ($OutFile) {
    $folder = Split-Path -Parent $OutFile
    if ($folder) { New-Item -ItemType Directory -Force $folder | Out-Null }
    Set-Content -Path $OutFile -Value $null -Encoding UTF8
}

function Write-Line([string] $Text = '') {
    Write-Host $Text
    if ($OutFile) { Add-Content -Path $OutFile -Value $Text -Encoding UTF8 }
}

# A folder of its own for each run, which holds the login (with the made-up password) and the responses, and is removed
# at the end.
$Work = Join-Path ([IO.Path]::GetTempPath()) "servicelogg-mata-$([guid]::NewGuid())"
New-Item -ItemType Directory -Force $Work | Out-Null

$CertificateCheck = if ($BaseUrl -match '^https://(localhost|127\.0\.0\.1)([:/]|$)') { @('-k') } else { @() }

function Invoke-Api {
    param([string] $Method, [string] $Path, [string] $Token, [string] $BodyFile)

    $responseFile = Join-Path $Work 'response.json'
    $headerFile = Join-Path $Work 'headers.txt'
    $arguments = @('-s', '--max-time', '120', '-o', $responseFile, '-D', $headerFile, '-w', '%{http_code}', '-X', $Method)
    $arguments += $CertificateCheck
    if ($Token) { $arguments += @('-H', "Authorization: Bearer $Token") }
    if ($BodyFile) { $arguments += @('-H', 'Content-Type: application/json', '-d', "@$BodyFile") }
    $arguments += "$BaseUrl$Path"

    Remove-Item $responseFile, $headerFile -ErrorAction SilentlyContinue
    # curl.exe, not curl, which is an alias for Invoke-WebRequest in Windows PowerShell 5.1.
    $status = & curl.exe @arguments
    if ($LASTEXITCODE -ne 0) { throw "Kunde inte nå $BaseUrl (curl $LASTEXITCODE)." }

    $retryAfter = if (Test-Path $headerFile) {
        Select-String -Path $headerFile -Pattern '^Retry-After:\s*(\d+)' | Select-Object -First 1
    }
    [pscustomobject]@{
        Status = [int]$status
        Body = $(if (Test-Path $responseFile) { [IO.File]::ReadAllText($responseFile, [Text.Encoding]::UTF8) } else { '' })
        RetryAfter = $(if ($retryAfter) { [int]$retryAfter.Matches[0].Groups[1].Value } else { 0 })
    }
}

# Calls the API, and waits for Retry-After and tries once more when the API says 429 (the ceiling of #45).
function Invoke-Checked {
    param([string] $Method, [string] $Path, [string] $Token, [string] $BodyFile, [hashtable] $Explanations = @{})

    $response = Invoke-Api -Method $Method -Path $Path -Token $Token -BodyFile $BodyFile
    if ($response.Status -eq 429) {
        Write-Line "Taket för anrop är nått. Väntar $($response.RetryAfter) sekunder (Retry-After)."
        Start-Sleep -Seconds $response.RetryAfter
        $response = Invoke-Api -Method $Method -Path $Path -Token $Token -BodyFile $BodyFile
    }
    if ($response.Status -ne 200) {
        $reason = if ($Explanations.ContainsKey($response.Status)) { " $($Explanations[$response.Status])" } else { '' }
        throw "$Method $Path gav $($response.Status).$reason"
    }
    $response.Body
}

function Get-Json([string] $Path, [string] $Token) {
    Invoke-Checked -Method GET -Path $Path -Token $Token | ConvertFrom-Json
}

function Format-Percent($Ratio) {
    # "No data yet" is its own answer and never 0 %.
    if ($Ratio.noDataYet) { 'ingen data än' } else { ('{0:N1} %' -f $Ratio.percent) }
}

function Format-Goal($Ratio, [double] $Goal, [string] $Direction) {
    if ($Ratio.noDataYet) { return 'går inte att avgöra' }
    $reached = if ($Direction -eq 'atLeast') { $Ratio.percent -ge $Goal } else { $Ratio.percent -le $Goal }
    $sign = if ($Direction -eq 'atLeast') { 'minst' } else { 'högst' }
    "$(if ($reached) { 'nås' } else { 'nås inte' }) ($sign $Goal %)"
}

$failed = $false
try {
    $started = [DateTimeOffset]::UtcNow
    Write-Line "Mätning av M-1 och M-2"
    Write-Line "Adress:   $BaseUrl"
    Write-Line "Dator:    $($env:COMPUTERNAME), $([Environment]::OSVersion.VersionString), PowerShell $($PSVersionTable.PSVersion)"
    Write-Line "Tid:      $($started.ToString('yyyy-MM-dd HH:mm:ss')) UTC"
    Write-Line ''

    # The free plan puts the API to sleep after 15 minutes without traffic (docs/drift). Wakes it, so that the first real
    # call does not run into the time limit.
    Write-Line 'Väcker API:t (GET /health) ...'
    Invoke-Checked -Method GET -Path '/health' | Out-Null

    $loginFile = Join-Path $Work 'login.json'
    # WriteAllText writes UTF-8 without a BOM, also in Windows PowerShell 5.1.
    [IO.File]::WriteAllText($loginFile, (@{ email = $Email; password = $Password } | ConvertTo-Json -Compress))
    $token = (Invoke-Checked -Method POST -Path '/api/auth/login' -BodyFile $loginFile `
        -Explanations @{ 401 = "Kontrollera kontot ($Email) och lösenordet." } | ConvertFrom-Json).accessToken

    $raw = Invoke-Checked -Method GET -Path '/api/metrics' -Token $token `
        -Explanations @{ 403 = 'Mätvärdena kräver rollen Ruttansvarig.' }
    $metrics = $raw | ConvertFrom-Json
    $to = ([DateTime]$metrics.to).ToUniversalTime()
    $from = ([DateTime]$metrics.from).ToUniversalTime()

    # The open problems of the period and which of them have a shift that is still running. A problem on a ship is
    # undecided while the departure it was reported on is the ship's current one, and in a terminal for eight hours.
    $open = 0
    $undecided = 0
    $units = @()
    # foreach, not a pipeline: in Windows PowerShell 5.1 ConvertFrom-Json gives a JSON array as one object.
    foreach ($ship in (Get-Json '/api/ships' $token)) { $units += "shipId=$($ship.id)" }
    foreach ($terminal in (Get-Json '/api/terminals' $token)) { $units += "terminalId=$($terminal.id)" }
    foreach ($unit in $units) {
        $overview = Get-Json "/api/problems?$unit" $token
        foreach ($problem in $overview.problems) {
            if (([DateTime]$problem.createdAt).ToUniversalTime() -lt $from) { continue }
            $open++
            $running = if ($overview.unitType -eq 'Ship') {
                $null -ne $overview.currentDeparture -and $problem.reportedDeparture.id -eq $overview.currentDeparture.id
            } else {
                ($to - ([DateTime]$problem.createdAt).ToUniversalTime()).TotalHours -lt $TerminalShiftHours
            }
            if ($running) { $undecided++ }
        }
    }

    $m1a = $metrics.fixedWithinShift
    $m1b = $metrics.highOpenOverShift
    $recurrence = $metrics.recurringProblems

    Write-Line ''
    Write-Line "Perioden: $($from.ToString('yyyy-MM-dd HH:mm')) till $($to.ToString('yyyy-MM-dd HH:mm')) UTC (30 dygn)"
    Write-Line ''
    Write-Line 'M-1 Åtgärdat inom ett skift'
    Write-Line "  Åtgärdade inom skiftet:         $($m1a.count) av $($m1a.total) = $(Format-Percent $m1a), målet $(Format-Goal $m1a $FixedWithinShiftGoal 'atLeast')"
    Write-Line "  Hög öppna över ett skift:       $($m1b.count) av $($m1b.total) = $(Format-Percent $m1b), målet $(Format-Goal $m1b $HighOpenOverShiftGoal 'atMost')"
    Write-Line "  Öppna problem under perioden:   $open, varav $undecided med ett skift som pågår och inte är avgjorda än"
    Write-Line ''
    Write-Line "M-2 Upprepade anmälningar (föregående period från $(([DateTime]$recurrence.previousFrom).ToUniversalTime().ToString('yyyy-MM-dd HH:mm')) UTC)"
    foreach ($ship in $recurrence.ships) {
        Write-Line ("  {0,-14} före {1,3}, nu {2,3} = {3}, återkommande kombinationer {4} före och {5} nu, {6} anmälningar i topp fem" -f
            $ship.shipName, $ship.reduction.before, $ship.reduction.now, (Format-Percent $ship.reduction),
            $ship.recurringCombinations, $ship.recurringCombinationsNow, $ship.topFiveReports)
    }
    $total = $recurrence.reduction
    Write-Line "  Hela rutten:   före $($total.before), nu $($total.now) = $(Format-Percent $total), målet $(Format-Goal $total $ReductionGoal 'atLeast')"
    Write-Line ''
    Write-Line 'Svaret från GET /api/metrics:'
    Write-Line $raw
}
catch {
    # Write-Line, so that the error also reaches the file of -OutFile, and no lines of PowerShell about where it came from.
    Write-Line "Fel: $($_.Exception.Message)"
    $failed = $true
}
finally {
    Remove-Item $Work -Recurse -Force -ErrorAction SilentlyContinue
}
if ($failed) { exit 1 }

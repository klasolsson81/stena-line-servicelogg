# Measures M-1 and M-2 (docs/06, Mätvärden) in a running Servicelogg API, as the route manager, and compares them with
# the goals. Written for PowerShell: Windows PowerShell 5.1 and PowerShell 7. Only run it against our own app, never
# against Stena Line's systems.
#
#   .\scripts\mata.ps1
#   .\scripts\mata.ps1 -BaseUrl http://localhost:5080
#
# The script only reads, apart from one login (POST /api/auth/login), which the API stores a refresh token for. The
# figures come from GET /api/metrics, which counts them from the problems in the database. The open problems are read
# from GET /api/problems, to tell how many of them have a shift that is still running and so cannot be judged yet.
param(
    [string] $BaseUrl = 'https://servicelogg-demo-api.onrender.com',
    [string] $Email = 'eva.nyman@servicelogg.test'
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

$Work = Join-Path ([IO.Path]::GetTempPath()) 'servicelogg-mata'
New-Item -ItemType Directory -Force $Work | Out-Null

$CertificateCheck = if ($BaseUrl -match '^https://(localhost|127\.0\.0\.1)([:/]|$)') { @('-k') } else { @() }

function Invoke-Api {
    param([string] $Method, [string] $Path, [string] $Token, [string] $BodyFile)

    $responseFile = Join-Path $Work 'response.json'
    $arguments = @('-s', '--max-time', '120', '-o', $responseFile, '-w', '%{http_code}', '-X', $Method)
    $arguments += $CertificateCheck
    if ($Token) { $arguments += @('-H', "Authorization: Bearer $Token") }
    if ($BodyFile) { $arguments += @('-H', 'Content-Type: application/json', '-d', "@$BodyFile") }
    $arguments += "$BaseUrl$Path"

    Remove-Item $responseFile -ErrorAction SilentlyContinue
    # curl.exe, not curl, which is an alias for Invoke-WebRequest in Windows PowerShell 5.1.
    $status = & curl.exe @arguments
    if ([int]$status -ne 200) { throw "$Method $Path gav $status." }
    [IO.File]::ReadAllText($responseFile, [Text.Encoding]::UTF8)
}

function Get-Json([string] $Path, [string] $Token) {
    Invoke-Api -Method GET -Path $Path -Token $Token | ConvertFrom-Json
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

$started = [DateTimeOffset]::UtcNow
Write-Host "Mätning av M-1 och M-2"
Write-Host "Adress:   $BaseUrl"
Write-Host "Dator:    $($env:COMPUTERNAME), $([Environment]::OSVersion.VersionString), PowerShell $($PSVersionTable.PSVersion)"
Write-Host "Tid:      $($started.ToString('yyyy-MM-dd HH:mm:ss')) UTC"
Write-Host ''

# The free plan puts the API to sleep after 15 minutes without traffic (docs/drift). Wakes it, so that the first real call does not run into the time limit.
Write-Host 'Väcker API:t (GET /health) ...'
Invoke-Api -Method GET -Path '/health' | Out-Null

$loginFile = Join-Path $Work 'login.json'
# WriteAllText writes UTF-8 without a BOM, also in Windows PowerShell 5.1.
[IO.File]::WriteAllText($loginFile, (@{ email = $Email; password = $Password } | ConvertTo-Json -Compress))
$token = (Invoke-Api -Method POST -Path '/api/auth/login' -BodyFile $loginFile | ConvertFrom-Json).accessToken

$raw = Invoke-Api -Method GET -Path '/api/metrics' -Token $token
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

Write-Host ''
Write-Host "Perioden: $($from.ToString('yyyy-MM-dd HH:mm')) till $($to.ToString('yyyy-MM-dd HH:mm')) UTC (30 dygn)"
Write-Host ''
Write-Host 'M-1 Åtgärdat inom ett skift'
Write-Host "  Åtgärdade inom skiftet:         $($m1a.count) av $($m1a.total) = $(Format-Percent $m1a), målet $(Format-Goal $m1a $FixedWithinShiftGoal 'atLeast')"
Write-Host "  Hög öppna över ett skift:       $($m1b.count) av $($m1b.total) = $(Format-Percent $m1b), målet $(Format-Goal $m1b $HighOpenOverShiftGoal 'atMost')"
Write-Host "  Öppna problem under perioden:   $open, varav $undecided med ett skift som pågår och inte är avgjorda än"
Write-Host ''
Write-Host "M-2 Upprepade anmälningar (föregående period från $(([DateTime]$recurrence.previousFrom).ToUniversalTime().ToString('yyyy-MM-dd HH:mm')) UTC)"
foreach ($ship in $recurrence.ships) {
    Write-Host ("  {0,-14} före {1,3}, nu {2,3} = {3}, återkommande kombinationer {4} före och {5} nu, {6} anmälningar i topp fem" -f
        $ship.shipName, $ship.reduction.before, $ship.reduction.now, (Format-Percent $ship.reduction),
        $ship.recurringCombinations, $ship.recurringCombinationsNow, $ship.topFiveReports)
}
$total = $recurrence.reduction
Write-Host "  Hela rutten:   före $($total.before), nu $($total.now) = $(Format-Percent $total), målet $(Format-Goal $total $ReductionGoal 'atLeast')"
Write-Host ''
Write-Host 'Svaret från GET /api/metrics:'
Write-Host $raw

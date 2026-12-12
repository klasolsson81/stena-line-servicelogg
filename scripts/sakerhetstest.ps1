# Runs the calls of the authorization test matrix (#42) against our own API with curl.exe and prints the expected and
# the actual status code of each call. Written for PowerShell: Windows PowerShell 5.1 and PowerShell 7. Only run it
# against our own app, never against Stena Line's systems.
#
#   .\scripts\sakerhetstest.ps1
#   .\scripts\sakerhetstest.ps1 -BaseUrl https://<appen>.onrender.com
#   .\scripts\sakerhetstest.ps1 -ExpiredToken <a token from a login more than 15 minutes ago>
#
# The script logs in with the made-up test accounts and logs a few problems, so it changes the database it runs
# against. It exits with 1 if a call gives another status code than expected. It logs in seven times, and the API lets
# a client log in five times in a window of a minute (#45), so the script waits for about a minute in the middle.
param(
    [string] $BaseUrl = 'http://localhost:5080',
    [string] $ExpiredToken
)

$ErrorActionPreference = 'Stop'

# The made-up password of all test accounts, SeedAccounts.Password. It is no secret: all data is made up.
$Password = 'Servicelogg-Demo-2026'
$Bodies = Join-Path $PSScriptRoot 'sakerhetstest'
$Work = Join-Path ([IO.Path]::GetTempPath()) 'servicelogg-sakerhetstest'
New-Item -ItemType Directory -Force $Work | Out-Null
$ResponseFile = Join-Path $Work 'response.json'
$HeaderFile = Join-Path $Work 'headers.txt'

# -k turns off the certificate check, so it is only used against the local machine.
$CertificateCheck = if ($BaseUrl -match '^https://(localhost|127\.0\.0\.1)([:/]|$)') { @('-k') } else { @() }

function Invoke-Api {
    param(
        [string] $Method,
        [string] $Path,
        [string] $Token,
        [string] $BodyFile,
        [string] $ContentType = 'application/json',
        [string[]] $Headers = @()
    )

    # curl.exe, not curl, which is an alias for Invoke-WebRequest in Windows PowerShell 5.1.
    $arguments = @('-s', '--max-time', '30', '-o', $ResponseFile, '-D', $HeaderFile, '-w', '%{http_code}',
        '-X', $Method)
    $arguments += $CertificateCheck
    if ($Token) { $arguments += @('-H', "Authorization: Bearer $Token") }
    foreach ($header in $Headers) { $arguments += @('-H', $header) }
    # The JSON is sent from a file, so that the shell does not change its quotes.
    if ($BodyFile) { $arguments += @('-H', "Content-Type: $ContentType", '-d', "@$BodyFile") }
    $arguments += "$BaseUrl$Path"

    Remove-Item $ResponseFile, $HeaderFile -ErrorAction SilentlyContinue
    $status = & curl.exe @arguments
    $body = if (Test-Path $ResponseFile) { [IO.File]::ReadAllText($ResponseFile) } else { '' }
    $retryAfter = if (Test-Path $HeaderFile) {
        Select-String -Path $HeaderFile -Pattern '^Retry-After:\s*(\d+)' | Select-Object -First 1
    }
    [pscustomobject]@{
        Status = [int]$status
        Body = $body
        RetryAfter = $(if ($retryAfter) { [int]$retryAfter.Matches[0].Groups[1].Value } else { 0 })
    }
}

function Get-Token([string] $Email) {
    $file = Join-Path $Work 'login.json'
    # WriteAllText writes UTF-8 without a BOM, also in Windows PowerShell 5.1.
    [IO.File]::WriteAllText($file, (@{ email = $Email; password = $Password } | ConvertTo-Json -Compress))
    $response = Invoke-Api -Method POST -Path '/api/auth/login' -BodyFile $file
    if ($response.Status -eq 429) {
        Write-Host "Taket för inloggningen är nått. Väntar $($response.RetryAfter) sekunder (Retry-After)."
        Start-Sleep -Seconds $response.RetryAfter
        $response = Invoke-Api -Method POST -Path '/api/auth/login' -BodyFile $file
    }
    if ($response.Status -ne 200) { throw "Inloggningen för $Email gav $($response.Status)." }
    ($response.Body | ConvertFrom-Json).accessToken
}

function ConvertFrom-Base64Url([string] $Text) {
    $base64 = $Text.Replace('-', '+').Replace('_', '/')
    $base64 += '=' * ((4 - $base64.Length % 4) % 4)
    [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($base64))
}

function ConvertTo-Base64Url([string] $Text) {
    [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($Text)).TrimEnd('=').Replace('+', '-').Replace('/', '_')
}

function Get-Claims([string] $Token) {
    ConvertFrom-Base64Url $Token.Split('.')[1] | ConvertFrom-Json
}

# Changes a claim but keeps the signature, as an attacker without the signing key would (MB-4.2).
function Set-Claim([string] $Token, [string] $Claim, $Value) {
    $header, $payload, $signature = $Token.Split('.')
    $claims = Get-Claims $Token
    $claims.$Claim = $Value
    "$header.$(ConvertTo-Base64Url ($claims | ConvertTo-Json -Compress)).$signature"
}

# The same claims, but alg none in the header and no signature.
function Remove-Signature([string] $Token) {
    $payload = $Token.Split('.')[1]
    "$(ConvertTo-Base64Url '{"alg":"none","typ":"JWT"}').$payload."
}

$Results = New-Object System.Collections.Generic.List[object]

function Test-Call {
    param(
        [string] $Name,
        [int] $Expected,
        [string] $Method,
        [string] $Path,
        [string] $Token,
        [string] $Body,
        [string] $ContentType = 'application/json',
        [string[]] $Headers = @()
    )

    $bodyFile = if ($Body) { Join-Path $Bodies $Body } else { $null }
    $response = Invoke-Api -Method $Method -Path $Path -Token $Token -BodyFile $bodyFile -ContentType $ContentType `
        -Headers $Headers
    $Results.Add([pscustomobject]@{
        Nr = $Results.Count + 1
        Anrop = "$Method $($Path -replace '[0-9a-f]{8}-[0-9a-f-]{27}', '{id}')"
        Fall = $Name
        Förväntad = $Expected
        Faktisk = $response.Status
        OK = $(if ($response.Status -eq $Expected) { 'ja' } else { 'NEJ' })
    })
    $response
}

$malin = Get-Token 'malin.lind@servicelogg.test'      # Personal, M/S Nordvind
$sara = Get-Token 'sara.ek@servicelogg.test'          # Personal, M/S Nordvind
$henrik = Get-Token 'henrik.berg@servicelogg.test'    # Skiftledare, M/S Nordvind
$anders = Get-Token 'anders.vik@servicelogg.test'     # Personal, M/S Sydvind
$patrik = Get-Token 'patrik.holm@servicelogg.test'    # Personal, Terminal Göteborg
$karin = Get-Token 'karin.sjo@servicelogg.test'       # Skiftledare, Terminal Göteborg
$eva = Get-Token 'eva.nyman@servicelogg.test'         # Ruttansvarig, no unit
$unknownId = [guid]::NewGuid()
# The ids come from the API, so that the script tests the same thing against another database than the seed's.
$sydvindId = (Get-Claims $anders).unit_id

# Open without a token
Test-Call 'Hälsokontroll utan token' 200 GET '/health' | Out-Null

# 401: the server does not know who calls (MB-3.1, MB-4.2)
Test-Call 'Utan token' 401 POST '/api/problems' -Body 'problem.json' | Out-Null
Test-Call 'Utan token' 401 GET "/api/problems/$unknownId" | Out-Null
Test-Call 'Okänd sökväg utan token' 401 GET '/api/finns-inte' | Out-Null
Test-Call 'OpenAPI-dokumentet utan token' 401 GET '/openapi/v1.json' | Out-Null
Test-Call 'Ingen giltig JWT (abc.def.ghi)' 401 POST '/api/problems' -Token 'abc.def.ghi' -Body 'problem.json' |
    Out-Null
Test-Call 'alg none utan signatur' 401 POST '/api/problems' -Token (Remove-Signature $malin) -Body 'problem.json' |
    Out-Null
Test-Call 'role ändrad till Ruttansvarig' 401 GET "/api/problems/$unknownId" `
    -Token (Set-Claim $malin 'role' 'Ruttansvarig') | Out-Null
Test-Call 'unit_id ändrat till M/S Sydvind' 401 POST '/api/problems' -Token (Set-Claim $malin 'unit_id' $sydvindId) `
    -Body 'problem.json' | Out-Null
if ($ExpiredToken) {
    Test-Call 'Utgången token' 401 POST '/api/problems' -Token $ExpiredToken -Body 'problem.json' | Out-Null
}

# 201 for each role that may log a problem, and 403 for the route manager (AK-1.1.1, AK-1.1.2, AK-1.1.6)
$nordvind = (Test-Call 'Personal på fartyg' 201 POST '/api/problems' -Token $malin -Body 'problem.json').Body |
    ConvertFrom-Json
Test-Call 'Skiftledare på fartyg' 201 POST '/api/problems' -Token $henrik -Body 'problem.json' | Out-Null
$gothenburg = (Test-Call 'Personal i terminal' 201 POST '/api/problems' -Token $patrik -Body 'problem.json').Body |
    ConvertFrom-Json
Test-Call 'Skiftledare i terminal' 201 POST '/api/problems' -Token $karin -Body 'problem.json' | Out-Null
Test-Call 'Ruttansvarig' 403 POST '/api/problems' -Token $eva -Body 'problem.json' | Out-Null

# 200 for the own unit and the route manager, 404 for another unit's problem and an unknown id (MB-1.1)
Test-Call 'Personal, samma fartyg' 200 GET "/api/problems/$($nordvind.id)" -Token $sara | Out-Null
Test-Call 'Ruttansvarig, hela rutten' 200 GET "/api/problems/$($nordvind.id)" -Token $eva | Out-Null
Test-Call 'Personal på annat fartyg' 404 GET "/api/problems/$($nordvind.id)" -Token $anders | Out-Null
# The next two calls test that a ship and a terminal with the same id do not see each other's problems, which they
# only do when the ids are the same.
if ($nordvind.unitId -ne $gothenburg.unitId) {
    throw "M/S Nordvind har id $($nordvind.unitId) och Terminal Göteborg $($gothenburg.unitId), inte samma id."
}
Test-Call 'Terminal med samma id som fartyget' 404 GET "/api/problems/$($nordvind.id)" -Token $patrik | Out-Null
Test-Call 'Fartyg med samma id som terminalen' 404 GET "/api/problems/$($gothenburg.id)" -Token $malin | Out-Null
Test-Call 'Okänt id' 404 GET "/api/problems/$unknownId" -Token $malin | Out-Null
Test-Call 'Problemets fartyg i query och header' 404 GET "/api/problems/$($nordvind.id)?shipId=$($nordvind.unitId)" `
    -Token $anders -Headers @("X-Ship-Id: $($nordvind.unitId)") | Out-Null

# The server sets the unit, the departure, the creator and the status (MB-2.3)
$extra = Test-Call 'Extra fält i body (role, status, shipId ...)' 201 POST '/api/problems' -Token $malin `
    -Body 'problem-extra-fields.json'
$extraProblem = $extra.Body | ConvertFrom-Json
if ($extraProblem.unitName -ne 'M/S Nordvind' -or $extraProblem.status -ne 'Open') {
    throw "Problemet med extra fält hamnade på $($extraProblem.unitName) med status $($extraProblem.status)."
}
$query = Test-Call 'Annan enhet i query och header' 201 POST "/api/problems?shipId=$sydvindId&unit_id=$sydvindId" `
    -Token $malin -Body 'problem.json' -Headers @("X-Ship-Id: $sydvindId")
if (($query.Body | ConvertFrom-Json).unitName -ne 'M/S Nordvind') { throw 'Problemet hamnade på en annan enhet.' }

# 400 and 415 as ProblemDetails (AK-1.1.4)
Test-Call 'Tom body' 400 POST '/api/problems' -Token $malin -Body 'problem-empty.json' | Out-Null
Test-Call 'Flaggor i enumfält ("Medium, High")' 400 POST '/api/problems' -Token $malin `
    -Body 'problem-severity-list.json' | Out-Null
Test-Call 'Fel Content-Type' 415 POST '/api/problems' -Token $malin -Body 'problem.json' -ContentType 'text/plain' |
    Out-Null

$Results | Format-Table -AutoSize
if ($Results.OK -contains 'NEJ') { exit 1 }

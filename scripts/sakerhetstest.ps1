# Runs the security calls of #42 and #17 against our own API with curl.exe and prints the expected and the actual
# result of each call. Written for PowerShell: Windows PowerShell 5.1 and PowerShell 7. Only run it against our own
# app, locally or in production, never against Stena Line's systems or the platform's own services.
#
#   .\scripts\sakerhetstest.ps1
#   .\scripts\sakerhetstest.ps1 -BaseUrl https://<api>.onrender.com -WebUrl https://<web>.onrender.com
#   .\scripts\sakerhetstest.ps1 -SkipWrites
#   .\scripts\sakerhetstest.ps1 -ExpiredToken <a token from a login more than 15 minutes ago>
#   .\scripts\sakerhetstest.ps1 -MarkdownPath resultat.md
#   .\scripts\sakerhetstest.ps1 -PublicLimit 5     # the limit on the public page that the API was started with
#
# Without -SkipWrites the script logs a few problems on M/S Sydvind, each in a place of its own, and closes them with the
# note "Säkerhetstest #17" at the end. The calls that need a new problem on another unit only run locally. With
# -SkipWrites it only sends calls that change no problem or note when the API works as it should: reads, and writes
# that must be refused. Every login stores a refresh token, so no run is without writes. The script exits with 1 if a
# call gives another result than expected. A client may call login, refresh and logout five times in a window of a minute (#45), so the
# script waits when it reaches the limit, and tests the limit itself last.
param(
    [string] $BaseUrl = 'http://localhost:5080',
    [string] $WebUrl,
    [string] $ExpiredToken,
    [switch] $SkipWrites,
    [int] $MaxId = 10,
    [int] $PublicLimit = 300,
    [string] $MarkdownPath
)

$ErrorActionPreference = 'Stop'

# The made-up password of all test accounts, SeedAccounts.Password. It is no secret: all data is made up.
$Password = 'Servicelogg-Demo-2026'
$Bodies = Join-Path $PSScriptRoot 'sakerhetstest'
$Work = Join-Path ([IO.Path]::GetTempPath()) 'servicelogg-sakerhetstest'
New-Item -ItemType Directory -Force $Work | Out-Null
$ResponseFile = Join-Path $Work 'response.json'
$HeaderFile = Join-Path $Work 'headers.txt'
$IsHttps = $BaseUrl.StartsWith('https://')

# -k turns off the certificate check, so it is only used against the local machine.
$CertificateCheck = if ($BaseUrl -match '^https://(localhost|127\.0\.0\.1)([:/]|$)') { @('-k') } else { @() }

function Invoke-Api {
    param(
        [string] $Method,
        [string] $Path,
        [string] $Token,
        [string] $BodyFile,
        [string] $ContentType = 'application/json',
        [string[]] $Headers = @(),
        [string] $Url = "$BaseUrl$Path"
    )

    # curl.exe, not curl, which is an alias for Invoke-WebRequest in Windows PowerShell 5.1.
    $arguments = @('-s', '--max-time', '60', '-o', $ResponseFile, '-D', $HeaderFile, '-w', '%{http_code}',
        '-X', $Method)
    $arguments += $CertificateCheck
    if ($Token) { $arguments += @('-H', "Authorization: Bearer $Token") }
    foreach ($header in $Headers) { $arguments += @('-H', $header) }
    # The JSON is sent from a file, so that the shell does not change its quotes.
    if ($BodyFile) { $arguments += @('-H', "Content-Type: $ContentType", '--data-binary', "@$BodyFile") }
    $arguments += $Url

    Remove-Item $ResponseFile, $HeaderFile -ErrorAction SilentlyContinue
    $status = & curl.exe @arguments
    $body = if (Test-Path $ResponseFile) { [IO.File]::ReadAllText($ResponseFile) } else { '' }
    $responseHeaders = @{}
    if (Test-Path $HeaderFile) {
        foreach ($line in [IO.File]::ReadAllLines($HeaderFile)) {
            if ($line -match '^([^:\s]+):\s*(.*)$') { $responseHeaders[$Matches[1].ToLowerInvariant()] = $Matches[2] }
        }
    }
    [pscustomobject]@{
        Status = [int]$status
        Body = $body
        Headers = $responseHeaders
        RetryAfter = $(if ($responseHeaders['retry-after']) { [int]$responseHeaders['retry-after'] } else { 0 })
    }
}

# Writes a body to a file in the work folder. WriteAllText writes UTF-8 without a BOM, also in Windows PowerShell 5.1.
function New-Body([string] $Name, [string] $Content) {
    $file = Join-Path $Work $Name
    [IO.File]::WriteAllText($file, $Content)
    $file
}

# Calls an auth endpoint, and waits once for as many seconds as Retry-After says if the limit is reached (#45).
function Invoke-Auth([string] $Path, [string] $BodyFile, [string[]] $Headers = @()) {
    $response = Invoke-Api -Method POST -Path $Path -BodyFile $BodyFile -Headers $Headers
    if ($response.Status -eq 429) {
        Write-Host "Taket för inloggningen är nått. Väntar $($response.RetryAfter) sekunder (Retry-After)."
        Start-Sleep -Seconds $response.RetryAfter
        $response = Invoke-Api -Method POST -Path $Path -BodyFile $BodyFile -Headers $Headers
    }
    $response
}

function Get-Tokens([string] $Email) {
    $file = New-Body 'login.json' (@{ email = $Email; password = $Password } | ConvertTo-Json -Compress)
    $response = Invoke-Auth '/api/auth/login' $file
    if ($response.Status -ne 200) { throw "Inloggningen för $Email gav $($response.Status)." }
    $response.Body | ConvertFrom-Json
}

function Get-Token([string] $Email) { (Get-Tokens $Email).accessToken }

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

# The category in OWASP API Security Top 10 (2023) of the rows that follow, set at the start of each part of the script.
$Owasp = '–'

function Add-Result([string] $Call, [string] $Name, $Expected, $Actual) {
    $Results.Add([pscustomobject]@{
        Nr = $Results.Count + 1
        Anrop = ($Call -replace '[0-9a-f]{8}-[0-9a-f-]{27}', '{id}')
        Fall = $Name
        Förväntad = $Expected
        Faktisk = $Actual
        OK = $(if ("$Actual" -eq "$Expected") { 'ja' } else { 'NEJ' })
        OWASP = $Owasp
    })
}

# The names of an object's fields, sorted, to compare with the fields a DTO may have.
function Get-Fields($Object) { ($Object.PSObject.Properties.Name | Sort-Object) -join ', ' }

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

    # A body is a file in scripts/sakerhetstest or a full path from New-Body.
    $bodyFile = if (-not $Body) { $null } elseif ([IO.Path]::IsPathRooted($Body)) { $Body } else { Join-Path $Bodies $Body }
    $response = Invoke-Api -Method $Method -Path $Path -Token $Token -BodyFile $bodyFile -ContentType $ContentType `
        -Headers $Headers
    Add-Result "$Method $Path" $Name $Expected $response.Status
    $response
}

# A header the API or the web must send, and its value. $null means the header must be missing.
function Test-Header([string] $Call, $Response, [string] $Header, $Expected) {
    $actual = $Response.Headers[$Header.ToLowerInvariant()]
    if ($null -eq $Expected) {
        Add-Result $Call "Ingen $Header" 'saknas' $(if ($null -eq $actual) { 'saknas' } else { $actual })
    }
    else {
        Add-Result $Call "Header $Header" $Expected $(if ($null -eq $actual) { 'saknas' } else { $actual })
    }
}

# HSTS for at least a year. The platform may set a longer max-age of its own on the web, which is just as good.
function Test-Hsts([string] $Call, $Response) {
    $actual = $Response.Headers['strict-transport-security']
    $maxAge = if ($actual -match 'max-age=(\d+)') { [long]$Matches[1] } else { 0 }
    $value = if ($null -eq $actual) { 'saknas' } else { $actual }
    Add-Result $Call "Header Strict-Transport-Security med max-age minst ett år ($value)" 'ja' `
        $(if ($maxAge -ge 31536000) { 'ja' } else { 'nej' })
}

$malin = Get-Token 'malin.lind@servicelogg.test'      # Personal, M/S Nordvind
$sara = Get-Token 'sara.ek@servicelogg.test'          # Personal, M/S Nordvind
$anders = Get-Token 'anders.vik@servicelogg.test'     # Personal, M/S Sydvind
$lena = Get-Token 'lena.strand@servicelogg.test'      # Skiftledare, M/S Sydvind
$patrik = Get-Token 'patrik.holm@servicelogg.test'    # Personal, Terminal Göteborg
$karin = Get-Token 'karin.sjo@servicelogg.test'       # Skiftledare, Terminal Göteborg
$eva = Get-Token 'eva.nyman@servicelogg.test'         # Ruttansvarig, no unit
$unknownId = [guid]::NewGuid()
# The ids come from the API, so that the script tests the same thing against another database than the seed's.
$sydvindId = (Get-Claims $anders).unit_id
# The problems that other units' data is read with are the seed's, so no problem is created on another unit for them.
$nordvind = ((Invoke-Api -Method GET -Path '/api/problems' -Token $malin).Body | ConvertFrom-Json).problems[0]
$gothenburg = ((Invoke-Api -Method GET -Path '/api/problems' -Token $patrik).Body | ConvertFrom-Json).problems[0]
$sydvind = ((Invoke-Api -Method GET -Path '/api/problems' -Token $anders).Body | ConvertFrom-Json).problems[0]

# Every problem the script logs gets a place of its own, so that no category and place is logged twice and the top five
# is not changed. The run's time is in the place, so that a later run does not repeat it either.
$Run = [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')
$Created = New-Object System.Collections.Generic.List[object]
function New-Problem([string] $Description = 'Säkerhetstest #17', [hashtable] $Extra = @{}) {
    $problem = [ordered]@{
        category = 'Cabin'
        location = "Säkerhetstest $Run-$($Created.Count + 1)"
        severity = 'Low'
        description = $Description
    }
    foreach ($key in $Extra.Keys) { $problem[$key] = $Extra[$key] }
    New-Body "problem-$($Created.Count + 1).json" ($problem | ConvertTo-Json -Compress)
}

# Logs a problem, and keeps its id and the shift leader who closes it at the end.
function Test-Create([string] $Name, [string] $Token, [string] $Closer, [string] $Path = '/api/problems',
    [string] $Body = (New-Problem), [string[]] $Headers = @()) {
    $response = Test-Call $Name 201 POST $Path -Token $Token -Body $Body -Headers $Headers
    if ($response.Status -eq 201) {
        $problem = $response.Body | ConvertFrom-Json
        $Created.Add([pscustomobject]@{ Id = $problem.id; Closer = $Closer })
        $problem
    }
}

# Closes every problem the script logged, with the note that says where it came from.
function Close-Created {
    $closing = New-Body 'close-test.json' '{ "status": "Fixed", "closingNote": "Säkerhetstest #17" }'
    foreach ($problem in $Created) {
        $closed = Invoke-Api -Method POST -Path "/api/problems/$($problem.Id)/close" -Token $problem.Closer `
            -BodyFile $closing
        Add-Result "POST /api/problems/$($problem.Id)/close" 'Testproblemet stängs med "Säkerhetstest #17"' 200 `
            $closed.Status
    }
    Write-Host "Testproblem: $($Created.Count) st. Id: $(($Created | ForEach-Object { $_.Id }) -join ', ')"
}

# If the script stops on an error, the problems it has logged are still closed.
trap {
    Close-Created
    break
}

# A new problem on another unit than M/S Sydvind is only logged locally, never in production.
$IsLocal = $BaseUrl -match '^https?://(localhost|127\.0\.0\.1)([:/]|$)'

$Owasp = 'API2'
# Open without a token
Test-Call 'Hälsokontroll utan token' 200 GET '/health' | Out-Null

$Owasp = 'API2'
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
    # A read, so that nothing is logged if the token were still valid.
    Test-Call 'Utgången token' 401 GET '/api/problems' -Token $ExpiredToken | Out-Null
}

$Owasp = 'API5'
# 201 for each role that may log a problem, and 403 for the route manager (AK-1.1.1, AK-1.1.2, AK-1.1.6)
if (-not $SkipWrites) {
    Test-Create 'Personal på fartyg' $anders $lena | Out-Null
    Test-Create 'Skiftledare på fartyg' $lena $lena | Out-Null
    if ($IsLocal) {
        Test-Create 'Personal i terminal (bara lokalt)' $patrik $karin | Out-Null
        Test-Create 'Skiftledare i terminal (bara lokalt)' $karin $karin | Out-Null
    }
}
Test-Call 'Ruttansvarig' 403 POST '/api/problems' -Token $eva -Body 'problem.json' | Out-Null

$Owasp = 'API1'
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

if (-not $SkipWrites) {
    $Owasp = 'API3'
    # The server sets the unit, the departure, the creator and the status (MB-2.3)
    $extraBody = New-Problem -Extra @{
        role = 'Ruttansvarig'; status = 'Closed'; shipId = $nordvind.unitId; unitType = 'Terminal'
        unitId = $nordvind.unitId; createdById = '00000000-0000-0000-0000-000000000000'; createdAt = '2020-01-01T00:00:00Z'
    }
    $extra = Test-Create 'Extra fält i body (role, status, shipId ...)' $anders $lena -Body $extraBody
    Add-Result 'POST /api/problems' 'Problemet med extra fält ligger ändå på M/S Sydvind som öppet' `
        'M/S Sydvind, Open' "$($extra.unitName), $($extra.status)"
    $query = Test-Create 'Annan enhet i query och header' $anders $lena `
        -Path "/api/problems?shipId=$($nordvind.unitId)&unit_id=$($nordvind.unitId)" `
        -Headers @("X-Ship-Id: $($nordvind.unitId)")
    Add-Result 'POST /api/problems?shipId={Nordvind}' 'Problemet ligger ändå på M/S Sydvind' 'M/S Sydvind' $query.unitName
}

$Owasp = 'API8'
# 400 and 415 as ProblemDetails (AK-1.1.4)
# Sent by M/S Sydvind, so that a call that wrongly got through would only write on Sydvind.
Test-Call 'Tom body' 400 POST '/api/problems' -Token $anders -Body 'problem-empty.json' | Out-Null
Test-Call 'Flaggor i enumfält ("Medium, High")' 400 POST '/api/problems' -Token $anders `
    -Body 'problem-severity-list.json' | Out-Null
Test-Call 'Fel Content-Type' 415 POST '/api/problems' -Token $anders -Body 'problem.json' -ContentType 'text/plain' |
    Out-Null

$Owasp = 'API1'
# Another unit's data: change, close, delete and search (#17, MB-1.2, MB-1.3)
Test-Call 'Personal på annat fartyg rättar' 404 PUT "/api/problems/$($nordvind.id)" -Token $anders `
    -Body 'problem.json' | Out-Null
Test-Call 'Skiftledare på annat fartyg stänger' 404 POST "/api/problems/$($nordvind.id)/close" -Token $lena `
    -Body 'close.json' | Out-Null
Test-Call 'Personal på annat fartyg tar bort' 405 DELETE "/api/problems/$($nordvind.id)" -Token $anders | Out-Null
$search = Test-Call 'Personal på annat fartyg söker med fartygets id' 200 GET `
    "/api/problems?shipId=$($nordvind.unitId)" -Token $anders
Add-Result "GET /api/problems?shipId={Nordvind}" 'Svaret gäller ändå den egna enheten' $sydvindId `
    ($search.Body | ConvertFrom-Json).unitId

$Owasp = 'API5'
# Wrong role (#33)
Test-Call 'Personal läser topp fem' 403 GET "/api/recurring-problems?shipId=$sydvindId" -Token $anders | Out-Null
Test-Call 'Skiftledare läser mätningen' 403 GET '/api/metrics' -Token $karin | Out-Null
Test-Call 'Personal läser fartygen' 403 GET '/api/ships' -Token $malin | Out-Null
Test-Call 'Personal sparar överlämning' 403 POST '/api/handover-notes' -Token $malin -Body 'handover-note.json' |
    Out-Null

# The archive: only the route manager searches it, and the search text is a parameter, never SQL (#17, AK-3.2.2)
Test-Call 'Personal söker i arkivet' 403 GET '/api/archive' -Token $malin | Out-Null
$all = Test-Call 'Ruttansvarig söker i arkivet' 200 GET '/api/archive' -Token $eva
$Owasp = 'API8'
# In production Cloudflare, in front of Render, may block the call with a 403 page before it reaches the API.
$injection = Invoke-Api -Method GET -Path '/api/archive?q=%27%20OR%201%3D1%20--' -Token $eva
$outcome = if ($injection.Status -eq 200 -and ($injection.Body | ConvertFrom-Json).totalCount -eq 0) {
    'ingen träff'
}
elseif ($injection.Status -eq 403 -and $injection.Headers['server'] -eq 'cloudflare') { 'ingen träff' }
else { "status $($injection.Status)" }
$how = if ($injection.Status -eq 403) { 'blockerad av Cloudflare med 403' } else { "API:t svarade $($injection.Status)" }
Add-Result "GET /api/archive?q=' OR 1=1 --" "Injektion i sökningen ($how)" 'ingen träff' $outcome
Add-Result 'GET /api/archive' 'Arkivet utan sökning har problem (jämförelse)' 'fler än 0' `
    $(if (($all.Body | ConvertFrom-Json).totalCount -gt 0) { 'fler än 0' } else { 0 })
Test-Call 'NUL i sökningen' 400 GET '/api/archive?q=a%00b' -Token $eva | Out-Null
Test-Call 'Sida 0' 400 GET '/api/archive?page=0' -Token $eva | Out-Null
Test-Call 'Sidstorlek över gränsen' 400 GET '/api/archive?pageSize=100000' -Token $eva | Out-Null
Test-Call 'Sökning över 100 tecken' 400 GET "/api/archive?q=$('a' * 101)" -Token $eva | Out-Null

$Owasp = 'API1'
# Ids 1 to MaxId for each unit with each role. Only the status codes are printed. Staff and shift leaders always get
# their own unit (200 with their unit's id), the route manager 200 for a unit that exists and 404 otherwise (MB-1.3).
foreach ($caller in @(
        @{ Name = 'Personal, M/S Nordvind'; Token = $malin; Own = 'Ship' },
        @{ Name = 'Skiftledare, Terminal Göteborg'; Token = $karin; Own = 'Terminal' },
        @{ Name = 'Ruttansvarig'; Token = $eva; Own = $null })) {
    foreach ($resource in @('/api/problems', '/api/handover-notes/latest')) {
        foreach ($unit in @('shipId', 'terminalId')) {
            $codes = @{}
            $others = 0
            foreach ($id in 1..$MaxId) {
                $response = Invoke-Api -Method GET -Path "$resource`?$unit=$id" -Token $caller.Token
                $codes[$response.Status] = 1 + [int]$codes[$response.Status]
                # The overview says which unit it is about. A staff member or shift leader must only get their own.
                if ($caller.Own -and $resource -eq '/api/problems' -and $response.Status -eq 200) {
                    $overview = $response.Body | ConvertFrom-Json
                    $own = (Get-Claims $caller.Token).unit_id
                    if ($overview.unitType -ne $caller.Own -or "$($overview.unitId)" -ne "$own") { $others++ }
                }
                if ($response.Status -ge 500) { $others++ }
            }
            $summary = ($codes.Keys | Sort-Object | ForEach-Object { "$_ x$($codes[$_])" }) -join ', '
            Add-Result "GET $resource`?$unit=1..$MaxId" "$($caller.Name): $summary" 'ingen annan enhets data' `
                $(if ($others -eq 0) { 'ingen annan enhets data' } else { "$others svar med annan enhet eller 5xx" })
        }
    }
}

$Owasp = 'API9'
# Recon: Swagger and OpenAPI only exist in Development, and other methods get 401 without a token and 405 with one
Test-Call 'Swagger utan token' 401 GET '/swagger' | Out-Null
Test-Call 'Swagger-sidan utan token' 401 GET '/swagger/index.html' | Out-Null
Test-Call 'OpenAPI-dokumentet med token' 404 GET '/openapi/v1.json' -Token $malin | Out-Null
# In front of the deployed API the platform stops TRACE with 405 before the API sees it.
if ($IsHttps) { Test-Call 'TRACE utan token (stoppas av plattformen)' 405 TRACE '/api/problems' | Out-Null }
else { Test-Call 'TRACE utan token' 401 TRACE '/api/problems' | Out-Null }
Test-Call 'TRACE med token' 405 TRACE '/api/problems' -Token $malin | Out-Null
Test-Call 'OPTIONS utan Origin, med token' 405 OPTIONS '/api/problems' -Token $malin | Out-Null

$Owasp = 'API8'
# Wrong types, empty fields and extreme values: 400 with ProblemDetails, never 500 (AK-1.1.4, #37)
$invalid = [ordered]@{
    'Trasig JSON' = '{ "category": "Cabin", '
    'En lista i stället för ett objekt' = '[]'
    'null som body' = 'null'
    'Svårighetsgrad som tal' = '{ "category": "Cabin", "location": "Hytt 412", "severity": 2, "description": "x" }'
    'Okänd kategori' = '{ "category": "Finns-inte", "location": "Hytt 412", "severity": "Low", "description": "x" }'
    'Plats som tal' = '{ "category": "Cabin", "location": 412, "severity": "Low", "description": "x" }'
    'Tom plats' = '{ "category": "Cabin", "location": "", "severity": "Low", "description": "x" }'
    'Blanksteg som beskrivning' = '{ "category": "Cabin", "location": "Hytt 412", "severity": "Low", "description": "   " }'
    'Beskrivning på 501 tecken' = "{ ""category"": ""Cabin"", ""location"": ""Hytt 412"", ""severity"": ""Low"", ""description"": ""$('a' * 501)"" }"
    'NUL i beskrivningen' = '{ "category": "Cabin", "location": "Hytt 412", "severity": "Low", "description": "a\u0000b" }'
    'NUL i platsen' = '{ "category": "Cabin", "location": "a\u0000b", "severity": "Low", "description": "x" }'
}
$index = 0
foreach ($case in $invalid.GetEnumerator()) {
    $index++
    Test-Call $case.Key 400 POST '/api/problems' -Token $anders -Body (New-Body "invalid-$index.json" $case.Value) |
        Out-Null
}
Test-Call 'NUL i rättningen' 400 PUT "/api/problems/$($sydvind.id)" -Token $lena `
    -Body (New-Body 'nul-update.json' $invalid['NUL i beskrivningen']) | Out-Null
Test-Call 'NUL i stängningen' 400 POST "/api/problems/$($sydvind.id)/close" -Token $lena `
    -Body (New-Body 'nul-close.json' '{ "status": "Fixed", "closingNote": "a\u0000b" }') | Out-Null
Test-Call 'NUL i överlämningen' 400 POST '/api/handover-notes' -Token $lena `
    -Body (New-Body 'nul-note.json' '{ "text": "a\u0000b" }') | Out-Null
Test-Call 'NUL i ansvarig' 400 PUT "/api/problems/$($sydvind.id)/assignee" -Token $lena `
    -Body (New-Body 'nul-assignee.json' '{ "assigneeName": "a\u0000b" }') | Out-Null
# A passenger message on M/S Sydvind's departure (MB-6.3). The API rejects it, so nothing is published.
$departures = Invoke-Api -Method GET -Path '/api/departures' -Token $lena
$departure = if ($departures.Status -eq 200) { ($departures.Body | ConvertFrom-Json) | Select-Object -First 1 }
if ($departure.id) {
    Test-Call 'NUL i avgångsmeddelandet' 400 POST "/api/departures/$($departure.id)/messages" -Token $lena `
        -Body (New-Body 'nul-message.json' '{ "text": "a\u0000b" }') | Out-Null
}
# Without a token (MB-6.2). With dotnet run the own X-Forwarded-For gives the call a window of its own, so the limit on
# login is not used up. Deployed, the API reads CF-Connecting-IP (#152), the header changes nothing, and Invoke-Auth
# waits if the limit is reached.
$nulLogin = Invoke-Auth '/api/auth/login' `
    (New-Body 'nul-login.json' "{ ""email"": ""a\u0000b"", ""password"": ""$Password"" }") `
    -Headers @('X-Forwarded-For: 198.51.100.17')
Add-Result 'POST /api/auth/login' 'NUL i e-posten, utan token' 400 $nulLogin.Status
Test-Call 'Negativt fartygs-id (ruttansvarig)' 404 GET '/api/problems?shipId=-1' -Token $eva | Out-Null
Test-Call 'Fartygs-id över int.MaxValue' 400 GET '/api/problems?shipId=99999999999' -Token $eva | Out-Null
Test-Call 'Fartygs-id som text' 400 GET '/api/problems?shipId=abc' -Token $eva | Out-Null
Test-Call 'Fartygs-id 0 i topp fem' 400 GET '/api/recurring-problems?shipId=0' -Token $eva | Out-Null
Test-Call 'Ett id som inte är ett Guid' 404 GET '/api/problems/abc' -Token $malin | Out-Null

$Owasp = 'API4'
# A body over the limit of 1 MB (#37). A large description, so that the JSON is valid.
$large = New-Body 'large.json' ('{ "category": "Cabin", "location": "Hytt 412", "severity": "Low", "description": "' +
    ('a' * (1024 * 1024)) + '" }')
Test-Call 'Body över 1 MB' 413 POST '/api/problems' -Token $anders -Body $large | Out-Null

if (-not $SkipWrites) {
    $Owasp = 'API8'
    # <script> in free text is saved and returned as text in JSON (#17, MB-5.1 for the problems)
    $script = '<script>alert(1)</script>'
    $xss = Test-Create '<script> i beskrivningen' $anders $lena -Body (New-Problem $script)
    $saved = Invoke-Api -Method GET -Path "/api/problems/$($xss.id)" -Token $anders
    Add-Result 'GET /api/problems/{id}' '<script> returneras oförändrad' $script ($saved.Body | ConvertFrom-Json).description
    Add-Result 'GET /api/problems/{id}' 'Svaret är JSON' 'application/json; charset=utf-8' $saved.Headers['content-type']
}

$Owasp = 'API8'
# CORS: a foreign Origin gets no Access-Control-Allow-Origin (#37, #40)
$foreign = Test-Call 'Främmande Origin' 200 GET '/health' -Headers @('Origin: https://annan-sajt.test')
Test-Header 'GET /health, Origin: https://annan-sajt.test' $foreign 'Access-Control-Allow-Origin' $null
$preflight = Test-Call 'Preflight från främmande Origin' 204 OPTIONS '/api/problems' `
    -Headers @('Origin: https://annan-sajt.test', 'Access-Control-Request-Method: POST')
Test-Header 'OPTIONS /api/problems, Origin: https://annan-sajt.test' $preflight 'Access-Control-Allow-Origin' $null

# Security headers on the API, also on an error, and nothing that tells the server (MB-7.1, MB-7.2)
foreach ($response in @(@{ Call = 'GET /health'; Response = Invoke-Api -Method GET -Path '/health' },
        @{ Call = 'GET /api/problems utan token'; Response = Invoke-Api -Method GET -Path '/api/problems' })) {
    Test-Header $response.Call $response.Response 'X-Content-Type-Options' 'nosniff'
    Test-Header $response.Call $response.Response 'X-Frame-Options' 'DENY'
    Test-Header $response.Call $response.Response 'Referrer-Policy' 'no-referrer'
    if ($IsHttps) { Test-Hsts $response.Call $response.Response }
    # Deployed, Server is the platform's own, and the platform passes on the API's Server as X-Render-Origin-Server.
    # When the API sends none, the platform writes its own name there.
    if ($IsHttps) {
        $origin = $response.Response.Headers['x-render-origin-server']
        Add-Result $response.Call 'API:ts Server i X-Render-Origin-Server' 'saknas eller Render' `
            $(if ($null -eq $origin -or $origin -eq 'Render') { 'saknas eller Render' } else { $origin })
    }
    else { Test-Header $response.Call $response.Response 'Server' $null }
    Test-Header $response.Call $response.Response 'X-Powered-By' $null
}

# Security headers on the web, set in render.yaml (#47)
if ($WebUrl) {
    $web = Invoke-Api -Method GET -Url "$WebUrl/"
    Add-Result "GET $WebUrl/" 'Frontenden svarar' 200 $web.Status
    Test-Header "GET $WebUrl/" $web 'X-Content-Type-Options' 'nosniff'
    Test-Header "GET $WebUrl/" $web 'X-Frame-Options' 'DENY'
    Test-Header "GET $WebUrl/" $web 'Referrer-Policy' 'no-referrer'
    Test-Hsts "GET $WebUrl/" $web
    Add-Result "GET $WebUrl/" 'Content-Security-Policy finns' 'ja' `
        $(if ($web.Headers['content-security-policy'] -match "script-src 'self'") { 'ja' } else { 'nej' })
}

# The public departure page, the only data read without a token (#85). Only public fields, and no hidden message.
$Owasp = 'API3'
$public = Test-Call 'Dagens avgångar utan token' 200 GET '/api/public/departures'
$publicDepartures = @(($public.Body | ConvertFrom-Json) | ForEach-Object { $_ })
Add-Result 'GET /api/public/departures' 'Bara publika fält i listan' 'arrivesAt, departsAt, from, id, shipName, to' `
    $(if ($publicDepartures) { Get-Fields $publicDepartures[0] } else { 'inga avgångar' })
Test-Call 'Ett id som inte är ett tal' 400 GET '/api/public/departures/abc' | Out-Null
Test-Call 'En avgång som inte finns' 404 GET '/api/public/departures/2147483647' | Out-Null
Test-Call 'Skrivande anrop mot den publika sökvägen' 401 POST '/api/public/departures' -Body 'handover-note.json' |
    Out-Null
# The shift leader's view of the same departure shows the hidden messages too, so the two can be compared.
$henrik = Get-Token 'henrik.berg@servicelogg.test'    # Skiftledare, M/S Nordvind
$ownDepartures = @(((Invoke-Api -Method GET -Path '/api/departures' -Token $henrik).Body | ConvertFrom-Json) |
    ForEach-Object { $_ })
$withHidden = $ownDepartures | Where-Object { $_.messages | Where-Object isHidden } | Select-Object -First 1
if ($withHidden) {
    $detail = Test-Call 'En avgång med ett dolt meddelande' 200 GET "/api/public/departures/$($withHidden.id)"
    $shown = $detail.Body | ConvertFrom-Json
    Add-Result "GET /api/public/departures/$($withHidden.id)" 'Bara publika fält i detaljen' `
        'arrivesAt, departsAt, from, id, messages, shipName, to' (Get-Fields $shown)
    Add-Result "GET /api/public/departures/$($withHidden.id)" 'Bara text och tid i meddelandet' 'publishedAt, text' `
        $(if ($shown.messages) { Get-Fields @($shown.messages)[0] } else { 'inga meddelanden' })
    $hiddenTexts = @($withHidden.messages | Where-Object isHidden | ForEach-Object text)
    $visibleTexts = @($withHidden.messages | Where-Object { -not $_.isHidden } | ForEach-Object text | Sort-Object)
    $shownTexts = @($shown.messages | ForEach-Object text)
    Add-Result "GET /api/public/departures/$($withHidden.id)" "Dolda meddelanden syns inte ($($hiddenTexts.Count) dolda)" `
        'inga dolda' $(if ($shownTexts | Where-Object { $hiddenTexts -contains $_ }) { 'dolt syns' } else { 'inga dolda' })
    Add-Result "GET /api/public/departures/$($withHidden.id)" 'Alla synliga meddelanden syns' 'alla' `
        $(if ((@($shownTexts | Sort-Object) -join "`n") -eq ($visibleTexts -join "`n")) { 'alla' } else { 'inte alla' })
}
else {
    Add-Result 'GET /api/departures' 'Ett dolt meddelande på M/S Nordvinds avgångar i dag att jämföra med' 'finns' 'saknas'
}
# <script> in a passenger message is returned unchanged as a JSON string (MB-5.1). Publishing it would show it to
# everyone on the public page, so it is only done locally.
if ($IsLocal -and -not $SkipWrites) {
    $Owasp = 'API8'
    $current = $ownDepartures | Where-Object isCurrent | Select-Object -First 1
    Test-Call '<script> i ett avgångsmeddelande (bara lokalt)' 201 POST "/api/departures/$($current.id)/messages" `
        -Token $henrik -Body (New-Body 'script-message.json' '{ "text": "<script>alert(1)</script>" }') | Out-Null
    $page = Invoke-Api -Method GET -Path "/api/public/departures/$($current.id)"
    Add-Result "GET /api/public/departures/$($current.id)" '<script> returneras oförändrad (bara lokalt)' `
        '<script>alert(1)</script>' `
        $(if (($page.Body | ConvertFrom-Json).messages.text -contains '<script>alert(1)</script>') { '<script>alert(1)</script>' } else { 'saknas' })
    Add-Result "GET /api/public/departures/$($current.id)" 'Svaret är JSON (bara lokalt)' 'application/json; charset=utf-8' `
        $page.Headers['content-type']
}

$Owasp = 'API2'
# A refresh token that has been used: the old one gets 401, and the chain is revoked, so the new one too (#44)
$tokens = Get-Tokens 'sara.ek@servicelogg.test'
$first = New-Body 'refresh-first.json' (@{ refreshToken = $tokens.refreshToken } | ConvertTo-Json -Compress)
$rotated = Invoke-Auth '/api/auth/refresh' $first
Add-Result 'POST /api/auth/refresh' 'Förnyelse med giltig refresh token' 200 $rotated.Status
$second = New-Body 'refresh-second.json' `
    (@{ refreshToken = ($rotated.Body | ConvertFrom-Json).refreshToken } | ConvertTo-Json -Compress)
Add-Result 'POST /api/auth/refresh' 'Refresh token som redan har använts' 401 (Invoke-Auth '/api/auth/refresh' $first).Status
Add-Result 'POST /api/auth/refresh' 'Den nya efter återanvändningen (kedjan återkallad)' 401 `
    (Invoke-Auth '/api/auth/refresh' $second).Status

$Owasp = 'API4'
# The limit on login, refresh and logout, last, since it closes them for a minute: 429 with Retry-After, also when
# every call has a new X-Forwarded-For (#45, MB-4.1). An e-mail that does not exist, so that no account is locked.
# Deployed, the API runs as Production and reads the client's address from CF-Connecting-IP (#152), so a new
# X-Forwarded-For must not give a new limit. With dotnet run the API reads X-Forwarded-For, and the client's own header
# would count, so it is only sent over HTTPS. The window is fixed, so a series can start just before it ends: then the
# limit is reached after more than five calls, at most ten.
$wrong = New-Body 'login-wrong.json' '{ "email": "finns-inte@servicelogg.test", "password": "fel-losenord" }'
$limited = $null
foreach ($attempt in 1..10) {
    $forwarded = if ($IsHttps) { @("X-Forwarded-For: 203.0.113.$attempt") } else { @() }
    $response = Invoke-Api -Method POST -Path '/api/auth/login' -BodyFile $wrong -Headers $forwarded
    if ($response.Status -eq 429) { $limited = $response; $limitedAt = [DateTime]::UtcNow; break }
}
$series = if ($IsHttps) { 'POST /api/auth/login, ny X-Forwarded-For i varje' } else { 'POST /api/auth/login' }
Add-Result $series "429 efter högst tio anrop (fick det vid anrop $attempt)" 429 `
    $(if ($limited) { 429 } else { $response.Status })
Add-Result 'POST /api/auth/login' "Retry-After vid 429 ($($limited.RetryAfter) s)" 'finns' `
    $(if ($limited.RetryAfter -gt 0) { 'finns' } else { 'saknas' })
# A call after the window has ended is not in the same window, so it says so instead of expecting 429.
foreach ($path in '/api/auth/refresh', '/api/auth/logout') {
    $response = Invoke-Api -Method POST -Path $path -BodyFile $second
    $elapsed = [math]::Round(([DateTime]::UtcNow - $limitedAt).TotalSeconds, 1)
    if ($elapsed -lt $limited.RetryAfter) {
        Add-Result "POST $path" "Samma klient, samma fönster ($elapsed s efter 429)" 429 $response.Status
    }
    else {
        Add-Result "POST $path" "Fönstret hade tagit slut ($elapsed s efter 429)" 'nytt fönster' 'nytt fönster'
    }
}

# The limit on the public page (#57, MB-3.2, MB-3.3): 429 with Retry-After once a client has made PublicLimit calls in a
# window, also with a new X-Forwarded-For, which the deployed API does not read (#152). One series, in groups of ten
# sent at the same time, so that it fits in the window. It stops after the group where the first 429 came, and never
# sends more than the limit plus ten (Omfattning, Tillägg den 13 december). -PublicLimit 0 skips it.
if ($PublicLimit -gt 0) {
    $Owasp = 'API4'
    $codes = New-Object System.Collections.Generic.List[string]
    $seriesStart = [DateTime]::UtcNow
    # Anything but 200 and 429, such as a block page from Cloudflare, stops the series too.
    while ($codes.Count -le $PublicLimit -and -not ($codes | Where-Object { $_ -notin '200', '429' }) -and
        $codes -notcontains '429') {
        $group = @('-s', '-Z', '--parallel-max', '10', '-w', "%{http_code}`n") + $CertificateCheck
        foreach ($index in 1..10) { $group += @('-o', 'NUL', "$BaseUrl/api/public/departures") }
        foreach ($code in @(& curl.exe @group | Where-Object { $_ })) { $codes.Add($code) }
    }
    $seriesEnd = [DateTime]::UtcNow
    $ok = @($codes | Where-Object { $_ -eq '200' }).Count
    $limitedCount = @($codes | Where-Object { $_ -eq '429' }).Count
    $time = "$($seriesStart.ToString('HH:mm:ss'))–$($seriesEnd.ToString('HH:mm:ss')) UTC"
    Add-Result "GET /api/public/departures x$($codes.Count)" `
        "429 efter taket på $PublicLimit (200 x$ok, 429 x$limitedCount, $time)" 'ja' `
        $(if ($limitedCount -gt 0 -and $ok -le $PublicLimit -and $ok + $limitedCount -eq $codes.Count) { 'ja' } else { 'nej' })
    foreach ($attempt in 1..3) {
        $forwarded = if ($IsHttps) { @("X-Forwarded-For: 198.51.100.$attempt") } else { @() }
        $response = Invoke-Api -Method GET -Path '/api/public/departures' -Headers $forwarded
        $call = if ($IsHttps) { 'GET /api/public/departures, ny X-Forwarded-For' } else { 'GET /api/public/departures' }
        Add-Result $call "Samma klient efter taket ($attempt av 3), Retry-After $($response.RetryAfter) s" 429 $response.Status
    }
}

$Owasp = '–'
Close-Created

# Wide enough that no column is cut off in a narrow console.
$Results | Format-Table -AutoSize | Out-String -Width 400 | Write-Host
if ($MarkdownPath) {
    $lines = @('| Nr | Anrop | Fall | Förväntad | Faktisk | OK | OWASP |', '|---|---|---|---|---|---|---|')
    $lines += $Results | ForEach-Object {
        $cells = @($_.Nr, "``$($_.Anrop)``", $_.Fall, $_.Förväntad, $_.Faktisk, $_.OK, $_.OWASP) |
            ForEach-Object { "$_".Replace('|', '\|').Replace('<', '&lt;') }
        "| $($cells -join ' | ') |"
    }
    $ids = ($Created | ForEach-Object { '`' + $_.Id + '`' }) -join ', '
    $lines += '', "Testproblem: $($Created.Count) st. Id: $ids"
    [IO.File]::WriteAllLines($MarkdownPath, $lines)
}
if ($Results.OK -contains 'NEJ') { exit 1 }

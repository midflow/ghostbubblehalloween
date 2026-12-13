param([string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot))

$ErrorActionPreference = 'Stop'
function Assert-ConnectedBoard([int[]]$Tiles, [int]$Mode, [int]$Level) {
    $visited = New-Object 'Collections.Generic.HashSet[int]'
    $pending = New-Object 'Collections.Generic.Queue[int]'
    $occupied = 0
    for ($index = 0; $index -lt $Tiles.Count; $index++) {
        if ($Tiles[$index] -eq 0) { continue }
        $occupied++
        if (($Mode -eq 0 -and $index -lt 11) -or $Tiles[$index] -eq 7) {
            [void]$visited.Add($index)
            $pending.Enqueue($index)
        }
    }

    while ($pending.Count -gt 0) {
        $index = $pending.Dequeue()
        $row = [int][math]::Floor($index / 11)
        $column = $index % 11
        $stagger = if ($row % 2 -eq 1) { 1 } else { -1 }
        $neighbors = @(@(0, -1), @(0, 1), @(-1, 0), @(-1, $stagger), @(1, 0), @(1, $stagger))
        foreach ($offset in $neighbors) {
            $nextRow = $row + $offset[0]
            $nextColumn = $column + $offset[1]
            if ($nextRow -lt 0 -or $nextRow -ge 70 -or $nextColumn -lt 0 -or $nextColumn -ge 11) { continue }
            $next = $nextRow * 11 + $nextColumn
            if ($Tiles[$next] -gt 0 -and $visited.Add($next)) { $pending.Enqueue($next) }
        }
    }

    if ($visited.Count -ne $occupied) {
        throw "Level $Level has $($occupied - $visited.Count) bubbles detached at the start."
    }
}

$levelFolder = Join-Path $ProjectRoot 'Assets/SweetHalloween/Resources/Levels'
$levels = @(Get-ChildItem -LiteralPath $levelFolder -Filter '*.txt')
$expected = 1..99
$actual = @($levels | ForEach-Object {
    if ($_.BaseName -notmatch '^[1-9][0-9]?$') { throw "Invalid level filename $($_.Name)" }
    [int]$_.BaseName
})
if ($levels.Count -ne 99 -or (Compare-Object $expected $actual)) {
    throw 'Campaign must contain exactly levels 1–99.'
}

$links = @{}
foreach ($line in Get-Content -LiteralPath (Join-Path $ProjectRoot 'Assets/SweetHalloween/Resources/LegacyLinks.txt')) {
    $fields = [int[]]($line -split ' ')
    $id = $fields[0]
    if ($id -notin 1..55 -or $links.ContainsKey($id) -or $fields.Count -lt 3) { throw "Invalid legacy link $line" }
    $links[$id] = $fields[2..($fields.Length-1)]
}
$layouts = @{}
$original = @{}
$modes = @(0, 0)
$chapterModes = @(0, 0, 0, 0, 0, 0)
foreach ($file in $levels) {
    $number = [int]$file.BaseName
    [xml]$xml = [IO.File]::ReadAllText($file.FullName)
    $settings = @{}
    foreach ($property in $xml.SelectNodes('/map/properties/property')) {
        if ($settings.ContainsKey($property.name)) { throw "Duplicate property $($property.name) in level $number" }
        $settings[$property.name] = if ($property.name -eq 'OPENING_SHOTS') { $property.value } else { [int]$property.value }
    }
    foreach ($key in 'GM', 'COLORS', 'LMT', 'STAR1', 'STAR2', 'STAR3') {
        if (!$settings.ContainsKey($key)) { throw "Level $number is missing $key" }
    }
    $mode = $settings.GM
    if ($mode -notin 0, 1 -or $settings.COLORS -notin 2..5 -or $settings.LMT -le 0 -or
        $settings.STAR1 -le 0 -or $settings.STAR1 -ge $settings.STAR2 -or $settings.STAR2 -ge $settings.STAR3) {
        throw "Invalid settings in level $number"
    }
    $tiles = @($xml.SelectNodes('/map/layer/data/tile') | ForEach-Object { [int]$_.gid })
    if ($xml.map.width -ne '11' -or $xml.map.height -ne '70' -or $tiles.Count -ne 770) {
        throw "Invalid grid dimensions in level $number"
    }
    $validTiles = (0..7) + (11..15) + @(20)
    if (@($tiles | Where-Object { $_ -notin $validTiles }).Count) {
        throw "Unknown tile in level $number"
    }
    if ($number -in ((1..5) + @(56, 70)) -or $settings.ContainsKey('OPENING_SHOTS')) {
        if ($settings.OPENING_SHOTS -notmatch '^[1-5](,[1-5])+$') {
            throw "Level $number needs at least two valid opening shot colors"
        }
        foreach ($shot in ($settings.OPENING_SHOTS -split ',')) {
            if ([int]$shot -notin $tiles) { throw "Opening color $shot is absent from level $number" }
        }
    }
    $ghosts = @($tiles | Where-Object { $_ -eq 7 }).Count
    if ($ghosts -ne $mode -or !(@($tiles | Where-Object { $_ -in 1..6 }).Count)) {
        throw "Missing or invalid objectives in level $number"
    }
    if ($mode -eq 0 -and @($tiles[0..10] | Where-Object { $_ -in 1..6 }).Count -lt 6) {
        throw "Level $number needs at least six top-row targets"
    }
    if ($number -lt 56 -and @($tiles | Where-Object { $_ -gt 7 }).Count) {
        throw "Unexpected obstacle in legacy level $number"
    }
    $raw = $tiles -join ','
    if ($original.ContainsKey($raw)) { throw "Duplicate original layout at $number" }
    $original[$raw] = $number
    foreach ($cell in $links[$number]) {
        if ($cell -lt 11 -or $cell -ge 770 -or $tiles[$cell] -ne 0) { throw "Invalid link $number/$cell" }
        $tiles[$cell] = 6
    }
    Assert-ConnectedBoard $tiles $mode $number
    $layout = $tiles -join ','
    if ($layouts.ContainsKey($layout)) {
        throw "Duplicate layout at levels $($layouts[$layout]) and $number"
    }
    $layouts[$layout] = $number
    $modes[$mode]++
    if ($number -ge 56) {
        $chapter = if ($number -lt 70) { 0 } elseif ($number -lt 85) { 1 } else { 2 }
        $chapterModes[2 * $chapter + $mode]++
    }
}
if (($modes -join ',') -ne '54,45' -or ($chapterModes -join ',') -ne '7,7,8,7,7,8') {
    throw "Unexpected mode distribution ($($modes -join ',') / $($chapterModes -join ','))"
}
$scene = [IO.File]::ReadAllText((Join-Path $ProjectRoot 'Assets/SweetHalloween/Scenes/map.unity'))
$markerIds = @([regex]::Matches($scene, 'propertyPath: Number\s+value: (\d+)') | ForEach-Object {
    [int]$_.Groups[1].Value
})
if ($markerIds.Count -ne 55 -or (Compare-Object (1..55) $markerIds) -or
    $scene -notmatch 'propertyPath: Count\s+value: 99') {
    throw 'Map must contain the original 55 markers and configure 99 campaign levels.'
}
Write-Output 'Validated 99 unique levels, objectives, tiles, opening shots, effective connectivity for all boards, chapter distribution and map configuration.'


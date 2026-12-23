# Create a separate Unity project without touching the source project.
[CmdletBinding()]
param(
    [Parameter(Mandatory, Position = 0)]
    [ValidatePattern('^[A-Za-z][A-Za-z0-9]{0,49}$')]
    [string]$Name,
    [ValidatePattern('^[A-Za-z][A-Za-z0-9]{0,49}$')]
    [string]$Company = 'DefaultCompany',
    [string]$Parent = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = 'Stop'
if ($Name -match '^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])$') {
    throw "Reserved Windows name: $Name"
}
$base = (Resolve-Path -LiteralPath $Parent).ProviderPath
$target = Join-Path $base $Name
if (Test-Path -LiteralPath $target) { throw "Destination already exists: $target" }

$items = @(
    'Assets', 'Packages', 'ProjectSettings', 'document/skills', 'document/GAME_FOUNDATION.md',
    'AGENTS.md', '.gitignore', '.gitattributes', 'New-Game.ps1',
    'Tools/NuGet/.gitignore', 'Tools/NuGet/GamePackages.csproj', 'Tools/NuGet/packages.lock.json'
)
foreach ($item in $items) {
    $path = Join-Path $PSScriptRoot $item
    if (!(Test-Path -LiteralPath $path)) { throw "Missing template file: $path" }
    if ($target.StartsWith($path + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Choose a parent outside $item."
    }
}

$settingsPath = 'ProjectSettings/ProjectSettings.asset'
$settings = [IO.File]::ReadAllText((Join-Path $PSScriptRoot $settingsPath))
$fields = @{
    productGUID = [guid]::NewGuid().ToString('N')
    productName = $Name
    companyName = $Company
    metroPackageName = $Name
    metroApplicationDescription = $Name
    templateDefaultScene = 'Assets/Game/Scenes/Boot.unity'
    cloudProjectId = ''
    organizationId = ''
    projectName = ''
    clonedFromGUID = '00000000000000000000000000000000'
    ps4Passcode = [guid]::NewGuid().ToString('N')
}
foreach ($key in $fields.Keys) {
    $pattern = "(?m)^  $key[ ]*:[^\r\n]*"
    if ([regex]::Matches($settings, $pattern).Count -ne 1) { throw "Check Unity setting: $key" }
    $settings = [regex]::Replace($settings, $pattern, "  $($key): $($fields[$key])")
}
$identifier = "com.$Company.$Name".ToLowerInvariant()
$pattern = '(?m)(^  applicationIdentifier:\r?\n    Standalone:)[^\r\n]*'
if ($settings -notmatch $pattern) { throw 'Check the Unity application identifier format.' }
$settings = [regex]::Replace($settings, $pattern, '$1 ' + $identifier)

# The repository has a separate GitHub landing page. Generated copies carry only the template guide.
$readme = Join-Path $PSScriptRoot 'TEMPLATE.md'
if (!(Test-Path -LiteralPath $readme)) { $readme = Join-Path $PSScriptRoot 'README.md' }
$guide = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'document/README.md'))
$guide = $guide -replace '(?m)^## [^\r\n]+\r?\n\r?\n[^\r\n]*\(FOUNDATION_CANDIDATES\.md\)[^\r\n]*\r?\n\r?\n', ''
New-Item -ItemType Directory -Path $target | Out-Null
foreach ($folder in 'Tools/NuGet','document') {
    [IO.Directory]::CreateDirectory((Join-Path $target $folder)) | Out-Null
}
foreach ($item in $items) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $item) -Destination (Join-Path $target $item) -Recurse -Force
}
Copy-Item -LiteralPath $readme -Destination (Join-Path $target 'README.md')
$utf8 = [Text.UTF8Encoding]::new($false)
[IO.File]::WriteAllText((Join-Path $target $settingsPath), $settings, $utf8)
[IO.File]::WriteAllText((Join-Path $target 'document/README.md'), $guide, $utf8)
Write-Output $target

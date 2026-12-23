#Requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Output,
    [switch]$SyncGitPackages
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
if (Test-Path -LiteralPath $out) { throw "Choose a new directory: $out" }
if (!$out.StartsWith((Join-Path $root 'Builds') + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Use an output directory under Builds.'
}
$game = Join-Path $root 'Assets/Game'
$pkg = Join-Path $out 'Foundation/package'
$sample = "$pkg/Samples~/GameFlow"
$r3 = Join-Path $out 'R3/package'
function Write-PackageFile($path, $text) {
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path)) | Out-Null
    [IO.File]::WriteAllText($path, $text, [Text.UTF8Encoding]::new($false))
}
function Copy-PackageFile($source, $path) {
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path)) | Out-Null
    [IO.File]::Copy($source, $path)
}
function Edit-PackageFile($path, $pattern, $replacement) {
    $text = [IO.File]::ReadAllText($path)
    if ($text -cnotmatch $pattern) { throw "Source layout changed: $path ($pattern)" }
    Write-PackageFile $path ($text -creplace $pattern, $replacement)
}
# Keep the original asset GUIDs. Only the sample Input Actions need a new GUID
# because a Unity 2D project can already contain the same default input asset.
$inputGuid = '68a5fec9184040908b6db57d46b330f4'
$oldGuid = (Select-String -LiteralPath "$root/Assets/InputSystem_Actions.inputactions.meta" -Pattern '^guid: (.+)$').Matches.Groups[1].Value
foreach ($file in Get-ChildItem $game -Recurse -File) {
    $rel = [IO.Path]::GetRelativePath($game,$file.FullName).Replace('\','/')
    if ($rel -match 'BootPlayMode\.cs|^Test\.meta$') { continue }
    if ($rel -match '^Test/(Scene[/.]|Foundation/(TimingRuleTests|LayerBoundaryTests)\.)') {
        $dest = "$sample/Tests/" + $rel.Substring(5)
    } elseif ($rel -match '^Test/') {
        $dest = "$pkg/Tests/Editor/" + $rel.Substring(5)
    } elseif ($rel -match '^(Scenes[/.]|Core/MainGame/TimingRule\.|(View|Presenter)/(MainGame|Title|Result)[/.]|Bootstrap/Scenes/(Title|MainGame|Result)Bootstrap\.)') {
        $dest = "$sample/$rel"
    } else {
        $dest = "$pkg/Runtime/$rel"
    }
    Copy-PackageFile $file.FullName $dest
}
foreach ($suffix in '','.meta') {
    Copy-PackageFile "$root/Assets/InputSystem_Actions.inputactions$suffix" "$sample/Foundation.inputactions$suffix"
}
$meta = "$sample/Foundation.inputactions.meta"
Edit-PackageFile $meta $oldGuid $inputGuid
Edit-PackageFile $meta 'generateWrapperCode: 1' 'generateWrapperCode: 0'
Edit-PackageFile $meta 'wrapperCodePath: [^\r\n]*' 'wrapperCodePath: '
foreach ($scene in 'Title','MainGame','Result') {
    $path = "$sample/Scenes/$scene.unity"
    Edit-PackageFile $path $oldGuid $inputGuid
    Edit-PackageFile $path "Game\.(Bootstrap|View)::(Game\.\1\.$scene(Bootstrap|View))" 'Foundation.Demo::$2'
}
# No writes to the host Addressables catalog, boot override or default save file.
Edit-PackageFile "$sample/Scenes/Title.unity" 'startEffect: SE_test' 'startEffect: '
Edit-PackageFile "$sample/Scenes/Boot.unity" 'startupMusic: BGM_light_song' 'startupMusic: '
$app = "$pkg/Runtime/Bootstrap/Application/AppBootstrap.cs"
Edit-PackageFile $app '(?s)#if UNITY_EDITOR\s+destination = BootPlayMode.Destination;\s+#endif' ''
Edit-PackageFile $app '"demo.json"' '"game-foundation-demo.json"'
$input = "$pkg/Runtime/Infrastructure/Input/GameInput.cs"
Write-PackageFile $input ("namespace Game.Infrastructure`n{`n" + [IO.File]::ReadAllText($input) + "`n}`n")
$tests = "$pkg/Tests/Editor"
foreach ($test in 'Services/AdditionalServiceTests','Fade/FadeTests') {
    Edit-PackageFile "$tests/$test.cs" 'Assets/Game/Infrastructure/' 'Packages/com.jeffrey.game.foundation/Runtime/Infrastructure/'
}
Edit-PackageFile "$tests/Foundation/FoundationTests.cs" 'Where\(a => a.name.StartsWith\("Game\."\)\)' 'Where(a => expected.ContainsKey(a.name))'
Edit-PackageFile "$pkg/Runtime/Infrastructure/Scene/SceneLoader.cs" '(?m)^\[assembly: .*InternalsVisibleTo\("Game.Test"\)\]' ('$0' + "`n" + '[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Foundation.Demo.Tests")]')
$sceneTests = "$sample/Tests/Scene/SceneLoaderTests.cs"
Edit-PackageFile $sceneTests 'public sealed class SceneLoaderTests\s*\{' ('$0' + "`n" + '        private static string DemoRoot => System.IO.Path.GetDirectoryName(UnityEditor.AssetDatabase.GUIDToAssetPath("' + $inputGuid + '")).Replace((char)92, (char)47);')
Edit-PackageFile $sceneTests '\$?"Assets/Game/Scenes/' '$"{DemoRoot}/Scenes/'
Edit-PackageFile $sceneTests '"Assets/InputSystem_Actions.inputactions"' 'DemoRoot + "/Foundation.inputactions"'
$definition = Get-Content "$game/Test/Game.Test.asmdef" -Raw | ConvertFrom-Json
$definition.name = 'Foundation.Demo.Tests'
$definition.references += 'Foundation.Demo'
Write-PackageFile "$sample/Tests/Foundation.Demo.Tests.asmdef" ($definition | ConvertTo-Json)
Write-PackageFile "$sample/Foundation.Demo.asmdef" (@{ name='Foundation.Demo';references=@('Game.Core','Game.View','Game.Presenter','Game.Infrastructure','Game.Bootstrap','Unity.TextMeshPro','UnityEngine.UI','Unity.InputSystem','UniTask') } | ConvertTo-Json)

Copy-Item -LiteralPath "$root/Tools/Foundation/Editor" -Destination "$pkg/Editor" -Recurse
Copy-PackageFile "$root/Tools/Foundation/package.json" "$pkg/package.json"
Copy-PackageFile "$root/document/UPM.md" "$pkg/README.md"
Copy-PackageFile "$root/document/UPM.md" "$pkg/Documentation~/index.md"
$guide = "$pkg/Documentation~/Guide"
Copy-Item -LiteralPath "$root/Tools/Foundation/Guide" -Destination $guide -Recurse
Copy-Item -LiteralPath "$root/document/skills" -Destination "$guide/skills" -Recurse
$conventions = "$guide/skills/unity-conventions/SKILL.md"
Edit-PackageFile $conventions '生成先は Assets/Game/Infrastructure/Input/GameInput.cs に固定する。' 'UPM 版の GameInput は同梱済み。サンプルで再生成しない。'
Edit-PackageFile $conventions 'Assets/InputSystem_Actions.inputactions' 'サンプルの Foundation.inputactions'
Edit-PackageFile $conventions '(?m)^- 実装例は \[InputHub\].*$' '- パッケージ内の Runtime/Infrastructure/Input/InputHub.cs と Runtime/Presenter/Scene/ScenePresenter.cs を参照する。'
foreach ($file in Get-ChildItem "$root/Assets/Plugins/NuGet" -File) {
    if ($file.Name -match '^(R3[.-]|Microsoft[.-]|System\.)') {
        Copy-PackageFile $file.FullName "$r3/Runtime/$($file.Name)"
    }
}
Write-PackageFile "$r3/package.json" (@{
    name='com.jeffrey.game.foundation.r3';displayName='Game Foundation R3 Dependencies';version='1.3.1'
    unity='6000.3';description='Optional R3 and .NET support assemblies. Do not combine with existing copies.'
} | ConvertTo-Json)
# Package cache folders are read-only. Supply stable metadata for generated files.
foreach ($package in $pkg,$r3) {
    foreach ($item in Get-ChildItem -LiteralPath $package -Recurse) {
        $rel = [IO.Path]::GetRelativePath($package,$item.FullName).Replace('\','/')
        if ($rel -match '\.meta$|^Documentation~|^Samples~$' -or (Test-Path -LiteralPath "$($item.FullName).meta")) { continue }
        $bytes = [Text.Encoding]::UTF8.GetBytes("$(Split-Path (Split-Path $package) -Leaf)/$rel")
        $guid = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)).Substring(0,32).ToLowerInvariant()
        $folder = if ($item.PSIsContainer) { "folderAsset: yes`n" } else { '' }
        Write-PackageFile "$($item.FullName).meta" "fileFormatVersion: 2`nguid: $guid`n$folder"
    }
    $manifest = Get-Content "$package/package.json" -Raw | ConvertFrom-Json
    $archive = "$out/$($manifest.name)-$($manifest.version).tgz"
    tar -czf $archive -C (Split-Path -Parent $package) package
    if ($LASTEXITCODE) { throw "Failed to create $archive" }
    Write-Output $archive
    if ($SyncGitPackages) {
        $destination = Join-Path $root "UPM/$($manifest.name)"
        # Never silently remove files from a previous release.
        if (Test-Path -LiteralPath $destination) {
            foreach ($existing in Get-ChildItem -LiteralPath $destination -File -Recurse -Force) {
                $relative = [IO.Path]::GetRelativePath($destination, $existing.FullName)
                if (!(Test-Path -LiteralPath (Join-Path $package $relative))) {
                    throw "Review stale file before syncing: $($existing.FullName)"
                }
            }
        }
        [IO.Directory]::CreateDirectory($destination) | Out-Null
        Get-ChildItem -LiteralPath $package -Force | Copy-Item -Destination $destination -Force -Recurse
        Write-Output $destination
    }
}
$project = & "$root/New-Game.ps1" -Name GameTemplate -Parent $out
[IO.Compression.ZipFile]::CreateFromDirectory($project,"$out/UnityGameTemplate.zip",[IO.Compression.CompressionLevel]::Optimal,$true)
Write-Output "$out/UnityGameTemplate.zip"

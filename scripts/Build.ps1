[CmdletBinding()]
param([switch]$Portable, [switch]$Browser, [switch]$Cable)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location -LiteralPath $root
try {
    function Invoke-DotNetChecked {
        & dotnet @args
        if ($LASTEXITCODE -ne 0) { throw "dotnet failed with exit code $LASTEXITCODE" }
    }
    function Invoke-PythonChecked {
        & python @args
        if ($LASTEXITCODE -ne 0) { throw "Python test failed with exit code $LASTEXITCODE" }
    }

    Invoke-DotNetChecked build SoundHop.slnx --configuration Release
    $checks = 'tests/bin/Release/net10.0-windows/Checks.dll'
    Invoke-DotNetChecked $checks
    Invoke-DotNetChecked $checks --window
    if ($Cable) { Invoke-DotNetChecked $checks --cable }
    if ($Browser) {
        Invoke-PythonChecked tests/browser.py
        Invoke-PythonChecked tests/verify_qr.py
        if ($Cable) { Invoke-PythonChecked tests/cable_browser.py }
    }

    $flavour = if ($Portable) { 'Portable' } else { 'Windows' }
    $version = ([xml](Get-Content -LiteralPath 'src/SoundHop.csproj' -Raw)).Project.PropertyGroup.Version
    $name = "SoundHop-$version-$flavour-x64"
    $folder = Join-Path $root "artifacts/$name"
    $staging = Join-Path $root ('out/publish-' + [Guid]::NewGuid().ToString('N'))
    $arguments = @('publish','src/SoundHop.csproj','-c','Release','-o',$staging,'-p:DebugType=None','-p:DebugSymbols=false')
    if ($Portable) {
        $arguments += @('-r','win-x64','--self-contained','true','-p:PublishSingleFile=true','-p:IncludeNativeLibrariesForSelfExtract=true')
    } else {
        $arguments += @('--self-contained','false','--no-restore')
    }
    Invoke-DotNetChecked @arguments
    $files = @('SoundHop.exe','HUONG-DAN.html')
    if (!$Portable) { $files += @('SoundHop.dll','SoundHop.deps.json','SoundHop.runtimeconfig.json') }
    [void][IO.Directory]::CreateDirectory($folder)
    $pack = foreach ($file in $files) {
        $path = Join-Path $staging $file
        if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing $file" }
        Copy-Item -LiteralPath $path -Destination $folder -Force
        Join-Path $folder $file
    }
    $zip = "$folder.zip"
    Compress-Archive -LiteralPath $pack -DestinationPath $zip -Force
    $verify = Join-Path $root ('out/check-' + [Guid]::NewGuid().ToString('N'))
    Expand-Archive -LiteralPath $zip -DestinationPath $verify
    $exe = Join-Path $verify 'SoundHop.exe'
    $test = Start-Process -FilePath $exe -ArgumentList '--self-test' -PassThru -WindowStyle Hidden
    if (!$test.WaitForExit(30000)) {
        $test.Kill()
        throw 'Timed out testing the extracted app'
    }
    if ($test.ExitCode -ne 0) { throw "Extracted executable test failed: $($test.ExitCode)" }
    Write-Output 'PASS extracted SoundHop.exe, help, Web UI and local audio stream'
    $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
    Set-Content -LiteralPath "$zip.sha256" -Encoding ascii -Value "$hash  $name.zip"
    Write-Output "$zip  SHA256 $hash"
}
finally { Pop-Location }

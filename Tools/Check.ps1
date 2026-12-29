$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$folder = Join-Path $root 'Assets\StreamingAssets\Host'
$engine = if ($env:WILDVEIL_EDITOR) {Split-Path $env:WILDVEIL_EDITOR} else {'D:\Tuanjie 2022.3.62t20\Editor'}
$mono = Join-Path $engine 'Data\MonoBleedingEdge\bin\mono.exe'
$node = Join-Path $folder 'node.exe'
$test = Join-Path ([IO.Path]::GetTempPath()) ("Wildveil-{0}.exe" -f [Guid]::NewGuid())
& $node "$PSScriptRoot\Validate.cjs"
if ($LASTEXITCODE) { throw 'Invalid asset' }
& $node "$PSScriptRoot\Rules.mjs"
if ($LASTEXITCODE) { throw 'Rule assertion failed' }
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo "/out:$test" "$PSScriptRoot\LinkTest.cs" "$root\Assets\Scripts\Wire.cs"
if ($LASTEXITCODE) { throw 'C# check failed' }
$port=$env:WILD_PORT
$solo=$env:WILD_SOLO
$parent=$env:WILD_PARENT
try {
    $env:WILD_PORT='18760'
    $env:WILD_SOLO='1'
    $env:WILD_PARENT="$PID"
    $service=Start-Process -FilePath $node -WorkingDirectory $folder -ArgumentList server.mjs -WindowStyle Hidden -PassThru
    Start-Sleep -Milliseconds 800
    if($service.HasExited) { throw 'Cannot open local test server on 18760' }
    & $mono $test
    if($LASTEXITCODE) { throw 'Network check failed' }
} finally {
    if($service -and !$service.HasExited) { $service.Kill() }
    $env:WILD_PORT=$port
    $env:WILD_SOLO=$solo
    $env:WILD_PARENT=$parent
    Remove-Item -LiteralPath $test -ErrorAction SilentlyContinue
}

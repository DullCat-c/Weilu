#requires -Version 7.2
param([string]$BuildPath,[string]$OutputPath)
$ErrorActionPreference='Stop'
$project=Split-Path $PSScriptRoot -Parent
$version=(Get-Content (Join-Path $project 'VERSION') -Raw).Trim()
if($version -notmatch '^\d+\.\d+\.\d+$'){throw 'Invalid VERSION'}
if(!$BuildPath){$BuildPath=Join-Path (Split-Path $project -Parent) "Weilu-$version"}
if(!$OutputPath){$OutputPath=Join-Path (Split-Path $project -Parent) "Releases/$version"}
$game=(Resolve-Path -LiteralPath $BuildPath).Path
if((Get-Content -LiteralPath (Join-Path $game VERSION) -Raw).Trim() -ne $version){throw 'Rebuild the player'}
$source=git -C $project rev-parse HEAD
if($LASTEXITCODE -or $source -notmatch '^[a-f0-9]{40}$' -or (git -C $project status --porcelain)){throw 'Commit the source first'}
$keys=[System.Security.Cryptography.CspParameters]::new(24)
$keys.KeyContainerName='Weilu.DullCat-c.Release.2026'
$keys.Flags=[Security.Cryptography.CspProviderFlags]::UseExistingKey
$signer=[Security.Cryptography.RSACryptoServiceProvider]::new($keys)
if($signer.ToXmlString($false) -cne (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'release.pub.xml') -Raw).Trim()){throw 'Signing key mismatch'}

# Keep the portable debug record reproducible without publishing the build machine's user directory.
$managed=Join-Path $game '伪鹿_Data/Managed/Assembly-CSharp.dll'
$bytes=[IO.File]::ReadAllBytes($managed)
$reader=[Reflection.PortableExecutable.PEReader]::new([IO.MemoryStream]::new($bytes))
try{
    foreach($record in $reader.ReadDebugDirectory()){
        if($record.Type -ne 'CodeView'){continue}
        $path=$reader.ReadCodeViewDebugDirectoryData($record).Path
        if(![IO.Path]::IsPathRooted($path)){continue}
        $start=$record.DataPointer+24
        $n=[Text.Encoding]::UTF8.GetByteCount($path)
        if([Text.Encoding]::UTF8.GetString($bytes,$start,$n) -cne $path){throw 'Unknown PDB record'}
        [Array]::Clear($bytes,$start,$n)
        [Text.Encoding]::UTF8.GetBytes([IO.Path]::GetFileName($path)).CopyTo($bytes,$start)
    }
}finally{$reader.Dispose()}
[IO.File]::WriteAllBytes($managed,$bytes)
Copy-Item -LiteralPath (Join-Path $project README.md) -Destination (Join-Path $game README.md) -Force
[void][IO.Directory]::CreateDirectory($OutputPath)
$file='Weilu-Win64.zip'
$zip=Join-Path $OutputPath $file
$owned=@('伪鹿.exe','Weilu.Update.exe','VERSION','README.md','伪鹿_Data','MonoBleedingEdge','TuanjieCrashHandler64.exe','TuanjiePlayer.dll','GFSDK_Aftermath_Lib.x64.dll')
$archive=[IO.Compression.ZipFile]::Open($zip,[IO.Compression.ZipArchiveMode]::Create)
try{
    foreach($item in $owned){
        foreach($entry in Get-ChildItem -LiteralPath (Join-Path $game $item) -Recurse -File -Force | Sort-Object FullName){
            $name='Weilu/'+$entry.FullName.Substring($game.Length+1).Replace('\','/')
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$entry.FullName,$name,[IO.Compression.CompressionLevel]::Optimal)
        }
    }
}finally{$archive.Dispose()}
$sha=(Get-FileHash -LiteralPath $zip).Hash.ToLowerInvariant()
$size=(Get-Item -LiteralPath $zip).Length
$payload=[Text.Encoding]::UTF8.GetBytes((@('DullCat-c/Weilu',$version,$file,$size,$sha,'') -join [char]10))
$signature=[Convert]::ToBase64String($signer.SignData($payload,'SHA256'))
$signer.Dispose()
$json=Join-Path $OutputPath 'update.json'
[ordered]@{version=$version;bytes=$size;sha256=$sha;source=$source;signature=$signature} | ConvertTo-Json | Set-Content -LiteralPath $json -Encoding utf8NoBOM
$infoHash=(Get-FileHash -LiteralPath $json).Hash.ToLowerInvariant()
[IO.File]::WriteAllText((Join-Path $OutputPath 'SHA256SUMS.txt'),(@("$sha  $file","$infoHash  update.json",'') -join [char]10))
& (Join-Path $game 'Weilu.Update.exe') --verify $json $zip
if($LASTEXITCODE){throw 'The actual player rejected the release'}
$chunks=Join-Path $OutputPath 'windows'
[void][IO.Directory]::CreateDirectory($chunks)
$in=[IO.File]::OpenRead($zip)
try{
    $i=0
    while($in.Position -lt $in.Length){
        $buffer=[byte[]]::new([Math]::Min(6000000L,$in.Length-$in.Position))
        if($in.Read($buffer,0,$buffer.Length) -ne $buffer.Length){throw 'Short read'}
        [IO.File]::WriteAllBytes((Join-Path $chunks ('part-{0:D3}' -f $i)),$buffer)
        $i++
    }
}finally{$in.Dispose()}
Write-Host "$source $zip $size $sha"

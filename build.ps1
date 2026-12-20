param([string]$Cache = (Join-Path $env:TEMP 'freefall-companion-build'))
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force $Cache | Out-Null
function Get-PackageFiles($name,$version,$hash,$folder){
    $zip = Join-Path $Cache "$folder.zip"
    if (!(Test-Path $zip)){
        Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/$name/$version/$name.$version.nupkg" -OutFile $zip -UseBasicParsing
    }
    if ((Get-FileHash $zip).Hash -ne $hash){throw "Invalid package hash ($name)"}
    Expand-Archive $zip (Join-Path $Cache $folder) -Force
    foreach($notice in 'LICENSE.TXT','THIRD-PARTY-NOTICES.TXT'){
        Copy-Item "$Cache\$folder\$notice" "$folder-$notice"
    }
}
Get-PackageFiles 'system.speech' '8.0.0' 'A20B6744151C4EBB966743558AF294BA99153C020D8A0381B89D06BFF4F5C109' 'speech'
Get-PackageFiles 'microsoft.netcore.app.host.win-arm64' '8.0.15' '692B7D48CE756834024345D9B2EB676B3D7EED408BD74D828EEE385F64740C46' 'host'
Copy-Item "$Cache\speech\runtimes\win\lib\net8.0\System.Speech.dll" .
& .\compile.cmd
if ($LASTEXITCODE -ne 0){throw 'Compilation failed'}
# Bind the .NET ARM64 apphost to the managed entry point and select Windows GUI.
$bytes = [IO.File]::ReadAllBytes("$Cache\host\runtimes\win-arm64\native\apphost.exe")
$marker = 'c3ab8ff13720e8ad9047dd39466b3c8974e592c2fa383d4a3960714caef0c4f2'
$offset = [Text.Encoding]::ASCII.GetString($bytes).IndexOf($marker,[StringComparison]::Ordinal)
$pe = [BitConverter]::ToInt32($bytes,60)
if ($offset -lt 0 -or [BitConverter]::ToUInt16($bytes,$pe+4) -ne 0xaa64){throw 'Unexpected host'}
[Array]::Clear($bytes,$offset,64)
[Text.Encoding]::ASCII.GetBytes('FreefallCompanion.dll').CopyTo($bytes,$offset)
$bytes[$pe+92]=2
[IO.File]::WriteAllBytes("$PSScriptRoot\FreefallCompanion.exe",$bytes)

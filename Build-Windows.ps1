param([string]$Editor)
$ErrorActionPreference = 'Stop'
if (!$Editor) { $Editor = Join-Path $env:ProgramFiles 'Unity\Hub\Editor\6000.3.31f1\Editor\Unity.exe' }
if (!(Test-Path -LiteralPath $Editor)) { throw "Unity.exe missing. Pass -Editor with the installed editor path." }
$project = Join-Path $PSScriptRoot 'Unity'
$log = Join-Path $project 'Builds\build.log'
New-Item -ItemType Directory -Force (Split-Path $log) | Out-Null
$arguments = "-batchmode -quit -projectPath `"$project`" -buildTarget Win64 -executeMethod Azimut.Editor.Bootstrap.Windows -logFile `"$log`""
$process = Start-Process -FilePath $Editor -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
$exe=Join-Path $project 'Builds\Windows\Azimut.exe'
if ($process.ExitCode -ne 0 -or !(Test-Path $exe) -or !(Select-String -LiteralPath $log -SimpleMatch 'Azimut Windows build complete' -Quiet)) {throw "Build failed. See $log"}
Compress-Archive -Path "$project\Builds\Windows\*" -DestinationPath "$project\Builds\Azimut-Windows.zip" -Force

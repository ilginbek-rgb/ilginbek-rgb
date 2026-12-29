# Read the public fixture from the directory printed by build.ps1 -Test.
# Windows PowerShell 5.1. No application, session or device input.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('PlantarRange', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include PlantarRangeChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        Load = $row[0]
        EndMs = $row[1]
        Sensitive = $row[2]
        Original = $row[3]
        Resistant = $row[4]
    }
}

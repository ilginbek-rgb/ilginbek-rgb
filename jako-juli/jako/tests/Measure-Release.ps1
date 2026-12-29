# Read the public fixture from the directory printed by build.ps1 -Test.
# Windows PowerShell 5.1. No application, session or device input.
param([Parameter(Mandatory=$true)][string]$ChecksFolder,[switch]$Recovery)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$name = if ($Recovery) { 'RecoveryRows' } else { 'ReleaseRows' }
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod($name, [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include ReleaseChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    if ($Recovery) {
        [pscustomobject]@{
            SpacingMs = [int]$row[0]
            GapMs = [int]$row[1]
            Tenth = $row[2]
            Next = $row[3]
            ActivityTenth = $row[4]
            ActivityNext = $row[5]
        }
    } else {
        [pscustomobject]@{
            Series = @('Dense','Spaced','Split')[[int]$row[0]]
            Event = [int]$row[1]
            ArrivalMs = [int]$row[2]
            Weight = $row[3]
        }
    }
}

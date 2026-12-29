# Read the public fixture from the directory printed by build.ps1 -Test.
# Windows PowerShell 5.1. No application, session or device input.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('DigitWindowRows', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include DigitWindowChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        Swapped = [bool]$row[0]
        Digit = $row[1]
        Channel = @('Tonic','Rise','Fall','Sensitive','Resistant')[$row[2]]
        Pulses = $row[3]
        FirstMs = $row[4]
        FootPulses = $row[5]
    }
}

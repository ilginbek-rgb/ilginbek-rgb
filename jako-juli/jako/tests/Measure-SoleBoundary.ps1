# Windows PowerShell 5.1. Use the directory printed by build.ps1 -Test.
# Query artificial pad readings without launching the desktop bird.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('SoleBoundary', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include SoleBoundaryFixture.cs in the test build.' }

$offsets = @(-20..20 | ForEach-Object { $_ / 20.0 }) + @(-0.0001, 0.0001)
foreach ($foot in 0,1) {
    foreach ($agree in $false,$true) {
        foreach ($reverse in $false,$true) {
            foreach ($sign in -1,1) {
                foreach ($offset in $offsets) {
                    $argsForTest = @($foot,$agree,$reverse,[double]$offset,$sign)
                    $value = $probe.Invoke($null, $argsForTest)
                    [pscustomobject]@{
                        Foot = $foot
                        Agree = $agree
                        Reversed = $reverse
                        Sign = $sign
                        Offset = $offset
                        Prior = $value[0]
                        Forecast = $value[1]
                        FirstA = $value[2]
                        ClosureA = $value[3]
                        Contacts = $value[4]
                        Closures = $value[5]
                    }
                }
            }
        }
    }
}

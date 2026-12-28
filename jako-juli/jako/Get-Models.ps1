# Windows PowerShell 5.1 or PowerShell 7. Fetch only the six pinned upstream packages.
[CmdletBinding()]
param([string]$Cache, [switch]$Offline)
$ErrorActionPreference = 'Stop'
$owned = !$Cache
if ($Offline -and $owned) { throw 'Offline mode requires -Cache <folder>.' }
if ($owned) { $Cache = Join-Path ([IO.Path]::GetTempPath()) ('Jako-models-' + [guid]::NewGuid().ToString('N')) }
if (!(Test-Path -LiteralPath $Cache)) { [void][IO.Directory]::CreateDirectory($Cache) }
$Cache = (Resolve-Path -LiteralPath $Cache).Path
Add-Type -AssemblyName System.IO.Compression.FileSystem
$models = @(
    @{ Name='mobilenetv2-12.onnx'; Sha='C0C3F76D93FA3FD6580652A45618618A220FCED18BABF65774ED169DE0432AD5'; Url='https://huggingface.co/onnxmodelzoo/mobilenetv2-12/resolve/23a2a25eaaa6fcd61865414c8a1acf13dda66b7a/mobilenetv2-12.onnx' }
    @{ Name='nanodet.onnx'; Sha='4B82DA9944B88577175EE23A459DCE2E26E6E4BE573DEF65B1055DC2D9720186'; Url='https://huggingface.co/opencv/object_detection_nanodet/resolve/5bfd47077350a726ad440dd7bd1e1e35e8ebcfb2/object_detection_nanodet_2022nov.onnx' }
    @{ Name='sface.onnx'; Sha='0BA9FBFA01B5270C96627C4EF784DA859931E02F04419C829E83484087C34E79'; Url='https://huggingface.co/opencv/face_recognition_sface/resolve/3d7082438a6e4551e840c9b2bb60b71e8da4b524/face_recognition_sface_2021dec.onnx' }
    @{ Name='vosk-0.3.45.zip'; Sha='6994DDC68556C7E5730C3B6F6BAD13320E3519B13CE3ED2AA25A86724E7C10AC'; Url='https://files.pythonhosted.org/packages/c0/4c/deb0861f7da9696f8a255f1731bb73e9412cca29c4b3888a3fcb2a930a59/vosk-0.3.45-py3-none-win_amd64.whl' }
    @{ Name='vosk-model-small-tr-0.3.zip'; Sha='8C8D07CEC1BCE31ADD14967C16891C84152CDF76D391E33C08278119B9EA96E5'; Url='https://alphacephei.com/vosk/models/vosk-model-small-tr-0.3.zip' }
    @{ Name='vosk-model-spk-0.4.zip'; Sha='A74D8F51144484813E16AF689BB0F916B7A111E2347F467C4933C1166097B5A7'; Url='https://alphacephei.com/vosk/models/vosk-model-spk-0.4.zip' }
)
function Assert-JakoFile([string]$Path, [string]$Expected) {
    if ((Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ne $Expected) {
        throw "SHA-256 mismatch. No installation from $Path"
    }
}
$stage = Join-Path ([IO.Path]::GetTempPath()) ('Jako-install-' + [guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($stage)
try {
    foreach ($m in $models) {
        $file = Join-Path $Cache $m.Name
        if (!(Test-Path -LiteralPath $file -PathType Leaf)) {
            if ($Offline) { throw "Missing $file" }
            Write-Host "Downloading $($m.Name)"
            $tmp = Join-Path $stage ($m.Name + '.part')
            & curl.exe -fsSL --proto '=https' --proto-redir '=https' --retry 2 --connect-timeout 25 --max-time 900 --output $tmp $m.Url
            if ($LASTEXITCODE -ne 0) { throw "Download failed for $($m.Name)" }
            Assert-JakoFile $tmp $m.Sha
            Copy-Item -LiteralPath $tmp -Destination $file
        }
        Assert-JakoFile $file $m.Sha
        if ($m.Name.EndsWith('.onnx')) {
            Copy-Item -LiteralPath $file -Destination $stage
        } else {
            $zip = [IO.Compression.ZipFile]::OpenRead($file)
            try {
                foreach ($entry in $zip.Entries) {
                    if (!$entry.Name) { continue }
                    $rel = $entry.FullName
                    if ($m.Name -eq 'vosk-0.3.45.zip') {
                        if ($rel -notin @('vosk/libgcc_s_seh-1.dll','vosk/libstdc++-6.dll','vosk/libvosk.dll','vosk/libwinpthread-1.dll')) { continue }
                        $rel = $entry.Name
                    }
                    $target = [IO.Path]::GetFullPath((Join-Path $stage ('konusma/' + $rel)))
                    if (!$target.StartsWith(($stage + '\'), [StringComparison]::OrdinalIgnoreCase)) { throw 'Invalid archive path' }
                    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target))
                    [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$target)
                }
            } finally { $zip.Dispose() }
        }
        Write-Host "Verified $($m.Name)"
    }
    $manifest = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'models.json') -Raw | ConvertFrom-Json
    foreach ($item in $manifest) {
        if ($item.path -notmatch '^[a-zA-Z0-9_+./-]+$' -or $item.path.Contains('..') -or $item.path.StartsWith('/')) { throw 'Invalid model path' }
        Assert-JakoFile (Join-Path $stage $item.path) $item.sha256
    }
    foreach ($item in $manifest) {
        $target = Join-Path $PSScriptRoot ('assets/' + $item.path)
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target))
        Copy-Item -LiteralPath (Join-Path $stage $item.path) -Destination $target -Force
        Assert-JakoFile $target $item.sha256
    }
    Write-Host "Ready. $($manifest.Count) files verified."
} finally {
    # Only remove files inside the two fresh directories created above.
    $folders = @($stage)
    if ($owned) { $folders += $Cache }
    foreach ($folder in $folders) {
        $base = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')
        $path = [IO.Path]::GetFullPath($folder)
        if ([IO.Path]::GetDirectoryName($path) -ne $base -or [IO.Path]::GetFileName($path) -notmatch '^Jako-(models|install)-[0-9a-f]{32}$') { continue }
        if ([IO.Directory]::Exists($path)) { [IO.Directory]::Delete($path,$true) }
    }
}

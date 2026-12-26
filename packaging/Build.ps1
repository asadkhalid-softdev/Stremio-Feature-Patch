$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.IO.Compression
$root = Split-Path $PSScriptRoot -Parent
$dist = Join-Path $root 'dist'
$base = 'StremioFeaturePatch-0.1.0-win-x64'
$runtime = 'node-v24.24.0-win-x64'
$expected = '97cde0e6f2bfc44422cdb37ea507ca06f257b8bd70852ee532d44684e46561fc'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$archive = Join-Path $dist "$runtime.zip"
if (!(Test-Path -LiteralPath $archive)) {
    curl.exe --fail --silent --show-error --retry 3 "https://nodejs.org/dist/v24.24.0/$runtime.zip" -o $archive
    if ($LASTEXITCODE) { throw 'Node.js download failed.' }
}
if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $expected) {
    throw "Node.js checksum mismatch. Remove $archive and retry."
}
$compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler)) { throw 'Requires the Windows .NET Framework 4.x C# compiler.' }
$stage = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString())
New-Item -ItemType Directory -Path "$stage\payload" | Out-Null
try {
    New-Item -ItemType Directory -Path "$stage\runtime" | Out-Null
    $bundle = [IO.Compression.ZipFile]::OpenRead($archive)
    try {
        foreach ($file in 'node.exe','LICENSE') {
            [IO.Compression.ZipFileExtensions]::ExtractToFile($bundle.GetEntry("$runtime/$file"), "$stage\runtime\$file")
        }
    } finally { $bundle.Dispose() }
    foreach ($file in @('LICENSE','README.md','Apply patch.cmd','Restore shortcuts.cmd','Patch-Stremio.ps1',
        'payload\hide-watched.js','payload\library-filters.js','payload\local-subtitles.js','payload\launcher.cjs')) {
        Copy-Item -LiteralPath (Join-Path $root $file) -Destination (Join-Path $stage $file)
    }
    $zip = "$stage.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip)
    & $compiler /nologo /target:winexe /optimize+ /reference:System.IO.Compression.FileSystem.dll "/resource:$zip,patch.zip" "/out:$stage.exe" "$PSScriptRoot\Setup.cs"
    if ($LASTEXITCODE) { throw 'EXE compilation failed.' }
    $hashes = foreach ($ext in 'exe','zip') {
        $name = "$base.$ext"
        Copy-Item -LiteralPath "$stage.$ext" -Destination "$dist\$name" -Force
        (Get-FileHash -LiteralPath "$dist\$name" -Algorithm SHA256).Hash + "  $name"
    }
    $hashes | Set-Content -LiteralPath "$dist\SHA256SUMS.txt" -Encoding ASCII
    $hashes
} finally {
    Remove-Item -LiteralPath $stage -Recurse -Force
    Remove-Item -LiteralPath "$stage.zip","$stage.exe" -Force -ErrorAction SilentlyContinue
}

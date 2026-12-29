param([Parameter(Mandatory=$true)][string]$PublishDirectory)
$ErrorActionPreference = 'Stop'
$directory = (Resolve-Path -LiteralPath $PublishDirectory).Path
if (!(Test-Path -LiteralPath (Join-Path $directory 'RopeParison.runtimeconfig.json') -PathType Leaf)) {
    throw 'Expected a published RopeParison artifact, not a source directory.'
}
$files = @(Get-ChildItem -LiteralPath $directory -Filter 'appsettings*.json' -File)
if (!$files.Count) { throw 'No published application configuration found.' }
foreach ($file in $files) {
    $settings = Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json -AsHashtable
    $settings.Remove('ConnectionStrings') | Out-Null
    if ($settings.ContainsKey('Security') -and $settings.Security -is [System.Collections.IDictionary]) {
        $settings.Security.Remove('Password') | Out-Null
    }
    $settings | ConvertTo-Json -Depth 100 | Set-Content -LiteralPath $file.FullName -Encoding utf8
}
"Removed connection and password defaults from $($files.Count) published configuration files. Explicit hosting configuration is required."

param(
    [Parameter(Mandatory = $true)]
    [string]$DepsPath,

    [Parameter(Mandatory = $true)]
    [string]$AssemblyName
)

$ErrorActionPreference = "Stop"

$resolvedPath = (Resolve-Path -LiteralPath $DepsPath).Path
$deps = Get-Content -LiteralPath $resolvedPath -Raw | ConvertFrom-Json

foreach ($targetProperty in $deps.targets.PSObject.Properties) {
    foreach ($libraryProperty in @($targetProperty.Value.PSObject.Properties)) {
        if ($libraryProperty.Name -like "$AssemblyName/*") {
            $targetProperty.Value.PSObject.Properties.Remove($libraryProperty.Name)
            continue
        }

        $dependencies = $libraryProperty.Value.dependencies

        if ($null -ne $dependencies -and
            $null -ne $dependencies.PSObject.Properties[$AssemblyName]) {
            $dependencies.PSObject.Properties.Remove($AssemblyName)
        }
    }
}

foreach ($libraryProperty in @($deps.libraries.PSObject.Properties)) {
    if ($libraryProperty.Name -like "$AssemblyName/*") {
        $deps.libraries.PSObject.Properties.Remove($libraryProperty.Name)
    }
}

$json = $deps | ConvertTo-Json -Depth 100
[System.IO.File]::WriteAllText(
    $resolvedPath,
    $json,
    [System.Text.UTF8Encoding]::new($false))

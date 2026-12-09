param(
    [string]$Source = (Join-Path $PSScriptRoot '..\..\tefip\specs\openapi.bundle.yaml')
)

$ErrorActionPreference = 'Stop'
$target = Join-Path $PSScriptRoot '..\tests\TefIP.Tests\Contract\openapi.bundle.yaml'

if (-not (Test-Path $Source)) {
    throw "The TEF IP spec was not found at $Source"
}

Copy-Item -Path $Source -Destination $target -Force
Write-Output "Copied $Source to $target"

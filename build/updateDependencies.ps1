$originalLocation = Get-Location
$projectRoot = "$PSScriptRoot/../"

try {
  Set-Location -Path $projectRoot
  . ./build/buildSettings.ps1

  # Tools stay within their current major version like the packages do. nbgv must also match the Nerdbank.GitVersioning package.
  $tools = (Get-Content -Path './.config/dotnet-tools.json' -Raw | ConvertFrom-Json).tools

  foreach ($tool in $tools.PSObject.Properties) {
    $currentMajor = $tool.Value.version.Split('.')[0]
    dotnet tool update --local $tool.Name --version "$currentMajor.*"
  }

  dotnet outdated @outdatedArgs -u

  if ($LASTEXITCODE -ne 0) {
    Write-Warning 'You need to update the Directory.build.props files by hand to update the following packages.'
    dotnet outdated @outdatedArgs
  }

} finally {
  Set-Location -Path $originalLocation
}

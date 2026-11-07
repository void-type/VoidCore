$projectName = "VoidCore"

$testProjectFolder = "./tests/$projectName.Test"
$benchmarkProjectFolder = "./tests/$projectName.Benchmark"

# These are the minimum versions that consumers inherit through VoidCore's NuGet dependencies, so they stay low on purpose. Raise them by hand.
# See "Dependency versions" in docs/upgrades.md.
$deliberateMinimumPackages = @(
  'Microsoft.EntityFrameworkCore.Relational',
  'Microsoft.Extensions.Configuration.Binder',
  'Microsoft.Extensions.Hosting',
  'Microsoft.Extensions.Logging'
)

# Other packages stay within their current major version, so moving to a new target framework generation is a deliberate edit.
$outdatedArgs = @('--version-lock', 'Major') + ($deliberateMinimumPackages | ForEach-Object { '--exclude'; $_ })

$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $PSScriptRoot '..\scripts\input-guard.cs')
$h = [IntPtr]42
if (-not [PetInputGuard]::Stuck(12, $h, $h, $h, $false)) { throw 'missed captured system menu' }
foreach ($case in @(
  @(0,42,42,42,$false), @(4,42,42,42,$false), @(20,42,42,42,$false),
  @(12,42,42,42,$true), @(12,42,41,42,$false), @(12,42,42,41,$false),
  @(12,0,0,0,$false), @(12,42,42,0,$false)
)) {
  if ([PetInputGuard]::Stuck($case[0], [IntPtr]$case[1], [IntPtr]$case[2], [IntPtr]$case[3], $case[4])) {
    throw "false positive: $case"
  }
}
$guard = [PetInputGuard]::new('X:\no-pet-here\neutralino-win_x64.exe')
if ($guard.Tick()) { throw 'unrelated window affected' }
'Input guard checks passed'

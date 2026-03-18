# Powershell script to recursively remove all 'bin' and 'obj' directories
Get-ChildItem -Path . -Include bin, obj -Recurse -Directory | Remove-Item -Recurse -Force -Verbose

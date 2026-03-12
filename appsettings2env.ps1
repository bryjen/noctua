param (
    [string]$InputFile = "src/SmartFinances.Web/appsettings.json",
    [string]$OutputFile = ".env.example"
)

function Flatten-Object ($InputObject, $Prefix = '') {
    $InputObject.psobject.properties | ForEach-Object {
        $name = $_.Name
        $value = $_.Value
        
        $newPrefix = if ($Prefix) { "${Prefix}__${name}" } else { $name }
        
        if ($value -is [System.Management.Automation.PSCustomObject]) {
            Flatten-Object -InputObject $value -Prefix $newPrefix
        }
        elseif ($value -is [array]) {
            for ($i = 0; $i -lt $value.Length; $i++) {
                if ($value[$i] -is [System.Management.Automation.PSCustomObject]) {
                    Flatten-Object -InputObject $value[$i] -Prefix "${newPrefix}__$i"
                } else {
                    "${newPrefix}__$i=$($value[$i])"
                }
            }
        }
        else {
            "${newPrefix}=$value"
        }
    }
}

if (-not (Test-Path $InputFile)) {
    Write-Error "Could not find input file: $InputFile"
    exit 1
}

$jsonText = Get-Content -Raw -Path $InputFile
# Read JSON and parse it
$json = $jsonText | ConvertFrom-Json

# Flatten out the objects
$envLines = Flatten-Object $json | Where-Object { ![string]::IsNullOrWhiteSpace($_) }

# Write out to environment file
$envLines | Set-Content -Path $OutputFile -Encoding UTF8
Write-Host "Successfully generated $OutputFile from $InputFile"

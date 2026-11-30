#Requires -Version 7.4
<#
.SYNOPSIS
Exports the three bitmap pieces used by the horizontally expanding basket button.
.DESCRIPTION
Crops the maintained green-button.png without changing it or its XCF source. The
left piece contains the circle, the center is one column of the vertical gradient,
and the right piece contains the rounded end. System.Drawing is built into the
Windows .NET environment; no image editor or additional package is required.
.EXAMPLE
./scripts/Export-BasketButtonSlices.ps1
Regenerates the three PNG assets from the repository's current button artwork.
#>
[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (-not $IsWindows) {
    throw 'Export the basket artwork on Windows, where System.Drawing is supported.'
}

Add-Type -AssemblyName System.Drawing
$assetDirectory = Join-Path $PSScriptRoot '../FoodHub/Assets/UI'
$sourcePath = Join-Path $assetDirectory 'green-button.png'
$source = [System.Drawing.Bitmap]::new($sourcePath)
try {
    # The crop coordinates and the control's proportions describe this exact artwork.
    # Stop before writing if it is replaced by an image with different dimensions.
    if ($source.Width -ne 1176 -or $source.Height -ne 401) {
        throw 'Expected 1176 x 401 artwork. Review the crop coordinates and BasketSummaryButton sizing first.'
    }

    # A stretched column must match the straight edges of both caps at every row,
    # including their partly transparent top and bottom pixels, or a seam will show.
    for ($row = 0; $row -lt $source.Height; $row++) {
        $stripColor = $source.GetPixel(600, $row).ToArgb()
        if ($source.GetPixel(401, $row).ToArgb() -ne $stripColor -or
            $source.GetPixel(1099, $row).ToArgb() -ne $stripColor -or
            $source.GetPixel(1100, $row).ToArgb() -ne $stripColor) {
            throw "The artwork is not uniform at slice boundary row $row. Review the crop positions."
        }
    }

    $slices = @(
        @{ Name = 'green-button-left.png'; X = 0; Width = 401 }
        @{ Name = 'green-button-center.png'; X = 600; Width = 1 }
        @{ Name = 'green-button-right.png'; X = 1100; Width = 76 }
    )
    foreach ($slice in $slices) {
        $rectangle = [System.Drawing.Rectangle]::new($slice.X, 0, $slice.Width, $source.Height)
        $crop = $source.Clone($rectangle, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        try {
            $crop.Save((Join-Path $assetDirectory $slice.Name), [System.Drawing.Imaging.ImageFormat]::Png)
            Write-Output "Exported $($slice.Name) ($($slice.Width) x $($source.Height))."
        }
        finally {
            $crop.Dispose()
        }
    }
}
finally {
    $source.Dispose()
}

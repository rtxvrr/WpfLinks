# SPDX-License-Identifier: MPL-2.0
# Optional documentation build. Requires ffmpeg and ffprobe on PATH.
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$frames = "artifacts/frames-$([guid]::NewGuid().ToString('N'))"
dotnet run --project samples/WpfLinks.Demo -c Release --no-build -- --frames $frames
foreach ($scene in 'connect', 'group') {
    $file = "docs/media/$scene.gif"
    $filter = '[0:v]split[a][b];[a]palettegen=stats_mode=full[p];[b][p]paletteuse=dither=none:diff_mode=rectangle'
    ffmpeg -loglevel error -y -framerate 20 -i "$frames/$scene-%03d.png" -filter_complex $filter -loop 0 $file
    $count = ffprobe -v error -select_streams v:0 -count_frames -show_entries stream=nb_read_frames -of csv=p=0 $file
    if ([int]$count -ne @(Get-ChildItem "$frames/$scene-*.png").Count) {
        throw "Frame loss in $scene"
    }
    Write-Output "$scene · $count frames"
}

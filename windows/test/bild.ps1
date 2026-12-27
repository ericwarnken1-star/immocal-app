param([string]$Ziel)
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
$b = [System.Windows.Forms.SystemInformation]::VirtualScreen
$i = New-Object System.Drawing.Bitmap $b.Width, $b.Height
[System.Drawing.Graphics]::FromImage($i).CopyFromScreen($b.Location, [System.Drawing.Point]::Empty, $b.Size)
$i.Save("$Ziel.png")
# Verkleinert auch ins Protokoll, damit man das Bild ohne Herunterladen ansehen kann
$k = New-Object System.Drawing.Bitmap $i, ([int]($b.Width * 0.8)), ([int]($b.Height * 0.8))
$m = New-Object System.IO.MemoryStream
$k.Save($m, [System.Drawing.Imaging.ImageFormat]::Jpeg)
"BILD $(Split-Path $Ziel -Leaf) $([Convert]::ToBase64String($m.ToArray()))"

Add-Type -AssemblyName System.Drawing

$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$ReqDir = Join-Path $Root "Assets\Resources\Training\TeachingScreens\level3\iot\requirements"
$TestDir = Join-Path $Root "Assets\Resources\Training\TeachingScreens\level3\iot\testing_system"
$EmbedTextInImages = $false

function C($hex) {
    return [System.Drawing.ColorTranslator]::FromHtml($hex)
}

function RectF($x, $y, $w, $h) {
    return New-Object System.Drawing.RectangleF([float]$x, [float]$y, [float]$w, [float]$h)
}

function New-RoundPath($rect, $radius) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = [float]($radius * 2)
    $path.AddArc($rect.X, $rect.Y, $d, $d, 180, 90)
    $path.AddArc($rect.Right - $d, $rect.Y, $d, $d, 270, 90)
    $path.AddArc($rect.Right - $d, $rect.Bottom - $d, $d, $d, 0, 90)
    $path.AddArc($rect.X, $rect.Bottom - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Fill-RoundRect($g, $rect, $radius, $fill, $stroke, $strokeWidth) {
    $path = New-RoundPath $rect $radius
    $brush = New-Object System.Drawing.SolidBrush($fill)
    $g.FillPath($brush, $path)
    $brush.Dispose()
    if ($strokeWidth -gt 0) {
        $pen = New-Object System.Drawing.Pen($stroke, [float]$strokeWidth)
        $g.DrawPath($pen, $path)
        $pen.Dispose()
    }
    $path.Dispose()
}

function Draw-Text($g, $text, $rect, $font, $color, $align = "Center", $line = "Center") {
    if (-not $Script:EmbedTextInImages) {
        return
    }

    $brush = New-Object System.Drawing.SolidBrush($color)
    $format = New-Object System.Drawing.StringFormat
    $format.Trimming = [System.Drawing.StringTrimming]::EllipsisWord
    $format.FormatFlags = 0
    if ($align -eq "Left") { $format.Alignment = [System.Drawing.StringAlignment]::Near }
    elseif ($align -eq "Right") { $format.Alignment = [System.Drawing.StringAlignment]::Far }
    else { $format.Alignment = [System.Drawing.StringAlignment]::Center }
    if ($line -eq "Top") { $format.LineAlignment = [System.Drawing.StringAlignment]::Near }
    elseif ($line -eq "Bottom") { $format.LineAlignment = [System.Drawing.StringAlignment]::Far }
    else { $format.LineAlignment = [System.Drawing.StringAlignment]::Center }
    $g.DrawString($text, $font, $brush, $rect, $format)
    $format.Dispose()
    $brush.Dispose()
}

function Draw-Arrow($g, $x1, $y1, $x2, $y2, $color, $width) {
    $pen = New-Object System.Drawing.Pen($color, [float]$width)
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Triangle
    $g.DrawLine($pen, [float]$x1, [float]$y1, [float]$x2, [float]$y2)
    $pen.Dispose()
}

function Draw-Card($g, $rect, $fill, $title, $body, $badge, $badgeFill) {
    Fill-RoundRect $g $rect 22 $fill (C "#E8F1FF") 2
    $titleFont = New-Object System.Drawing.Font("Arial", 33, [System.Drawing.FontStyle]::Bold)
    $bodyFont = New-Object System.Drawing.Font("Arial", 26, [System.Drawing.FontStyle]::Regular)
    $badgeFont = New-Object System.Drawing.Font("Arial", 24, [System.Drawing.FontStyle]::Bold)
    Draw-Text $g $title (RectF ($rect.X + 24) ($rect.Y + 24) ($rect.Width - 48) 54) $titleFont (C "#FFFFFF")
    Draw-Text $g $body (RectF ($rect.X + 30) ($rect.Y + 95) ($rect.Width - 60) ($rect.Height - 170)) $bodyFont (C "#F6FAFF")
    $badgeRect = RectF ($rect.X + 30) ($rect.Bottom - 64) ($rect.Width - 60) 42
    Fill-RoundRect $g $badgeRect 14 $badgeFill (C "#FFFFFF") 1.5
    Draw-Text $g $badge $badgeRect $badgeFont (C "#FFFFFF")
    $titleFont.Dispose()
    $bodyFont.Dispose()
    $badgeFont.Dispose()
}

function Draw-Chip($g, $rect, $fill, $title, $value) {
    Fill-RoundRect $g $rect 18 $fill (C "#E8F1FF") 2
    $titleFont = New-Object System.Drawing.Font("Arial", 22, [System.Drawing.FontStyle]::Bold)
    $valueFont = New-Object System.Drawing.Font("Arial", 29, [System.Drawing.FontStyle]::Bold)
    Draw-Text $g $title (RectF ($rect.X + 12) ($rect.Y + 14) ($rect.Width - 24) 36) $titleFont (C "#EAF6FF")
    Draw-Text $g $value (RectF ($rect.X + 12) ($rect.Y + 56) ($rect.Width - 24) ($rect.Height - 70)) $valueFont (C "#FFFFFF")
    $titleFont.Dispose()
    $valueFont.Dispose()
}

function New-Image($path, $drawBlock) {
    $bmp = New-Object System.Drawing.Bitmap(1800, 1000)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::ClearTypeGridFit
    $g.Clear((C "#111923"))
    & $drawBlock $g
    $dir = Split-Path -Parent $path
    if (!(Test-Path $dir)) {
        New-Item -ItemType Directory -Force $dir | Out-Null
    }
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose()
    $bmp.Dispose()
}

function Draw-Header($g, $title, $subtitle) {
    $titleFont = New-Object System.Drawing.Font("Arial", 43, [System.Drawing.FontStyle]::Bold)
    $subFont = New-Object System.Drawing.Font("Arial", 26, [System.Drawing.FontStyle]::Regular)
    Draw-Text $g $title (RectF 70 38 1660 70) $titleFont (C "#FFFFFF") "Left" "Center"
    Draw-Text $g $subtitle (RectF 72 112 1650 58) $subFont (C "#BFD4E8") "Left" "Center"
    $titleFont.Dispose()
    $subFont.Dispose()
}

function CA($alpha, $hex) {
    $base = C $hex
    return [System.Drawing.Color]::FromArgb([int]$alpha, $base.R, $base.G, $base.B)
}

function Fill-GradientRect($g, $rect, $topColor, $bottomColor, $angle = 90) {
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, $topColor, $bottomColor, [float]$angle)
    $g.FillRectangle($brush, $rect)
    $brush.Dispose()
}

function Draw-SceneBackground($g, $accentHex) {
    Fill-GradientRect $g (RectF 0 0 1800 1000) (C "#121B26") (C "#0B1118") 90

    $glow = New-Object System.Drawing.Drawing2D.GraphicsPath
    $glow.AddEllipse((RectF 1110 105 760 520))
    $pathBrush = New-Object System.Drawing.Drawing2D.PathGradientBrush($glow)
    $pathBrush.CenterColor = CA 72 $accentHex
    $pathBrush.SurroundColors = @((CA 0 "#0B1118"))
    $g.FillPath($pathBrush, $glow)
    $pathBrush.Dispose()
    $glow.Dispose()

    $wallPen = New-Object System.Drawing.Pen((CA 38 "#9FC4DF"), 2)
    for ($x = 80; $x -lt 1800; $x += 140) {
        $g.DrawLine($wallPen, [float]$x, 188, [float]($x - 45), 760)
    }
    for ($y = 230; $y -lt 760; $y += 92) {
        $g.DrawLine($wallPen, 0, [float]$y, 1800, [float]($y + 25))
    }
    $wallPen.Dispose()

    $floorBrush = New-Object System.Drawing.SolidBrush((CA 112 "#182634"))
    $floor = New-Object System.Drawing.Drawing2D.GraphicsPath
    $floor.AddPolygon(@(
        (New-Object System.Drawing.PointF(0, 760)),
        (New-Object System.Drawing.PointF(1800, 725)),
        (New-Object System.Drawing.PointF(1800, 1000)),
        (New-Object System.Drawing.PointF(0, 1000))
    ))
    $g.FillPath($floorBrush, $floor)
    $floorBrush.Dispose()
    $floor.Dispose()

    $floorPen = New-Object System.Drawing.Pen((CA 45 "#B9DDF3"), 2)
    for ($x = -120; $x -lt 1900; $x += 160) {
        $g.DrawLine($floorPen, [float]$x, 1000, [float]($x + 390), 728)
    }
    for ($y = 790; $y -lt 1000; $y += 52) {
        $g.DrawLine($floorPen, 0, [float]$y, 1800, [float]($y - 35))
    }
    $floorPen.Dispose()
}

function Draw-Shadow($g, $rect, $radius) {
    for ($i = 5; $i -ge 1; $i--) {
        $shadowRect = RectF ($rect.X + $i * 3) ($rect.Y + $i * 4) $rect.Width $rect.Height
        Fill-RoundRect $g $shadowRect $radius (CA (14 + $i * 5) "#000000") (CA 0 "#000000") 0
    }
}

function Draw-GlassPanel($g, $rect, $radius, $accentHex) {
    Draw-Shadow $g $rect $radius
    Fill-RoundRect $g $rect $radius (CA 200 "#13202B") (CA 160 "#E2F2FF") 2
    $shinePen = New-Object System.Drawing.Pen((CA 120 $accentHex), 4)
    $g.DrawLine($shinePen, ($rect.X + 18), ($rect.Y + 16), ($rect.Right - 24), ($rect.Y + 16))
    $shinePen.Dispose()
}

function Draw-Callout($g, $x, $y, $w, $h, $title, $body, $accentHex, $status = "") {
    $rect = RectF $x $y $w $h
    Draw-GlassPanel $g $rect 20 $accentHex
    $stripe = RectF ($x + 14) ($y + 18) 9 ($h - 36)
    Fill-RoundRect $g $stripe 5 (C $accentHex) (C $accentHex) 0
    $titleFont = New-Object System.Drawing.Font("Arial", 27, [System.Drawing.FontStyle]::Bold)
    $bodyFont = New-Object System.Drawing.Font("Arial", 23, [System.Drawing.FontStyle]::Regular)
    $titleWidth = $w - 58
    if ($status -ne "") {
        $titleWidth = $w - 188
        $badgeFont = New-Object System.Drawing.Font("Arial", 20, [System.Drawing.FontStyle]::Bold)
        $badgeRect = RectF ($x + $w - 158) ($y + 24) 128 32
        Fill-RoundRect $g $badgeRect 12 (CA 230 $accentHex) (CA 160 "#FFFFFF") 1
        Draw-Text $g $status $badgeRect $badgeFont (C "#FFFFFF")
        $badgeFont.Dispose()
    }
    Draw-Text $g $title (RectF ($x + 38) ($y + 18) $titleWidth 38) $titleFont (C "#FFFFFF") "Left" "Center"
    Draw-Text $g $body (RectF ($x + 38) ($y + 66) ($w - 58) ($h - 76)) $bodyFont (C "#DCECF9") "Left" "Top"
    $titleFont.Dispose()
    $bodyFont.Dispose()
}

function Draw-Cable($g, $x1, $y1, $x2, $y2, $colorHex) {
    $shadow = New-Object System.Drawing.Pen((CA 95 "#000000"), 12)
    $shadow.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $shadow.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawBezier($shadow, [float]($x1 + 8), [float]($y1 + 10), [float](($x1 + $x2) / 2), [float]($y1 - 120), [float](($x1 + $x2) / 2), [float]($y2 + 120), [float]($x2 + 8), [float]($y2 + 10))
    $shadow.Dispose()

    $pen = New-Object System.Drawing.Pen((C $colorHex), 7)
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::ArrowAnchor
    $g.DrawBezier($pen, [float]$x1, [float]$y1, [float](($x1 + $x2) / 2), [float]($y1 - 120), [float](($x1 + $x2) / 2), [float]($y2 + 120), [float]$x2, [float]$y2)
    $pen.Dispose()
}

function Draw-DeviceCabinet($g, $x, $y, $w, $h, $accentHex) {
    $body = RectF $x $y $w $h
    Draw-Shadow $g $body 24
    Fill-RoundRect $g $body 24 (C "#2A3541") (C "#AFC4D5") 3
    Fill-RoundRect $g (RectF ($x + 26) ($y + 30) ($w - 52) 95) 14 (C "#0C1821") (CA 170 "#DDF6FF") 2
    Fill-RoundRect $g (RectF ($x + 35) ($y + 155) ($w - 70) 215) 18 (C "#384653") (CA 80 "#DDF6FF") 1
    $screenFont = New-Object System.Drawing.Font("Arial", 25, [System.Drawing.FontStyle]::Bold)
    Draw-Text $g "EDGE DEVICE" (RectF ($x + 38) ($y + 46) ($w - 76) 35) $screenFont (C "#EAF8FF")
    Draw-Text $g "sensor data" (RectF ($x + 38) ($y + 83) ($w - 76) 30) $screenFont (C $accentHex)
    $screenFont.Dispose()

    $ledBrush = New-Object System.Drawing.SolidBrush((C $accentHex))
    for ($i = 0; $i -lt 4; $i++) {
        $g.FillEllipse($ledBrush, [float]($x + 55 + $i * 55), [float]($y + 185), 22, 22)
    }
    $ledBrush.Dispose()

    $slotPen = New-Object System.Drawing.Pen((CA 120 "#D4E8F6"), 5)
    for ($i = 0; $i -lt 4; $i++) {
        $g.DrawLine($slotPen, ($x + 60), ($y + 245 + $i * 34), ($x + $w - 60), ($y + 245 + $i * 34))
    }
    $slotPen.Dispose()
}

function Draw-Gateway($g, $x, $y, $w, $h, $accentHex) {
    $rect = RectF $x $y $w $h
    Draw-Shadow $g $rect 26
    Fill-RoundRect $g $rect 26 (C "#202B37") (C "#C7DCEC") 2
    Fill-RoundRect $g (RectF ($x + 30) ($y + 38) ($w - 60) 52) 13 (C "#0A141C") (CA 90 "#DDF6FF") 1
    $font = New-Object System.Drawing.Font("Arial", 27, [System.Drawing.FontStyle]::Bold)
    Draw-Text $g "GATEWAY" (RectF ($x + 35) ($y + 48) ($w - 70) 34) $font (C "#FFFFFF")
    $font.Dispose()
    $pen = New-Object System.Drawing.Pen((C $accentHex), 7)
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawLine($pen, ($x + 48), ($y + 16), ($x + 8), ($y - 76))
    $g.DrawLine($pen, ($x + $w - 48), ($y + 16), ($x + $w + 8), ($y - 76))
    $pen.Dispose()
    $led = New-Object System.Drawing.SolidBrush((C $accentHex))
    for ($i = 0; $i -lt 5; $i++) {
        $g.FillEllipse($led, [float]($x + 48 + $i * 48), [float]($y + 116), 18, 18)
    }
    $led.Dispose()
}

function Draw-Dashboard($g, $x, $y, $w, $h, $title, $accentHex) {
    $rect = RectF $x $y $w $h
    Draw-Shadow $g $rect 24
    Fill-RoundRect $g $rect 24 (C "#111A23") (C "#CFE2F0") 3
    Fill-RoundRect $g (RectF ($x + 26) ($y + 30) ($w - 52) ($h - 88)) 16 (C "#0B1219") (CA 90 "#9DDCFF") 2
    $font = New-Object System.Drawing.Font("Arial", 30, [System.Drawing.FontStyle]::Bold)
    Draw-Text $g $title (RectF ($x + 40) ($y + 42) ($w - 80) 38) $font (C "#FFFFFF") "Left" "Center"
    $font.Dispose()
    $gridPen = New-Object System.Drawing.Pen((CA 40 "#A8CBE2"), 2)
    for ($i = 0; $i -lt 5; $i++) {
        $g.DrawLine($gridPen, ($x + 58), ($y + 118 + $i * 44), ($x + $w - 64), ($y + 118 + $i * 44))
    }
    $gridPen.Dispose()
    $chartPen = New-Object System.Drawing.Pen((C $accentHex), 6)
    $chartPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $chartPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $points = @(
        (New-Object System.Drawing.PointF(($x + 65), ($y + 280))),
        (New-Object System.Drawing.PointF(($x + 150), ($y + 230))),
        (New-Object System.Drawing.PointF(($x + 235), ($y + 250))),
        (New-Object System.Drawing.PointF(($x + 320), ($y + 170))),
        (New-Object System.Drawing.PointF(($x + 430), ($y + 205)))
    )
    $g.DrawLines($chartPen, $points)
    $chartPen.Dispose()
    Fill-RoundRect $g (RectF ($x + 55) ($y + $h - 43) ($w - 110) 26) 13 (C "#263848") (CA 120 "#FFFFFF") 1
}

function Draw-Cloud($g, $x, $y, $scale, $accentHex, $label) {
    $brush = New-Object System.Drawing.SolidBrush((C "#E8F6FF"))
    $shadow = New-Object System.Drawing.SolidBrush((CA 95 "#000000"))
    $g.FillEllipse($shadow, [float]($x + 20 * $scale), [float]($y + 70 * $scale), [float](310 * $scale), [float](110 * $scale))
    $g.FillEllipse($brush, [float]$x, [float]($y + 60 * $scale), [float](150 * $scale), [float](110 * $scale))
    $g.FillEllipse($brush, [float]($x + 90 * $scale), [float]($y + 15 * $scale), [float](165 * $scale), [float](155 * $scale))
    $g.FillEllipse($brush, [float]($x + 220 * $scale), [float]($y + 55 * $scale), [float](140 * $scale), [float](115 * $scale))
    $g.FillRectangle($brush, [float]($x + 70 * $scale), [float]($y + 105 * $scale), [float](230 * $scale), [float](68 * $scale))
    $shadow.Dispose()
    $brush.Dispose()
    $font = New-Object System.Drawing.Font("Arial", [float](25 * $scale), [System.Drawing.FontStyle]::Bold)
    Draw-Text $g $label (RectF ($x + 48 * $scale) ($y + 88 * $scale) (270 * $scale) (50 * $scale)) $font (C "#18304A")
    $font.Dispose()
}

function Draw-TabletChecklist($g, $x, $y, $w, $h, $accentHex) {
    $rect = RectF $x $y $w $h
    Draw-Shadow $g $rect 34
    Fill-RoundRect $g $rect 34 (C "#263440") (C "#D6EAF7") 4
    Fill-RoundRect $g (RectF ($x + 32) ($y + 32) ($w - 64) ($h - 64)) 22 (C "#0D1720") (CA 120 "#BFE8FF") 2
    $titleFont = New-Object System.Drawing.Font("Arial", 27, [System.Drawing.FontStyle]::Bold)
    Draw-Text $g "REQUIREMENT TARGETS" (RectF ($x + 58) ($y + 50) ($w - 116) 54) $titleFont (C "#FFFFFF") "Left" "Center"
    $titleFont.Dispose()

    $rowFont = New-Object System.Drawing.Font("Arial", 23, [System.Drawing.FontStyle]::Bold)
    $valueFont = New-Object System.Drawing.Font("Arial", 23, [System.Drawing.FontStyle]::Regular)
    $rows = @(
        @("INTERVAL", "every 10 s"),
        @("DATA RATE", "bytes/s"),
        @("LATENCY", "<= 2 s"),
        @("UPTIME", "99.9%"),
        @("SECURITY", "TLS + ID"),
        @("POWER", "6 months"),
        @("OFFLINE", "buffer + retry")
    )
    $yy = $y + 125
    foreach ($row in $rows) {
        Fill-RoundRect $g (RectF ($x + 58) $yy ($w - 116) 45) 12 (CA 75 "#23394B") (CA 65 "#FFFFFF") 1
        $checkBrush = New-Object System.Drawing.SolidBrush((C $accentHex))
        $g.FillEllipse($checkBrush, [float]($x + 76), [float]($yy + 11), 22, 22)
        $checkBrush.Dispose()
        Draw-Text $g $row[0] (RectF ($x + 112) ($yy + 5) 210 34) $rowFont (C "#FFFFFF") "Left" "Center"
        Draw-Text $g $row[1] (RectF ($x + 345) ($yy + 5) ($w - 420) 34) $valueFont (C "#BFD4E8") "Left" "Center"
        $yy += 58
    }
    $rowFont.Dispose()
    $valueFont.Dispose()
}

function Draw-TestConsole($g, $x, $y, $w, $h, $accentHex) {
    $rect = RectF $x $y $w $h
    Draw-Shadow $g $rect 20
    Fill-RoundRect $g $rect 20 (C "#202C38") (C "#C9DCEA") 2
    Fill-RoundRect $g (RectF ($x + 24) ($y + 28) ($w - 48) ($h - 88)) 15 (C "#081018") (CA 90 "#BAE5FF") 2
    $screenPen = New-Object System.Drawing.Pen((CA 135 $accentHex), 5)
    $screenPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $screenPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    for ($i = 0; $i -lt 4; $i++) {
        $yy = $y + 80 + $i * 42
        $g.DrawLine($screenPen, [float]($x + 66), [float]$yy, [float]($x + 235 + $i * 22), [float]$yy)
    }
    $chartPen = New-Object System.Drawing.Pen((C $accentHex), 6)
    $chartPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $chartPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $chart = @(
        (New-Object System.Drawing.PointF(($x + 280), ($y + 230))),
        (New-Object System.Drawing.PointF(($x + 316), ($y + 190))),
        (New-Object System.Drawing.PointF(($x + 352), ($y + 206))),
        (New-Object System.Drawing.PointF(($x + 385), ($y + 150)))
    )
    $g.DrawLines($chartPen, $chart)
    $screenPen.Dispose()
    $chartPen.Dispose()
    $font = New-Object System.Drawing.Font("Consolas", 25, [System.Drawing.FontStyle]::Bold)
    Draw-Text $g "TEST RUN" (RectF ($x + 44) ($y + 44) ($w - 88) 34) $font (C "#FFFFFF") "Left" "Center"
    $lineFont = New-Object System.Drawing.Font("Consolas", 22, [System.Drawing.FontStyle]::Regular)
    Draw-Text $g "rx: msg #42  OK`nlatency: 1.43 s`nhash: A7 == A7`noffline buffer: 18" (RectF ($x + 44) ($y + 96) ($w - 88) 170) $lineFont (C $accentHex) "Left" "Top"
    $font.Dispose()
    $lineFont.Dispose()
    Fill-RoundRect $g (RectF ($x + 52) ($y + $h - 44) ($w - 104) 23) 12 (C "#334352") (CA 100 "#FFFFFF") 1
}

function Draw-SensorNode($g, $x, $y, $accentHex, $label) {
    $body = RectF $x $y 230 175
    Draw-Shadow $g $body 26
    Fill-RoundRect $g $body 26 (C "#2B3742") (C "#D0DFEA") 3
    Fill-RoundRect $g (RectF ($x + 35) ($y + 38) 160 70) 16 (C "#0A131B") (CA 100 "#DDF6FF") 2
    $font = New-Object System.Drawing.Font("Arial", 25, [System.Drawing.FontStyle]::Bold)
    Draw-Text $g $label (RectF ($x + 22) ($y + 128) 186 34) $font (C "#FFFFFF")
    $font.Dispose()
    $brush = New-Object System.Drawing.SolidBrush((C $accentHex))
    $g.FillEllipse($brush, [float]($x + 82), [float]($y + 55), 46, 46)
    $brush.Dispose()
}

function Draw-CheckMark($g, $x, $y, $size, $colorHex, $width = 9) {
    $pen = New-Object System.Drawing.Pen((C $colorHex), [float]$width)
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawLine($pen, [float]($x + $size * 0.18), [float]($y + $size * 0.56), [float]($x + $size * 0.40), [float]($y + $size * 0.76))
    $g.DrawLine($pen, [float]($x + $size * 0.40), [float]($y + $size * 0.76), [float]($x + $size * 0.84), [float]($y + $size * 0.22))
    $pen.Dispose()
}

function Draw-IconBubble($g, $x, $y, $size, $accentHex) {
    $rect = RectF $x $y $size $size
    Draw-Shadow $g $rect 34
    Fill-RoundRect $g $rect 34 (CA 215 "#14222F") (CA 180 $accentHex) 3
}

function Draw-ClockIcon($g, $x, $y, $size, $accentHex) {
    Draw-IconBubble $g $x $y $size $accentHex
    $cx = $x + $size / 2
    $cy = $y + $size / 2
    $r = $size * 0.29
    $pen = New-Object System.Drawing.Pen((C $accentHex), 8)
    $g.DrawEllipse($pen, [float]($cx - $r), [float]($cy - $r), [float]($r * 2), [float]($r * 2))
    $g.DrawLine($pen, [float]$cx, [float]$cy, [float]$cx, [float]($cy - $r * 0.62))
    $g.DrawLine($pen, [float]$cx, [float]$cy, [float]($cx + $r * 0.55), [float]($cy + $r * 0.28))
    $pen.Dispose()
}

function Draw-ReceiptIcon($g, $x, $y, $size, $accentHex) {
    Draw-IconBubble $g $x $y $size $accentHex
    $doc = RectF ($x + $size * 0.24) ($y + $size * 0.20) ($size * 0.38) ($size * 0.58)
    Fill-RoundRect $g $doc 12 (C "#DCECF9") (CA 120 "#FFFFFF") 1
    $linePen = New-Object System.Drawing.Pen((CA 140 "#36566B"), 4)
    for ($i = 0; $i -lt 3; $i++) {
        $yy = $doc.Y + 22 + $i * 24
        $g.DrawLine($linePen, [float]($doc.X + 18), [float]$yy, [float]($doc.Right - 18), [float]$yy)
    }
    $linePen.Dispose()
    Draw-CheckMark $g ($x + $size * 0.49) ($y + $size * 0.43) ($size * 0.34) "#6FE38D" 8
}

function Draw-IntegrityIcon($g, $x, $y, $size, $accentHex) {
    Draw-IconBubble $g $x $y $size $accentHex
    for ($i = 0; $i -lt 2; $i++) {
        $ox = $x + $size * (0.21 + $i * 0.22)
        $oy = $y + $size * (0.22 + $i * 0.13)
        Fill-RoundRect $g (RectF $ox $oy ($size * 0.34) ($size * 0.40)) 10 (C "#DCECF9") (CA 140 "#FFFFFF") 1
        $brush = New-Object System.Drawing.SolidBrush((C $accentHex))
        $g.FillEllipse($brush, [float]($ox + 18), [float]($oy + 18), [float]($size * 0.08), [float]($size * 0.08))
        $brush.Dispose()
        $pen = New-Object System.Drawing.Pen((CA 160 "#36566B"), 4)
        $g.DrawLine($pen, [float]($ox + 45), [float]($oy + 24), [float]($ox + $size * 0.26), [float]($oy + 24))
        $g.DrawLine($pen, [float]($ox + 20), [float]($oy + 54), [float]($ox + $size * 0.26), [float]($oy + 54))
        $pen.Dispose()
    }
}

function Draw-BufferStack($g, $x, $y, $w, $h, $accentHex) {
    for ($i = 0; $i -lt 4; $i++) {
        $rect = RectF ($x + $i * 34) ($y - $i * 24) $w $h
        Fill-RoundRect $g $rect 14 (CA 220 "#263848") (CA 145 $accentHex) 2
        $dot = New-Object System.Drawing.SolidBrush((C $accentHex))
        $g.FillEllipse($dot, [float]($rect.X + 20), [float]($rect.Y + 12), 16, 16)
        $dot.Dispose()
    }
}

function Draw-LockIcon($g, $x, $y, $w, $h, $accentHex) {
    $rect = RectF $x $y $w $h
    Draw-Shadow $g $rect 18
    Fill-RoundRect $g $rect 18 (C "#22303C") (C "#D6EAF7") 2
    $pen = New-Object System.Drawing.Pen((C $accentHex), 9)
    $g.DrawArc($pen, [float]($x + $w * 0.24), [float]($y - $h * 0.28), [float]($w * 0.52), [float]($h * 0.70), 200, 140)
    $pen.Dispose()
    $brush = New-Object System.Drawing.SolidBrush((C $accentHex))
    $g.FillEllipse($brush, [float]($x + $w * 0.43), [float]($y + $h * 0.40), [float]($w * 0.14), [float]($w * 0.14))
    $brush.Dispose()
}

function Draw-ClipboardIcon($g, $x, $y, $w, $h, $accentHex) {
    $rect = RectF $x $y $w $h
    Draw-Shadow $g $rect 24
    Fill-RoundRect $g $rect 24 (C "#263440") (C "#D6EAF7") 3
    Fill-RoundRect $g (RectF ($x + $w * 0.30) ($y + 18) ($w * 0.40) 42) 15 (C $accentHex) (CA 150 "#FFFFFF") 1
    $paper = RectF ($x + 34) ($y + 76) ($w - 68) ($h - 110)
    Fill-RoundRect $g $paper 16 (C "#E6F2FA") (CA 130 "#FFFFFF") 1
    $pen = New-Object System.Drawing.Pen((CA 150 "#34546A"), 7)
    for ($i = 0; $i -lt 4; $i++) {
        $yy = $paper.Y + 42 + $i * 42
        $g.DrawLine($pen, [float]($paper.X + 38), [float]$yy, [float]($paper.Right - 38), [float]$yy)
    }
    $pen.Dispose()

    $warnBrush = New-Object System.Drawing.SolidBrush((C "#E69C3E"))
    $warn = @(
        (New-Object System.Drawing.PointF(($x + $w * 0.42), ($y + $h * 0.72))),
        (New-Object System.Drawing.PointF(($x + $w * 0.58), ($y + $h * 0.72))),
        (New-Object System.Drawing.PointF(($x + $w * 0.50), ($y + $h * 0.50)))
    )
    $g.FillPolygon($warnBrush, $warn)
    $warnBrush.Dispose()
}

function Draw-GearIcon($g, $x, $y, $size, $accentHex) {
    Draw-IconBubble $g $x $y $size $accentHex
    $cx = $x + $size / 2
    $cy = $y + $size / 2
    $brush = New-Object System.Drawing.SolidBrush((C $accentHex))
    for ($i = 0; $i -lt 8; $i++) {
        $angle = [Math]::PI * 2 * $i / 8
        $rx = $cx + [Math]::Cos($angle) * $size * 0.28 - $size * 0.035
        $ry = $cy + [Math]::Sin($angle) * $size * 0.28 - $size * 0.035
        $g.FillEllipse($brush, [float]$rx, [float]$ry, [float]($size * 0.07), [float]($size * 0.07))
    }
    $g.FillEllipse($brush, [float]($cx - $size * 0.20), [float]($cy - $size * 0.20), [float]($size * 0.40), [float]($size * 0.40))
    $brush.Dispose()
    $hole = New-Object System.Drawing.SolidBrush((C "#14222F"))
    $g.FillEllipse($hole, [float]($cx - $size * 0.08), [float]($cy - $size * 0.08), [float]($size * 0.16), [float]($size * 0.16))
    $hole.Dispose()
}

function Draw-DataToken($g, $x, $y, $w, $h, $accentHex) {
    Fill-RoundRect $g (RectF $x $y $w $h) 16 (CA 230 "#10202C") (CA 150 $accentHex) 2
    $brush = New-Object System.Drawing.SolidBrush((C $accentHex))
    for ($i = 0; $i -lt 4; $i++) {
        $g.FillEllipse($brush, [float]($x + 28 + $i * 38), [float]($y + $h * 0.36), 16, 16)
    }
    $brush.Dispose()
}

function Draw-DeviceFleet($g, $x, $y, $accentHex) {
    for ($row = 0; $row -lt 2; $row++) {
        for ($col = 0; $col -lt 4; $col++) {
            $xx = $x + $col * 70 + ($row * 22)
            $yy = $y + $row * 54
            Fill-RoundRect $g (RectF $xx $yy 52 38) 10 (CA 220 "#263848") (CA 120 "#D6EAF7") 1
            $brush = New-Object System.Drawing.SolidBrush((C $accentHex))
            $g.FillEllipse($brush, [float]($xx + 18), [float]($yy + 10), 16, 16)
            $brush.Dispose()
        }
    }
    $queuePen = New-Object System.Drawing.Pen((C $accentHex), 5)
    $queuePen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $queuePen.EndCap = [System.Drawing.Drawing2D.LineCap]::ArrowAnchor
    $g.DrawBezier($queuePen, [float]($x + 290), [float]($y + 44), [float]($x + 370), [float]($y + 10), [float]($x + 430), [float]($y + 80), [float]($x + 500), [float]($y + 48))
    $queuePen.Dispose()
}

New-Image (Join-Path $ReqDir "iot_requirements_overview_image.png") {
    param($g)
    Draw-SceneBackground $g "#38D9FF"

    Draw-ClipboardIcon $g 115 260 320 360 "#8B7BFF"
    Draw-SensorNode $g 145 665 "#38D9FF" ""

    Draw-TabletChecklist $g 580 210 620 570 "#38D9FF"
    Draw-Cable $g 440 500 585 500 "#38D9FF"

    Draw-Dashboard $g 1335 310 350 300 "DESIGN" "#69D47D"
    Draw-Cable $g 1200 500 1328 475 "#69D47D"
    Draw-GearIcon $g 1325 645 155 "#69D47D"
    Draw-Cloud $g 1530 630 0.52 "#69D47D" ""
}

New-Image (Join-Path $TestDir "iot_testing_overview_image.png") {
    param($g)
    Draw-SceneBackground $g "#64D6FF"

    Draw-SensorNode $g 160 455 "#64D6FF" "device"
    Draw-Gateway $g 505 420 300 210 "#64D6FF"
    Draw-TestConsole $g 875 355 410 310 "#7DEB9C"
    Draw-Cloud $g 1320 330 1.0 "#64D6FF" "cloud"
    Draw-Cable $g 385 540 510 535 "#64D6FF"
    Draw-Cable $g 805 520 880 505 "#64D6FF"
    Draw-Cable $g 1280 480 1340 470 "#64D6FF"

    Draw-ReceiptIcon $g 115 210 135 "#30C7EA"
    Draw-ClockIcon $g 685 190 135 "#E69C3E"
    Draw-IntegrityIcon $g 1295 205 135 "#B78CFF"
    Draw-BufferStack $g 120 760 150 42 "#9B79FF"
    Draw-DeviceFleet $g 700 755 "#52A7EA"
    Draw-LockIcon $g 1370 720 118 128 "#5EDB88"
}

New-Image (Join-Path $TestDir "iot_testing_network_quality_image.png") {
    param($g)
    Draw-SceneBackground $g "#45D9FF"

    Draw-SensorNode $g 125 430 "#45D9FF" "source"
    Draw-Gateway $g 445 408 285 205 "#45D9FF"
    Draw-Dashboard $g 1190 320 440 335 "CLOUD RECEIPT" "#45D9FF"
    Draw-Cable $g 355 515 452 505 "#45D9FF"
    Draw-Cable $g 730 510 1190 475 "#45D9FF"

    Draw-ReceiptIcon $g 88 210 145 "#30C7EA"
    Draw-ClockIcon $g 600 690 145 "#E69C3E"
    Draw-IntegrityIcon $g 1265 700 145 "#B78CFF"
    Draw-DataToken $g 815 412 220 58 "#45D9FF"
    Draw-DataToken $g 870 515 265 62 "#7DEB9C"
}

New-Image (Join-Path $TestDir "iot_testing_resilience_security_image.png") {
    param($g)
    Draw-SceneBackground $g "#78E58E"

    Draw-DeviceCabinet $g 150 340 330 390 "#78E58E"
    Draw-Gateway $g 605 395 300 210 "#64D6FF"
    Draw-Cloud $g 1290 330 1.05 "#78E58E" "cloud"
    Draw-Cable $g 480 535 610 515 "#78E58E"
    Draw-Cable $g 905 500 1300 470 "#64D6FF"

    $cutPen = New-Object System.Drawing.Pen((C "#F05D5D"), 9)
    $cutPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $cutPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawLine($cutPen, 540, 450, 590, 600)
    $g.DrawLine($cutPen, 590, 450, 540, 600)
    $cutPen.Dispose()

    for ($i = 0; $i -lt 4; $i++) {
        Fill-RoundRect $g (RectF (1015 + $i * 55) (590 - $i * 16) 145 40) 11 (CA 220 "#263848") (CA 120 "#FFFFFF") 1
    }

    Draw-LockIcon $g 1400 560 120 130 "#78E58E"
    Draw-BufferStack $g 1015 610 145 40 "#9B79FF"
    Draw-DeviceFleet $g 650 720 "#64D6FF"
    Draw-ClockIcon $g 108 210 120 "#E69C3E"
    Draw-IntegrityIcon $g 1200 705 130 "#78E58E"
}

Write-Output "Generated IoT static teaching images."

param(
    [string]$OutputDirectory = "Assets\Resources\Training\TeachingScreens\level4\cps\scenes"
)

$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.Drawing

$script:Width = 1792
$script:Height = 896
$script:FontFamily = "Segoe UI"
$script:MonoFontFamily = "Consolas"

function Color([string]$hex) {
    return [System.Drawing.ColorTranslator]::FromHtml($hex)
}

function Pt([float]$x, [float]$y) {
    return [System.Drawing.PointF]::new($x, $y)
}

function Rect([float]$x, [float]$y, [float]$w, [float]$h) {
    return [System.Drawing.RectangleF]::new($x, $y, $w, $h)
}

function New-RoundedPath([System.Drawing.RectangleF]$rect, [float]$radius) {
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $diameter = $radius * 2
    $arc = [System.Drawing.RectangleF]::new($rect.X, $rect.Y, $diameter, $diameter)
    $path.AddArc($arc, 180, 90)
    $arc.X = $rect.Right - $diameter
    $path.AddArc($arc, 270, 90)
    $arc.Y = $rect.Bottom - $diameter
    $path.AddArc($arc, 0, 90)
    $arc.X = $rect.Left
    $path.AddArc($arc, 90, 90)
    $path.CloseFigure()
    return $path
}

function Draw-RoundedPanel(
    [System.Drawing.Graphics]$graphics,
    [System.Drawing.RectangleF]$rect,
    [string]$fillTop,
    [string]$fillBottom,
    [string]$stroke,
    [float]$radius = 16,
    [float]$strokeWidth = 2
) {
    $path = New-RoundedPath $rect $radius
    $brush = [System.Drawing.Drawing2D.LinearGradientBrush]::new(
        $rect,
        (Color $fillTop),
        (Color $fillBottom),
        [System.Drawing.Drawing2D.LinearGradientMode]::Vertical)
    $pen = [System.Drawing.Pen]::new((Color $stroke), $strokeWidth)
    $graphics.FillPath($brush, $path)
    $graphics.DrawPath($pen, $path)
    $brush.Dispose()
    $pen.Dispose()
    $path.Dispose()
}

function Draw-Text(
    [System.Drawing.Graphics]$graphics,
    [string]$text,
    [System.Drawing.RectangleF]$rect,
    [float]$size,
    [string]$color = "#F5F8FC",
    [System.Drawing.FontStyle]$style = [System.Drawing.FontStyle]::Regular,
    [string]$align = "Center",
    [string]$fontFamily = $script:FontFamily
) {
    if ($size -le 0) {
        throw "Invalid text size for '$text' at $($rect.X),$($rect.Y): $size"
    }
    $font = [System.Drawing.Font]::new($fontFamily, $size, $style, [System.Drawing.GraphicsUnit]::Pixel)
    $brush = [System.Drawing.SolidBrush]::new((Color $color))
    $format = [System.Drawing.StringFormat]::new()
    $format.LineAlignment = [System.Drawing.StringAlignment]::Center
    if ($align -eq "Left") {
        $format.Alignment = [System.Drawing.StringAlignment]::Near
    } elseif ($align -eq "Right") {
        $format.Alignment = [System.Drawing.StringAlignment]::Far
    } else {
        $format.Alignment = [System.Drawing.StringAlignment]::Center
    }
    $format.Trimming = [System.Drawing.StringTrimming]::EllipsisCharacter
    $format.FormatFlags = [System.Drawing.StringFormatFlags]::NoWrap
    $graphics.DrawString($text, $font, $brush, $rect, $format)
    $format.Dispose()
    $brush.Dispose()
    $font.Dispose()
}

function Draw-Pill(
    [System.Drawing.Graphics]$graphics,
    [System.Drawing.RectangleF]$rect,
    [string]$prefix,
    [string]$value,
    [string]$accent,
    [float]$fontSize = 23
) {
    Draw-RoundedPanel $graphics $rect "#102332" "#07131D" $accent 11 2.2
    $prefixRect = Rect ($rect.X + 14) ($rect.Y + 2) 94 ($rect.Height - 4)
    $valueRect = Rect ($rect.X + 104) ($rect.Y + 2) ($rect.Width - 116) ($rect.Height - 4)
    Draw-Text $graphics $prefix $prefixRect ($fontSize - 2) $accent ([System.Drawing.FontStyle]::Bold) "Left"
    Draw-Text $graphics $value $valueRect $fontSize "#F7FAFD" ([System.Drawing.FontStyle]::Bold) "Left" $script:MonoFontFamily
}

function Draw-ArrowHead(
    [System.Drawing.Graphics]$graphics,
    [System.Drawing.PointF]$from,
    [System.Drawing.PointF]$tip,
    [string]$color,
    [float]$size = 18
) {
    $dx = $tip.X - $from.X
    $dy = $tip.Y - $from.Y
    $length = [Math]::Sqrt($dx * $dx + $dy * $dy)
    if ($length -lt 0.01) { return }
    $ux = $dx / $length
    $uy = $dy / $length
    $px = -$uy
    $py = $ux
    $baseX = $tip.X - $ux * $size
    $baseY = $tip.Y - $uy * $size
    $points = [System.Drawing.PointF[]]@(
        (Pt $tip.X $tip.Y),
        (Pt ($baseX + $px * $size * 0.58) ($baseY + $py * $size * 0.58)),
        (Pt ($baseX - $px * $size * 0.58) ($baseY - $py * $size * 0.58))
    )
    $brush = [System.Drawing.SolidBrush]::new((Color $color))
    $graphics.FillPolygon($brush, $points)
    $brush.Dispose()
}

function Draw-BezierArrow(
    [System.Drawing.Graphics]$graphics,
    [System.Drawing.PointF]$start,
    [System.Drawing.PointF]$control1,
    [System.Drawing.PointF]$control2,
    [System.Drawing.PointF]$end,
    [string]$color = "#D7E5EF",
    [float]$width = 4
) {
    $pen = [System.Drawing.Pen]::new((Color $color), $width)
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $graphics.DrawBezier($pen, $start, $control1, $control2, $end)
    $pen.Dispose()
    Draw-ArrowHead $graphics $control2 $end $color 19
}

function Draw-LockIcon(
    [System.Drawing.Graphics]$graphics,
    [float]$x,
    [float]$y,
    [bool]$locked,
    [string]$color
) {
    $pen = [System.Drawing.Pen]::new((Color $color), 6)
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    if ($locked) {
        $graphics.DrawArc($pen, (Rect ($x + 7) $y 38 42), 190, 160)
    } else {
        $graphics.DrawArc($pen, (Rect ($x + 7) $y 38 42), 210, 115)
    }
    $body = Rect $x ($y + 29) 54 43
    $brush = [System.Drawing.SolidBrush]::new((Color "#0B1A23"))
    $graphics.FillRectangle($brush, $body)
    $graphics.DrawRectangle($pen, $body.X, $body.Y, $body.Width, $body.Height)
    $graphics.FillEllipse($brush, (Rect ($x + 24) ($y + 43) 7 15))
    $brush.Dispose()
    $pen.Dispose()
}

function Draw-StateNode(
    [System.Drawing.Graphics]$graphics,
    [System.Drawing.RectangleF]$rect,
    [string]$state,
    [string]$output,
    [bool]$showOutput,
    [bool]$locked
) {
    $shadow = Rect ($rect.X + 8) ($rect.Y + 10) $rect.Width $rect.Height
    Draw-RoundedPanel $graphics $shadow "#02070C" "#02070C" "#02070C" 20 1
    Draw-RoundedPanel $graphics $rect "#173044" "#0A1824" "#D6E2EA" 20 3

    Draw-Text $graphics "STATE" (Rect ($rect.X + 22) ($rect.Y + 18) ($rect.Width - 44) 30) 20 "#43D4FF" ([System.Drawing.FontStyle]::Bold)
    Draw-Text $graphics $state (Rect ($rect.X + 18) ($rect.Y + 50) ($rect.Width - 36) 64) 43 "#FFFFFF" ([System.Drawing.FontStyle]::Bold) "Center" $script:MonoFontFamily

    if ($showOutput) {
        $outputRect = Rect ($rect.X + 30) ($rect.Y + 126) ($rect.Width - 60) 82
        Draw-RoundedPanel $graphics $outputRect "#153525" "#0A2016" "#68E340" 12 2.5
        Draw-LockIcon $graphics ($outputRect.X + 18) ($outputRect.Y + 5) $locked "#68E340"
        Draw-Text $graphics "OUTPUT" (Rect ($outputRect.X + 86) ($outputRect.Y + 5) ($outputRect.Width - 96) 27) 18 "#68E340" ([System.Drawing.FontStyle]::Bold) "Left"
        Draw-Text $graphics $output (Rect ($outputRect.X + 86) ($outputRect.Y + 30) ($outputRect.Width - 96) 43) 25 "#FFFFFF" ([System.Drawing.FontStyle]::Bold) "Left" $script:MonoFontFamily
    } else {
        Draw-Text $graphics "NO FIXED OUTPUT" (Rect ($rect.X + 28) ($rect.Y + 135) ($rect.Width - 56) 48) 18 "#90A5B5" ([System.Drawing.FontStyle]::Bold)
    }
}

function Draw-FormulaBox(
    [System.Drawing.Graphics]$graphics,
    [System.Drawing.RectangleF]$rect,
    [string]$label,
    [string]$formula,
    [string]$accent
) {
    Draw-RoundedPanel $graphics $rect "#102230" "#07131C" $accent 12 2
    Draw-Text $graphics $label (Rect ($rect.X + 20) ($rect.Y + 3) 205 ($rect.Height - 6)) 24 $accent ([System.Drawing.FontStyle]::Bold) "Left"
    Draw-Text $graphics $formula (Rect ($rect.X + 220) ($rect.Y + 3) ($rect.Width - 235) ($rect.Height - 6)) 26 "#F5F8FC" ([System.Drawing.FontStyle]::Bold) "Left" $script:MonoFontFamily
}

function New-Canvas([string]$title, [string]$subtitle) {
    $bitmap = [System.Drawing.Bitmap]::new($script:Width, $script:Height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::ClearTypeGridFit
    $graphics.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality

    $backgroundRect = Rect 0 0 $script:Width $script:Height
    $background = [System.Drawing.Drawing2D.LinearGradientBrush]::new(
        $backgroundRect,
        (Color "#07141F"),
        (Color "#020A11"),
        [System.Drawing.Drawing2D.LinearGradientMode]::Vertical)
    $graphics.FillRectangle($background, $backgroundRect)
    $background.Dispose()

    $borderPen = [System.Drawing.Pen]::new((Color "#425766"), 3)
    $graphics.DrawRectangle($borderPen, 8, 8, $script:Width - 17, $script:Height - 17)
    $borderPen.Dispose()

    Draw-RoundedPanel $graphics (Rect 506 24 780 88) "#172B3A" "#09131B" "#A9BAC5" 16 3
    Draw-Text $graphics $title (Rect 520 31 752 72) 51 "#FFFFFF" ([System.Drawing.FontStyle]::Bold) "Center" $script:MonoFontFamily
    Draw-Text $graphics $subtitle (Rect 210 114 1372 38) 21 "#A9C5D6" ([System.Drawing.FontStyle]::Regular)

    return @($bitmap, $graphics)
}

function Draw-GraphArrows([System.Drawing.Graphics]$graphics) {
    Draw-BezierArrow $graphics (Pt 682 342) (Pt 810 265) (Pt 986 265) (Pt 1110 342) "#DCE9F1" 4.5
    Draw-BezierArrow $graphics (Pt 1110 472) (Pt 990 548) (Pt 812 548) (Pt 682 472) "#DCE9F1" 4.5
    Draw-BezierArrow $graphics (Pt 370 420) (Pt 148 245) (Pt 148 555) (Pt 370 458) "#DCE9F1" 4.5
    Draw-BezierArrow $graphics (Pt 1422 420) (Pt 1644 245) (Pt 1644 555) (Pt 1422 458) "#DCE9F1" 4.5
}

function Draw-Moore([string]$path) {
    $canvas = New-Canvas "MOORE MACHINE" "Inputs choose transitions; each entered state supplies the output."
    $bitmap = $canvas[0]
    $graphics = $canvas[1]

    Draw-FormulaBox $graphics (Rect 194 164 670 66) "NEXT STATE" "= f(STATE, INPUT)" "#43D4FF"
    Draw-FormulaBox $graphics (Rect 928 164 670 66) "OUTPUT" "= g(STATE)" "#68E340"

    Draw-GraphArrows $graphics
    Draw-StateNode $graphics (Rect 370 330 312 220) "LOCKED" "LOCK = ON" $true $true
    Draw-StateNode $graphics (Rect 1110 330 312 220) "UNLOCKED" "LOCK = OFF" $true $false

    Draw-Pill $graphics (Rect 770 246 252 48) "INPUT" "COIN" "#43D4FF" 22
    Draw-Pill $graphics (Rect 770 520 252 48) "INPUT" "PUSH" "#43D4FF" 22
    Draw-Pill $graphics (Rect 36 348 264 48) "INPUT" "PUSH" "#43D4FF" 22
    Draw-Pill $graphics (Rect 1492 348 264 48) "INPUT" "COIN" "#43D4FF" 22

    Draw-RoundedPanel $graphics (Rect 482 584 828 62) "#142538" "#0B1724" "#68E340" 12 2
    Draw-Text $graphics "INPUT COIN" (Rect 502 588 220 54) 23 "#43D4FF" ([System.Drawing.FontStyle]::Bold) "Center" $script:MonoFontFamily
    Draw-Text $graphics "-> ENTER UNLOCKED ->" (Rect 718 588 340 54) 22 "#DDE9F1" ([System.Drawing.FontStyle]::Bold)
    Draw-Text $graphics "OUTPUT LOCK = OFF" (Rect 1048 588 242 54) 22 "#68E340" ([System.Drawing.FontStyle]::Bold) "Center" $script:MonoFontFamily

    Draw-Text $graphics "OUTPUT CHANGES ONLY AFTER THE STATE CHANGES" (Rect 356 658 1080 42) 25 "#68E340" ([System.Drawing.FontStyle]::Bold)
    Draw-Text $graphics "Self-loop inputs leave both the state and its output unchanged." (Rect 356 700 1080 34) 20 "#A9C5D6" ([System.Drawing.FontStyle]::Regular)

    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $bitmap.Dispose()
}

function Draw-Mealy([string]$path) {
    $canvas = New-Canvas "MEALY MACHINE" "Each selected transition emits an output, including transitions back to the same state."
    $bitmap = $canvas[0]
    $graphics = $canvas[1]

    Draw-FormulaBox $graphics (Rect 194 164 670 66) "NEXT STATE" "= f(STATE, INPUT)" "#43D4FF"
    Draw-FormulaBox $graphics (Rect 928 164 670 66) "OUTPUT" "= g(STATE, INPUT)" "#68E340"

    Draw-GraphArrows $graphics
    Draw-StateNode $graphics (Rect 370 330 312 220) "LOCKED" "" $false $true
    Draw-StateNode $graphics (Rect 1110 330 312 220) "UNLOCKED" "" $false $false

    Draw-Pill $graphics (Rect 630 238 252 46) "INPUT" "COIN" "#43D4FF" 21
    Draw-Pill $graphics (Rect 890 238 372 46) "OUTPUT" "UNLOCK PULSE" "#68E340" 21

    Draw-Pill $graphics (Rect 630 532 252 46) "INPUT" "PUSH" "#43D4FF" 21
    Draw-Pill $graphics (Rect 890 532 372 46) "OUTPUT" "LOCK PULSE" "#68E340" 21

    Draw-Pill $graphics (Rect 22 326 290 46) "INPUT" "PUSH" "#43D4FF" 20
    Draw-Pill $graphics (Rect 22 378 290 46) "OUTPUT" "ALARM" "#68E340" 20

    Draw-Pill $graphics (Rect 1480 326 290 46) "INPUT" "COIN" "#43D4FF" 20
    Draw-Pill $graphics (Rect 1480 378 290 46) "OUTPUT" "RETURN COIN" "#68E340" 20

    Draw-RoundedPanel $graphics (Rect 454 600 884 62) "#142538" "#0B1724" "#68E340" 12 2
    Draw-Text $graphics "STAY LOCKED" (Rect 474 604 230 54) 22 "#DDE9F1" ([System.Drawing.FontStyle]::Bold) "Center" $script:MonoFontFamily
    Draw-Text $graphics "+ INPUT PUSH ->" (Rect 698 604 260 54) 22 "#43D4FF" ([System.Drawing.FontStyle]::Bold) "Center" $script:MonoFontFamily
    Draw-Text $graphics "OUTPUT ALARM" (Rect 950 604 368 54) 24 "#68E340" ([System.Drawing.FontStyle]::Bold) "Center" $script:MonoFontFamily

    Draw-Text $graphics "OUTPUT CAN CHANGE EVEN WHEN THE STATE DOES NOT" (Rect 356 674 1080 42) 25 "#68E340" ([System.Drawing.FontStyle]::Bold)
    Draw-Text $graphics "Read every path as: current state + INPUT -> next state + OUTPUT." (Rect 356 716 1080 34) 20 "#A9C5D6" ([System.Drawing.FontStyle]::Regular)

    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $bitmap.Dispose()
}

$resolvedOutput = Join-Path (Get-Location) $OutputDirectory
[System.IO.Directory]::CreateDirectory($resolvedOutput) | Out-Null

$moorePath = Join-Path $resolvedOutput "cps_fsm_moore_scene.png"
$mealyPath = Join-Path $resolvedOutput "cps_fsm_mealy_output_scene.png"

Draw-Moore $moorePath
Draw-Mealy $mealyPath

Write-Output "Generated:"
Write-Output $moorePath
Write-Output $mealyPath

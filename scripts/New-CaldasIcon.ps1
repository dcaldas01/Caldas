# Render the Caldas monogram at native Windows icon sizes. Run in Windows PowerShell.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore
Add-Type -AssemblyName PresentationFramework
$mark = [Windows.Markup.XamlReader]::Parse(@'
<DrawingImage xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
 <DrawingImage.Drawing>
  <DrawingGroup>
   <GeometryDrawing Brush="Transparent" Geometry="M0,0 H64 V64 H0 Z" />
   <GeometryDrawing Geometry="M2,37 L26,10 H63 L53,21 H31 L16,37 19,43 H51 L41,54 H11 Z">
    <GeometryDrawing.Brush>
     <LinearGradientBrush StartPoint="0,0" EndPoint="0,1">
      <GradientStop Color="#FF93D4" Offset="0"/>
      <GradientStop Color="#FF54AF" Offset="0.22"/>
      <GradientStop Color="#A77BFF" Offset="0.58"/>
      <GradientStop Color="#50EEE6" Offset="1"/>
     </LinearGradientBrush>
    </GeometryDrawing.Brush>
   </GeometryDrawing>
   <GeometryDrawing Brush="#BD90FF" Geometry="M31,27 H51 L42,37 H22 Z"/>
  </DrawingGroup>
 </DrawingImage.Drawing>
</DrawingImage>
'@)
$sizes = 256,128,64,48,40,32,24,20,16
$stream = [IO.MemoryStream]::new()
$writer = [IO.BinaryWriter]::new($stream)
try {
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$sizes.Length)
    $offset = 6 + 16 * $sizes.Length
    $frames = foreach ($size in $sizes) {
        $visual = [Windows.Media.DrawingVisual]::new()
        $dc = $visual.RenderOpen()
        $dc.DrawImage($mark,[Windows.Rect]::new(0,0,$size,$size))
        $dc.Close()
        $image = [Windows.Media.Imaging.RenderTargetBitmap]::new($size,$size,96,96,[Windows.Media.PixelFormats]::Pbgra32)
        $image.Render($visual)
        $png = [Windows.Media.Imaging.PngBitmapEncoder]::new()
        $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($image))
        $frame = [IO.MemoryStream]::new()
        $png.Save($frame)
        $writer.Write([byte]($size % 256))
        $writer.Write([byte]($size % 256))
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([uint32]$frame.Length)
        $writer.Write([uint32]$offset)
        $offset += $frame.Length
        $frame
    }
    foreach ($frame in $frames) {
        $writer.Write($frame.ToArray())
        $frame.Dispose()
    }
    [IO.File]::WriteAllBytes((Join-Path $PSScriptRoot '..\caldas-launcher\Mark.ico'),$stream.ToArray())
} finally { $writer.Dispose() }

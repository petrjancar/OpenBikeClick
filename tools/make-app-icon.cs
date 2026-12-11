#:property OutputType=Exe
#:property UseWPF=true
#:property PublishAot=false

// Draws the app icon (design concept C, "Click and signal") and writes AppIcon.svg and AppIcon.ico.
// Run from the repository root: dotnet run tools/make-app-icon.cs -- src/OpenBikeClick.App/Assets
// The shapes are on a 256 × 256 grid; each icon size is drawn at its own size, not scaled down.
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

var folder = args.Length > 0 ? args[0] : ".";
Directory.CreateDirectory(folder);

var tile = Color.FromRgb(0x0F, 0x6C, 0xBD);
var center = new Point(96, 160);
const double ButtonRadius = 40;
const double DotRadius = 14;
const double StrokeWidth = 22;
double[] arcRadii = [72, 112];
const double ArcFrom = -80;
const double ArcTo = -10;

File.WriteAllText(Path.Combine(folder, "AppIcon.svg"), Svg());

int[] sizes = [16, 20, 24, 32, 40, 48, 64, 256];
var images = sizes.Select(size => (size, png: Png(size))).ToList();
using (var ico = File.Create(Path.Combine(folder, "AppIcon.ico")))
using (var writer = new BinaryWriter(ico))
{
    writer.Write((short)0);
    writer.Write((short)1);
    writer.Write((short)images.Count);
    var offset = 6 + (16 * images.Count);
    foreach (var (size, png) in images)
    {
        writer.Write((byte)(size >= 256 ? 0 : size));
        writer.Write((byte)(size >= 256 ? 0 : size));
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write((short)1);
        writer.Write((short)32);
        writer.Write(png.Length);
        writer.Write(offset);
        offset += png.Length;
    }

    foreach (var (_, png) in images)
    {
        writer.Write(png);
    }
}

Console.WriteLine($"Wrote AppIcon.svg and AppIcon.ico ({string.Join(", ", sizes)} px) to {Path.GetFullPath(folder)}");

byte[] Png(int size)
{
    var visual = new DrawingVisual();
    RenderOptions.SetEdgeMode(visual, EdgeMode.Unspecified);
    using (var context = visual.RenderOpen())
    {
        context.PushTransform(new ScaleTransform(size / 256.0, size / 256.0));
        Draw(context);
        context.Pop();
    }

    var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
    bitmap.Render(visual);
    var encoder = new PngBitmapEncoder();
    encoder.Frames.Add(BitmapFrame.Create(bitmap));
    using var stream = new MemoryStream();
    encoder.Save(stream);
    return stream.ToArray();
}

void Draw(DrawingContext context)
{
    var white = Brushes.White;
    context.DrawRoundedRectangle(new SolidColorBrush(tile), null, new Rect(16, 16, 224, 224), 56, 56);
    context.DrawEllipse(white, null, center, ButtonRadius, ButtonRadius);
    context.DrawEllipse(new SolidColorBrush(tile), null, center, DotRadius, DotRadius);
    var pen = new Pen(white, StrokeWidth) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
    foreach (var radius in arcRadii)
    {
        var figure = new PathFigure { StartPoint = At(radius, ArcFrom) };
        figure.Segments.Add(new ArcSegment(At(radius, ArcTo), new Size(radius, radius), 0, false, SweepDirection.Clockwise, true));
        context.DrawGeometry(null, pen, new PathGeometry([figure]));
    }
}

Point At(double radius, double degrees)
{
    var angle = degrees * Math.PI / 180;
    return new Point(center.X + (radius * Math.Cos(angle)), center.Y + (radius * Math.Sin(angle)));
}

string Svg()
{
    static string F(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);
    var hex = $"#{tile.R:X2}{tile.G:X2}{tile.B:X2}";
    var arcs = string.Join(" ", arcRadii.Select(r =>
    {
        var (from, to) = (At(r, ArcFrom), At(r, ArcTo));
        return $"M{F(from.X)} {F(from.Y)} A{F(r)} {F(r)} 0 0 1 {F(to.X)} {F(to.Y)}";
    }));
    return $"""
        <svg xmlns="http://www.w3.org/2000/svg" width="256" height="256" viewBox="0 0 256 256">
          <rect x="16" y="16" width="224" height="224" rx="56" fill="{hex}"/>
          <circle cx="{F(center.X)}" cy="{F(center.Y)}" r="{F(ButtonRadius)}" fill="#FFFFFF"/>
          <circle cx="{F(center.X)}" cy="{F(center.Y)}" r="{F(DotRadius)}" fill="{hex}"/>
          <path d="{arcs}" fill="none" stroke="#FFFFFF" stroke-width="{F(StrokeWidth)}" stroke-linecap="round"/>
        </svg>

        """;
}

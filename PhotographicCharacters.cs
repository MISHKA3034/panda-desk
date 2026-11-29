using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PandaDesk;

internal sealed partial class PandaScene
{
    private static CharacterArt CreatePortraitArt() => CreatePhotographicArt(
        "PhotoPortrait",
        portrait: (new Int32Rect(4, 8, 1078, 1004), new Rect(170, 8, 290, 270)),
        hand: (new Int32Rect(347, 1121, 322, 327), new Rect(-14, -24, 30, 32)),
        armSample: new Int32Rect(93, 829, 135, 143),
        shoulders: (new Point(247, 208), new Point(382, 208)),
        outline: "#8034322D", mousePawAngle: 26, wristColor: "#CFAC96");

    private static CharacterArt CreateSnowLeopardArt() => CreatePhotographicArt(
        "SnowLeopard",
        portrait: (new Int32Rect(125, 5, 846, 1069), new Rect(214, 11, 214, 270)),
        hand: (new Int32Rect(355, 1114, 391, 334), new Rect(-17, -22, 35, 30)),
        armSample: new Int32Rect(383, 816, 183, 180),
        shoulders: (new Point(253, 207), new Point(389, 207)),
        outline: "#78424A54", mousePawAngle: 34);

    private static CharacterArt CreateYorkieArt() => CreatePhotographicArt(
        "Yorkie",
        portrait: (new Int32Rect(208, 8, 730, 1031), new Rect(225, 8, 188, 266)),
        hand: (new Int32Rect(400, 1144, 244, 298), new Rect(-13.5, -25, 27, 33)),
        armSample: new Int32Rect(510, 817, 155, 170),
        shoulders: (new Point(262, 208), new Point(368, 207)),
        outline: "#7B372D26", mousePawAngle: 34);

    private static CharacterArt CreatePhotographicArt(
        string assetName, (Int32Rect Crop, Rect Destination) portrait, (Int32Rect Crop, Rect Destination) hand,
        Int32Rect armSample, (Point Mouse, Point Keyboard) shoulders, string outline, double mousePawAngle,
        string? wristColor = null)
    {
        BitmapSource sheet = LoadSpriteSheet(assetName);
        var body = Frozen(new CroppedBitmap(sheet, portrait.Crop));
        var paw = Frozen(new CroppedBitmap(sheet, hand.Crop));
        var sleeveSample = Frozen(new CroppedBitmap(sheet, armSample));
        var sleeve = Frozen(new ImageBrush(sleeveSample)
        {
            Stretch = Stretch.UniformToFill,
            TileMode = TileMode.FlipXY,
            ViewportUnits = BrushMappingMode.Absolute,
            Viewport = new Rect(0, 0, 33, 36),
        });
        Brush wrist = wristColor == null ? sleeve : Solid(wristColor);
        DrawingGroup[] turns = LoadSpriteFrames(assetName + "Turns", portrait.Destination, 5);

        return new CharacterArt(
            dc => dc.DrawImage(body, portrait.Destination),
            null, sleeve, sleeve, wrist, wrist,
            dc => dc.DrawImage(paw, hand.Destination),
            armOutline: Solid(outline), mousePawAngle: mousePawAngle,
            mouseShoulder: shoulders.Mouse, keyboardShoulder: shoulders.Keyboard,
            spriteTurns: turns);
    }

    private static BitmapSource LoadSpriteSheet(string assetName)
    {
        using var stream = typeof(PandaScene).Assembly.GetManifestResourceStream($"PandaDesk.Assets.{assetName}.png")
            ?? throw new InvalidOperationException($"The embedded artwork for {assetName} is missing.");
        return Frozen(BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad));
    }

    private static DrawingGroup[] LoadSpriteFrames(string assetName, Rect neutralBounds, int frameCount)
    {
        BitmapSource sheet = LoadSpriteSheet(assetName);
        var alpha = new FormatConvertedBitmap(sheet, PixelFormats.Bgra32, null, 0);
        int cellWidth = sheet.PixelWidth / 3;
        int cellHeight = sheet.PixelHeight / 2;
        int stride = cellWidth * 4;
        byte[] pixels = new byte[stride * cellHeight];
        var poses = new DrawingGroup[frameCount];
        for (int pose = 0; pose < poses.Length; pose++)
        {
            var cell = new Int32Rect(pose % 3 * cellWidth, pose / 3 * cellHeight, cellWidth, cellHeight);
            alpha.CopyPixels(cell, pixels, stride, 0);
            Int32Rect crop = SpriteBounds(cell, pixels, stride);
            var image = Frozen(new CroppedBitmap(sheet, crop));
            double width = neutralBounds.Height * crop.Width / crop.Height;
            var placement = new Rect(neutralBounds.X + (neutralBounds.Width - width) / 2,
                neutralBounds.Y + 2, width, neutralBounds.Height);
            poses[pose] = Layer(dc => dc.DrawImage(image, placement));
        }
        return poses;
    }

    private static Int32Rect SpriteBounds(Int32Rect cell, byte[] pixels, int stride)
    {
        int left = cell.Width;
        int top = cell.Height;
        int right = -1;
        int bottom = -1;
        for (int y = 0; y < cell.Height; y++)
        {
            for (int x = 0; x < cell.Width; x++)
            {
                if (pixels[y * stride + x * 4 + 3] < 48)
                    continue;

                left = Math.Min(left, x);
                top = Math.Min(top, y);
                right = Math.Max(right, x);
                bottom = Math.Max(bottom, y);
            }
        }
        if (right < left || bottom < top)
            throw new InvalidOperationException("A head pose is missing from its sprite sheet.");

        const int margin = 5;
        left = Math.Max(0, left - margin);
        top = Math.Max(0, top - margin);
        right = Math.Min(cell.Width - 1, right + margin);
        bottom = Math.Min(cell.Height - 1, bottom + margin);
        return new Int32Rect(cell.X + left, cell.Y + top, right - left + 1, bottom - top + 1);
    }

    private void DrawSpriteTurn(DrawingContext dc, DrawingGroup neutral, DrawingGroup[] turns, double now)
    {
        double t = Limits.Clamp((now - spritePoseChanged) / 0.055, 0, 1);
        double blend = t * t * (3 - 2 * t);
        DrawSpritePose(dc, neutral, turns, previousSpritePose, 1 - blend);
        DrawSpritePose(dc, neutral, turns, spritePose, blend);
    }

    private void DrawSpritePose(DrawingContext dc, DrawingGroup neutral, DrawingGroup[] turns, int pose, double opacity)
    {
        if (opacity < 0.002)
            return;

        dc.PushOpacity(opacity);
        if (pose == -1)
        {
            dc.DrawDrawing(neutral);
        }
        else
        {
            double residualTurn = headYaw - (pose - 2) / 2.0;
            dc.PushTransform(new TranslateTransform(headYaw * 3 + residualTurn * 6, headDip * 2));
            dc.DrawDrawing(turns[pose]);
            dc.Pop();
        }
        dc.Pop();
    }
}

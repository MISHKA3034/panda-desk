using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PandaDesk;

internal sealed partial class PandaScene : FrameworkElement
{
    public const double SceneWidth = 620;
    public const double SceneHeight = 391;
    private static readonly Dictionary<string, Brush> BrushesByColor = new();
    private static readonly Dictionary<(Brush, double), Pen> Pens = new();
    private static readonly Dictionary<string, Geometry> Geometries = new();
    private static readonly Point MouseHome = new(151, 285);
    private static readonly Point HandHome = new(353, 236);
    private static readonly Point HeadPivot = new(320, 201);
    private static readonly MatrixTransform KeyboardBaseTransform = Frozen(new MatrixTransform(1, 0, -0.27, 0.97, 280, 239));
    // Rotate the working surface before applying the desk's perspective.
    private static readonly Matrix KeysMatrix = Matrix.Multiply(
        new Matrix(-1, 0, 0, -1, KeyboardLayout.Width, KeyboardLayout.Height), KeyboardBaseTransform.Matrix);
    private static readonly MatrixTransform KeysTransform = Frozen(new MatrixTransform(KeysMatrix));
    private static readonly Typeface KeyTypeface = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

    private static readonly Brush Ink = Solid("#302439");
    private static readonly Brush Russet = Solid("#9D4B45");
    private static readonly Brush Ginger = Solid("#E88455");
    private static readonly Brush Cream = Solid("#FFE6C0");
    private static readonly Brush CreamLight = Solid("#FFF2D5");
    private static readonly Brush Mint = Solid("#79E1C9");
    private static readonly Brush White = Solid("#FFFDF7");
    private static readonly Brush KeyBed = Solid("#3D3A58");
    private static readonly Brush KeySide = Solid("#4B4969");
    private static readonly Brush KeyTop = Solid("#6C6A88");
    private static readonly Brush KeyLabel = Solid("#E6E3F4");
    private static readonly Brush GlowSide = Solid("#46ACAA");
    private static readonly Brush MouseCase = Gradient("#FCF8FF", "#A19BBC");
    private static readonly Brush MouseBase = Solid("#534B73");
    private static readonly Brush MouseButtons = Gradient("#FFF9F6", "#D1CEE6");
    private static readonly Brush Muzzle = Gradient("#FFF4D4", "#F7D0A7");
    private static readonly Brush Eye = Gradient("#271C34", "#634451");
    private static readonly Brush OuterEar = Gradient("#E59161", "#AA4F46");
    private static readonly Brush Fur = Gradient("#FFB66F", "#BF5D4B");
    private static readonly Brush Scarf = Gradient("#78D4B9", "#308C84");
    private static readonly Brush Tail = Gradient("#EBA16A", "#C16A55");
    private static readonly Brush Shadow = Frozen(new RadialGradientBrush(Tint("#82312246"), Tint("#00312246")));

    private static readonly Geometry TailShape = Shape("M 398,261 C 415,230 423,209 466,194 C 513,178 503,133 542,128 C 574,124 586,153 578,181 C 566,226 514,247 473,254 C 443,259 423,268 411,280 Z");
    private static readonly Geometry HeadShape = Shape("M 222,107 C 240,78 276,65 316,64 C 359,61 401,78 419,109 C 436,138 425,173 400,191 C 378,208 353,216 323,216 C 289,215 260,206 241,194 C 210,173 199,142 222,107 Z");
    private static readonly Geometry MouseShape = Shape("M -17,8 C -18,-9 -13,-25 0,-27 C 14,-28 21,-16 21,1 C 21,15 15,23 2,24 C -9,25 -16,19 -17,8 Z");
    private static readonly Geometry LeftButton = Shape("M -14,-4 C -13,-18 -8,-24 0,-24 L 0,-4 Q -7,-2 -14,-4 Z");
    private static readonly Geometry RightButton = Shape("M 3,-24 C 12,-23 17,-17 18,-4 Q 10,-2 3,-4 Z");
    private static readonly Geometry PawShape = Shape("M -12,-7 C -9,-12 -3,-12 3,-10 C 10,-9 14,-5 14,0 C 14,4 10,7 5,7 L -5,7 C -11,7 -15,3 -12,-7 Z");
    private static readonly Geometry LeftCheek = Shape("M 214,149 C 233,139 249,141 270,159 C 284,171 297,177 319,179 C 337,170 357,168 372,154 C 388,139 411,137 430,148 C 427,189 382,214 322,217 C 270,214 228,196 214,165 Z");

    private readonly InputMonitor input;
    private readonly DrawingGroup desk;
    private readonly Dictionary<WidgetCharacter, CharacterArt> characters;
    private readonly DrawingGroup keyboard;
    private readonly Dictionary<DeskKey, FormattedText> keyLabels = new();
    private readonly double born = InputMonitor.Now;
    private double lastFrame;
    private double nextBlink;
    private double blinkAt = -1;
    private Point animatedMouse = MouseHome;
    private Point animatedHand = HandHome;
    private Vector movement;
    private Point pointerCenter;
    private Vector pointerRange;
    private Rect pointerScreen = Rect.Empty;
    private double mouseAngle;
    private double mouseAttentionUntil;
    private double headYaw;
    private double headDip;
    private int spritePose = -1;
    private int previousSpritePose = -1;
    private double spritePoseChanged;
    private CharacterArt character;

    public PandaScene(InputMonitor input, WidgetCharacter initialCharacter)
    {
        this.input = input;
        desk = Layer(DrawDesk);
        characters = new Dictionary<WidgetCharacter, CharacterArt>
        {
            [WidgetCharacter.RedPanda] = new(DrawPandaBody, DrawPandaFace, Ginger, Russet, Cream, Solid("#B07D76"),
                drawHead: DrawPandaHead, drawCollar: DrawPandaCollar),
            [WidgetCharacter.HoodedChibi] = CreateHoodedChibiArt(),
            [WidgetCharacter.PhotoPortrait] = CreatePortraitArt(),
            [WidgetCharacter.SnowLeopard] = CreateSnowLeopardArt(),
            [WidgetCharacter.Yorkie] = CreateYorkieArt(),
        };
        character = characters[initialCharacter];
        keyboard = Layer(DrawKeyboard);
        Loaded += (_, _) => CompositionTarget.Rendering += Animate;
        Unloaded += (_, _) => CompositionTarget.Rendering -= Animate;
        nextBlink = born + 2.9;
    }

    public void ShowCharacter(WidgetCharacter selection)
    {
        character = characters[selection];
        InvalidateVisual();
    }

    private void Animate(object? sender, EventArgs args)
    {
        double now = InputMonitor.Now;
        double elapsed = now - lastFrame;
        if (elapsed < 0.012)
            return;

        lastFrame = now;
        double dt = Math.Min(elapsed, 0.05);
        double ease = 1 - Math.Exp(-23 * dt);
        Point pointer = input.Pointer;
        if (!pointerScreen.Contains(pointer))
        {
            var bounds = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)pointer.X, (int)pointer.Y)).Bounds;
            pointerScreen = new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height);
            pointerCenter = new Point(bounds.X + bounds.Width / 2.0, bounds.Y + bounds.Height / 2.0);
            pointerRange = new Vector(Math.Max(1, bounds.Width / 2.0), Math.Max(1, bounds.Height / 2.0));
        }
        Vector delta = input.TakeMovement();
        movement *= Math.Exp(-9 * dt);
        movement += new Vector(delta.X * 0.10, delta.Y * 0.10);
        movement = new Vector(Limits.Clamp(movement.X, -24, 24), Limits.Clamp(movement.Y, -22, 22));
        Vector offset = default;
        if (input.Running)
        {
            offset.X = (pointer.X - pointerCenter.X) / pointerRange.X * 34 + movement.X;
            offset.Y = (pointer.Y - pointerCenter.Y) / pointerRange.Y * 15 + movement.Y;
        }
        offset = new Vector(Limits.Clamp(offset.X, -43, 44), Limits.Clamp(offset.Y, -16, 20));
        animatedMouse += (MouseHome + offset - animatedMouse) * ease;
        mouseAngle += (offset.X * 0.24 + delta.X * 0.035 - mouseAngle) * ease;

        DeskKey? last = input.Keyboard.KeyToWatch(now);
        Point target = HandHome;
        Point? gaze = null;
        if (last != null)
        {
            Rect key = last.Bounds;
            target = KeysMatrix.Transform(new Point(key.Left + key.Width / 2, key.Top + key.Height / 2));
            gaze = target;
            target.Y -= last.Pulse.Down ? 2.5 : 5;
        }
        animatedHand += (target - animatedHand) * (1 - Math.Exp(-34 * dt));

        if (delta.LengthSquared > 1 || input.Left.Down || input.Right.Down || input.Middle.Down || input.ScrollUntil > now)
            mouseAttentionUntil = now + 0.38;
        if (gaze == null && input.Running && now < mouseAttentionUntil)
            gaze = animatedMouse;

        double yawTarget = 0;
        double dipTarget = 0;
        if (gaze is { } observed)
        {
            yawTarget = Limits.Clamp((observed.X - HeadPivot.X) / 190, -1, 1);
            dipTarget = Limits.Clamp(0.66 + (observed.Y - 249) / 210, 0.62, 1);
        }
        double turnEase = 1 - Math.Exp(-(gaze.HasValue ? 19 : 12) * dt);
        headYaw += (yawTarget - headYaw) * turnEase;
        headDip += (dipTarget - headDip) * turnEase;
        int nextPose = headDip < (spritePose == -1 ? 0.34 : 0.27) ? -1 : (int)Math.Round((headYaw + 1) * 2);
        if (nextPose != spritePose)
        {
            previousSpritePose = spritePose;
            spritePose = nextPose;
            spritePoseChanged = now;
        }

        if (now >= nextBlink)
        {
            blinkAt = now;
            nextBlink = now + 3.7 + Math.Sin(now) * 0.9;
        }
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double now = InputMonitor.Now;
        dc.PushTransform(new ScaleTransform(ActualWidth / SceneWidth, ActualHeight / SceneHeight));
        Ellipse(dc, Shadow, 312, 357, 290, 30);

        double bob = Math.Sin((now - born) * 2.2) * 1.5;
        dc.PushTransform(new TranslateTransform(0, bob));
        DrawCharacter(dc, now);
        dc.Pop();

        dc.DrawDrawing(desk);
        DrawKeys(dc, now);
        RotateTransform mouseRotation = new(168 + mouseAngle);
        Point mouseGrip = animatedMouse + mouseRotation.Value.Transform(new Vector(-15, 12));
        Vector bodyOffset = new(0, bob);
        DrawArm(dc, character.MouseShoulder + bodyOffset, mouseGrip, true, character);
        DrawMouse(dc, now, mouseRotation);
        DrawArm(dc, character.KeyboardShoulder + bodyOffset, animatedHand, false, character);
        dc.Pop();
    }

    private static void DrawPandaBody(DrawingContext dc)
    {
        dc.DrawGeometry(Tail, Stroke(Ink, 4.3), TailShape);
        dc.PushClip(TailShape);
        dc.DrawGeometry(Russet, null, Shape("M 535,121 C 535,147 558,162 590,163 L 594,115 Z M 506,162 C 517,175 542,188 575,186 L 560,208 C 528,205 507,192 493,179 Z M 468,188 C 480,209 497,220 526,226 L 499,241 C 477,231 459,218 453,195 Z"));
        dc.DrawGeometry(null, Stroke(Solid("#68FFE0AB"), 5), Shape("M 497,200 C 530,188 520,155 548,145"));
        dc.Pop();

        dc.DrawGeometry(Gradient("#DF875C", "#924B46"), Stroke(Ink, 4.3),
            Shape("M 229,245 C 214,227 227,198 247,183 C 285,155 350,150 386,178 C 413,198 428,224 412,244 Z"));
    }

    private static void DrawPandaHead(DrawingContext dc)
    {
        dc.DrawGeometry(OuterEar, Stroke(Ink, 4.7), Shape("M 227,116 C 212,107 204,67 220,46 C 236,29 264,54 278,82 Z"));
        dc.DrawGeometry(OuterEar, Stroke(Ink, 4.7), Shape("M 372,80 C 389,57 410,38 425,46 C 442,58 438,95 420,115 Z"));
        dc.DrawGeometry(Muzzle, null, Shape("M 227,95 C 218,78 217,56 227,53 C 235,50 252,62 258,76 Z M 393,77 C 401,65 413,54 421,55 C 431,59 428,79 419,96 Z"));
        dc.DrawGeometry(Solid("#D07F74"), null, Shape("M 229,92 C 224,82 224,67 229,65 C 236,62 246,71 248,77 Z M 403,77 C 409,69 418,63 421,66 C 426,72 421,84 417,91 Z"));

        dc.DrawGeometry(Fur, Stroke(Ink, 4.7), HeadShape);
        dc.PushClip(HeadShape);
        dc.DrawGeometry(Solid("#5DFFE4A6"), null, Shape("M 222,103 C 273,65 366,60 412,104 C 395,78 373,60 321,62 C 273,65 248,63 222,103 Z"));
        dc.DrawGeometry(Muzzle, null, LeftCheek);
        dc.DrawGeometry(Solid("#9CE5A77E"), null, Shape("M 218,164 C 233,170 252,160 274,181 C 252,184 226,181 218,164 Z M 369,180 C 394,158 410,165 428,157 C 428,176 397,187 369,180 Z"));
        dc.Pop();
        dc.DrawGeometry(null, Stroke(Ink, 4.1), HeadShape);

        dc.DrawGeometry(Solid("#B6614B"), null, Shape("M 286,89 C 294,99 303,102 311,100 C 300,95 299,86 302,81 C 311,93 319,99 334,96 C 324,92 320,84 321,78 C 333,88 347,91 355,89 C 344,77 323,72 307,73 C 297,75 290,80 286,89 Z"));
    }

    private static void DrawPandaCollar(DrawingContext dc)
    {
        dc.DrawGeometry(Scarf, Stroke(Ink, 3), Shape("M 265,199 C 288,212 319,215 344,210 C 365,207 375,203 382,200 Q 386,208 380,216 C 365,227 306,232 278,220 Q 265,214 265,199 Z"));
        dc.DrawGeometry(Scarf, Stroke(Ink, 2.7), Shape("M 362,215 Q 376,208 384,216 L 398,232 Q 387,238 381,235 L 366,223 Z"));
        dc.DrawGeometry(Solid("#C38CF1D5"), Stroke(Ink, 2.6), Shape("M 354,212 Q 363,208 371,214 Q 376,222 367,226 Q 356,228 351,222 Z"));
    }

    private void DrawCharacter(DrawingContext dc, double now)
    {
        if (character.SpriteTurns is { } spriteTurns)
        {
            DrawSpriteTurn(dc, character.Body, spriteTurns, now);
            return;
        }

        dc.DrawDrawing(character.Body);
        double turn = Math.Abs(headYaw);
        dc.PushTransform(new TranslateTransform(10 * headYaw, 5 * headDip));
        dc.PushTransform(new RotateTransform(4 * headYaw, HeadPivot.X, HeadPivot.Y));
        dc.PushTransform(new ScaleTransform(1 - 0.15 * turn, 1 - 0.09 * headDip, HeadPivot.X, HeadPivot.Y));
        dc.DrawDrawing(character.Head);

        double since = now - blinkAt;
        double blink = since >= 0 && since < 0.16 ? Math.Sin(since / 0.16 * Math.PI) : 0;
        dc.PushTransform(new TranslateTransform(11 * headYaw, 7 * headDip));
        dc.PushTransform(new ScaleTransform(1 - 0.16 * turn, 1, HeadPivot.X, 154));
        character.DrawFace?.Invoke(dc, blink, 5 * headYaw, 5 * headDip);
        dc.Pop();
        dc.Pop();
        dc.Pop();
        dc.Pop();
        dc.Pop();
        dc.DrawDrawing(character.Collar);
    }

    private static void DrawPandaFace(DrawingContext dc, double blink, double x, double y)
    {
        dc.DrawGeometry(Cream, null, Shape("M 243,123 C 245,114 258,105 273,109 C 283,112 283,120 275,123 C 263,125 255,126 248,130 C 244,131 242,127 243,123 Z M 364,110 C 377,105 390,115 391,123 C 392,128 389,131 384,129 C 375,124 367,125 361,122 C 353,118 356,112 364,110 Z"));
        DrawEye(dc, 269, 144, blink, x, y);
        DrawEye(dc, 371, 144, blink, x, y);
        dc.DrawGeometry(Ink, null, Shape("M 308,162 C 309,156 331,155 333,162 Q 333,168 322,172 Q 311,171 308,162 Z"));
        Ellipse(dc, Solid("#BC977C86"), 319, 160, 6, 1.5);
        dc.DrawGeometry(null, Stroke(Ink, 2.5), Shape("M 321,169 L 321,178 M 310,178 Q 314,186 321,178 Q 328,185 334,177"));
        dc.DrawGeometry(null, Stroke(Solid("#C493625C"), 1.6), Shape("M 244,173 L 248,174 M 251,168 L 255,170 M 388,170 L 392,167 M 395,175 L 399,173"));
    }

    private static void DrawEye(DrawingContext dc, double centerX, double centerY, double blink, double x, double y)
    {
        if (blink > 0.86)
        {
            dc.DrawGeometry(null, Stroke(Ink, 3.4),
                Curve(new Point(centerX - 13, centerY + 1), new Point(centerX - 6, centerY + 7),
                    new Point(centerX + 7, centerY + 7), new Point(centerX + 13, centerY)));
            return;
        }
        dc.PushTransform(new ScaleTransform(1, Math.Max(0.14, 1 - blink), centerX, centerY));
        Ellipse(dc, Ink, centerX, centerY, 16, 18);
        Ellipse(dc, Eye, centerX + 0.3, centerY + 0.9, 13, 15.3);
        Ellipse(dc, Ink, centerX + x, centerY + y, 9.5, 10.8);
        Ellipse(dc, White, centerX - 4.5 + x, centerY - 6.2 + y, 4.8, 4.5);
        Ellipse(dc, Solid("#F7B7A2"), centerX + 6 + x, centerY + 6.8 + y, 2.25, 2.05);
        dc.Pop();
    }

    private static void DrawDesk(DrawingContext dc)
    {
        Geometry top = Shape("M 102,218 L 532,218 Q 547,218 554,231 L 600,331 Q 606,344 590,347 L 36,347 Q 19,344 28,331 L 81,231 Q 88,218 102,218 Z");
        dc.DrawGeometry(Gradient("#807094", "#554663"), Stroke(Ink, 4.1),
            Shape("M 28,330 L 596,329 L 602,345 Q 603,359 589,361 L 35,361 Q 19,359 22,345 Z"));
        dc.DrawGeometry(Gradient("#E4D9EE", "#AB9AC2"), Stroke(Ink, 4.1), top);
        dc.DrawGeometry(null, Stroke(Solid("#ABFFF3FD"), 2.3), Shape("M 42,339 L 585,339 M 100,225 L 534,225"));
        dc.DrawGeometry(null, Stroke(Solid("#A485789C"), 1.8), Shape("M 35,352 L 590,352"));
        dc.DrawGeometry(Solid("#29302D51"), null,
            Shape("M 102,249 L 240,249 Q 250,250 246,263 L 220,332 Q 217,341 208,341 L 67,341 Q 58,340 62,330 L 90,261 Q 95,250 102,249 Z"));
        dc.DrawGeometry(Gradient("#63597C", "#423854"), Stroke(Solid("#5C4E70"), 2.8),
            Shape("M 100,243 L 235,243 Q 245,243 240,256 L 215,326 Q 212,334 203,334 L 65,334 Q 57,334 61,324 L 87,253 Q 91,244 100,243 Z"));
        dc.DrawGeometry(null, Stroke(Solid("#C69388AC"), 1.4),
            Shape("M 101,249 L 233,249 Q 237,249 234,256 L 210,325 Q 208,329 203,329 L 66,329 Q 64,329 66,325 L 92,255 Q 94,249 101,249 Z"));
        dc.DrawGeometry(null, Stroke(Solid("#8CAF9BC5"), 1.3),
            Shape("M 74,314 L 87,314 M 71,320 L 84,320 M 214,254 L 226,254 M 212,259 L 224,259"));
        DrawDrink(dc);
    }

    private void DrawKeyboard(DrawingContext dc)
    {
        dc.PushTransform(KeyboardBaseTransform);
        dc.DrawRoundedRectangle(Solid("#583A2D4D"), null, new Rect(-1, 4, KeyboardLayout.Width + 2, KeyboardLayout.Height + 1), 7, 7);
        var bounds = new Rect(0, 0, KeyboardLayout.Width, KeyboardLayout.Height);
        dc.DrawRoundedRectangle(Gradient("#595673", "#3B3754"), Stroke(Ink, 2.4), bounds, 7, 7);
        dc.DrawRoundedRectangle(KeyBed, Stroke(Solid("#817C99"), 0.7), new Rect(3.2, 2.3, KeyboardLayout.Width - 6.4, KeyboardLayout.Height - 6), 5, 5);
        dc.Pop();

        dc.PushTransform(KeysTransform);
        foreach (DeskKey key in input.Keyboard.Keys)
        {
            Rect keyBounds = key.Bounds;
            dc.DrawRoundedRectangle(KeySide, null, keyBounds, 2.15, 2.15);
            keyBounds.Y += 1.9;
            keyBounds.Height -= 1.9;
            dc.DrawRoundedRectangle(KeyTop, null, keyBounds, 1.75, 1.75);
            if (key.Label.Length == 0)
            {
                dc.DrawRoundedRectangle(KeyLabel, null, new Rect(keyBounds.X + 27, keyBounds.Y + 4.6, 24, 0.65), 0.3, 0.3);
                continue;
            }

            double size = key.Label.Length > 2 && keyBounds.Width < 14 ? 4.1 : 5.65;
            FormattedText label = new(key.Label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                KeyTypeface, size, KeyLabel, 1.0);
            keyLabels.Add(key, new FormattedText(key.Label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                KeyTypeface, size, Ink, 1.0));
            dc.DrawText(label, CenterLabel(label, keyBounds));
        }
        dc.Pop();
    }

    private void DrawKeys(DrawingContext dc, double now)
    {
        dc.DrawDrawing(keyboard);
        dc.PushTransform(KeysTransform);
        foreach (DeskKey key in input.Keyboard.Keys)
        {
            double light = key.Pulse.Brightness(now);
            if (light <= 0)
                continue;

            dc.PushOpacity(light);
            Rect lit = key.Bounds;
            dc.DrawRoundedRectangle(GlowSide, null, lit, 2.1, 2.1);
            lit.Y += key.Pulse.Down ? 0.55 : 1.9;
            lit.Height -= 1.9;
            dc.DrawRoundedRectangle(Mint, null, lit, 1.8, 1.8);
            if (keyLabels.TryGetValue(key, out FormattedText label))
                dc.DrawText(label, CenterLabel(label, lit));
            else
                dc.DrawRoundedRectangle(Ink, null, new Rect(lit.X + 27, lit.Y + 4.1, 24, 0.75), 0.3, 0.3);
            dc.Pop();
        }
        dc.Pop();
    }

    private static Point CenterLabel(FormattedText label, Rect key) =>
        new(key.X + (key.Width - label.Width) / 2, key.Y + (key.Height - label.Height) / 2);

    private static void DrawDrink(DrawingContext dc)
    {
        Ellipse(dc, Solid("#4C33233E"), 78, 263, 27, 7);
        dc.DrawGeometry(null, Stroke(Ink, 7), Shape("M 89,231 C 112,223 111,245 92,248"));
        dc.DrawGeometry(null, Stroke(Solid("#A4E2D2"), 3.5), Shape("M 89,231 C 112,223 111,245 92,248"));
        dc.DrawGeometry(Gradient("#C8F1DB", "#62B5AD"), Stroke(Ink, 2.6),
            Shape("M 57,220 L 95,220 L 92,248 Q 90,261 77,262 Q 63,261 61,250 Z"));
        Ellipse(dc, Ink, 76, 221, 20, 7);
        Ellipse(dc, Solid("#C48A77"), 76, 222, 16, 4.2);
        dc.DrawGeometry(null, Stroke(CreamLight, 1.5), Shape("M 66,232 L 68,247"));
        dc.DrawGeometry(CreamLight, null, Shape("M 77,242 L 81,237 L 85,242 L 81,247 Z"));
    }

    private void DrawMouse(DrawingContext dc, double now, RotateTransform rotation)
    {
        dc.PushTransform(new TranslateTransform(animatedMouse.X, animatedMouse.Y));
        Ellipse(dc, Solid("#78332945"), 3, 15, 22, 15);
        dc.PushTransform(new TranslateTransform(0, 2.7));
        dc.PushTransform(rotation);
        dc.DrawGeometry(MouseBase, Stroke(Ink, 3), MouseShape);
        dc.Pop();
        dc.Pop();
        dc.PushTransform(rotation);
        dc.DrawGeometry(MouseCase, Stroke(Ink, 2.7), MouseShape);
        dc.DrawGeometry(MouseButtons, null, LeftButton);
        dc.DrawGeometry(MouseButtons, null, RightButton);
        DrawButtonPulse(dc, LeftButton, input.Left.Brightness(now));
        DrawButtonPulse(dc, RightButton, input.Right.Brightness(now));
        dc.DrawGeometry(null, Stroke(MouseBase, 1.05), Shape("M -16,-4 Q -4,0 2,-4 Q 10,-1 18,-4 M 1,-25 L 1,-6"));
        double scroll = now < input.ScrollUntil ? Limits.Clamp((input.ScrollUntil - now) * 9, 0, 1) : 0;
        bool wheelLit = scroll > 0 || input.Middle.Brightness(now) > 0;
        double shift = scroll * (input.Scroll.Y + input.Scroll.X);
        dc.DrawRoundedRectangle(wheelLit ? Mint : MouseBase, null, new Rect(-1.9, -18 - 2 * shift, 6, 11), 2, 2);
        dc.DrawLine(Stroke(wheelLit ? Ink : KeyLabel, 0.9), new Point(-0.7, -12 - 2 * shift), new Point(3.1, -12 - 2 * shift));
        dc.DrawGeometry(null, Stroke(Solid("#B6FFF9FF"), 1.5), Shape("M -10,6 Q -10,14 -4,17"));
        dc.Pop();
        dc.Pop();
    }

    private static void DrawButtonPulse(DrawingContext dc, Geometry button, double amount)
    {
        if (amount <= 0)
            return;
        dc.PushOpacity(amount);
        dc.DrawGeometry(Mint, null, button);
        dc.Pop();
    }

    private static void DrawArm(DrawingContext dc, Point start, Point end, bool left, CharacterArt art)
    {
        Point wrist = left ? end : end + new Vector(-6, -7);
        Point firstBend = start + (left ? new Vector(-30, 5) : new Vector(18, 3));
        Point secondBend = wrist + (left ? new Vector(24, -20) : new Vector(3, -26));
        Geometry arm = Curve(start, firstBend, secondBend, wrist);
        dc.DrawGeometry(null, Stroke(art.ArmOutline, (left ? 20 : 22) * art.ArmWidthScale), arm);
        dc.DrawGeometry(null, Stroke(left ? art.MouseSleeve : art.KeyboardSleeve, (left ? 14.5 : 16) * art.ArmWidthScale), arm);
        Point elbow = wrist + (left ? new Vector(15, -10) : new Vector(2, -16));
        dc.DrawGeometry(null, Stroke(art.Hand, (left ? 11 : 13) * art.ArmWidthScale),
            Curve(elbow, elbow + new Vector(-4, 4), wrist, wrist));
        if (art.Paw != null)
        {
            Point pawCenter = left ? wrist + new Vector(2, 0) : end + new Vector(0, -9);
            dc.PushTransform(new TranslateTransform(pawCenter.X, pawCenter.Y));
            dc.PushTransform(new RotateTransform(left ? art.MousePawAngle : 12));
            dc.DrawDrawing(art.Paw);
            dc.Pop();
            dc.Pop();
            return;
        }

        if (left)
        {
            Ellipse(dc, Ink, wrist.X + 1.7, wrist.Y, 8.6, 8.4);
            Ellipse(dc, art.Hand, wrist.X + 1.7, wrist.Y + 0.8, 6.1, 6.5);
            return;
        }

        dc.PushTransform(new TranslateTransform(end.X, end.Y - 7));
        dc.PushTransform(new RotateTransform(12));
        dc.DrawGeometry(art.Hand, Stroke(Ink, 2.1), PawShape);
        dc.DrawGeometry(null, Stroke(art.Fingers, 1.0), Shape("M -1,2 Q 0,4 0,6 M 5,1 Q 7,4 7,6"));
        dc.Pop();
        dc.Pop();
    }

    private sealed class CharacterArt
    {
        public DrawingGroup Body { get; }
        public DrawingGroup? Head { get; }
        public DrawingGroup? Collar { get; }
        public DrawingGroup[]? SpriteTurns { get; }
        public Action<DrawingContext, double, double, double>? DrawFace { get; }
        public Brush MouseSleeve { get; }
        public Brush KeyboardSleeve { get; }
        public Brush Hand { get; }
        public Brush Fingers { get; }
        public DrawingGroup? Paw { get; }
        public Brush ArmOutline { get; }
        public double MousePawAngle { get; }
        public Point MouseShoulder { get; }
        public Point KeyboardShoulder { get; }
        public double ArmWidthScale { get; }

        public CharacterArt(Action<DrawingContext> drawBody, Action<DrawingContext, double, double, double>? drawFace,
            Brush mouseSleeve, Brush keyboardSleeve, Brush hand, Brush fingers, Action<DrawingContext>? drawPaw = null,
            Brush? armOutline = null, double mousePawAngle = -46, Point? mouseShoulder = null, Point? keyboardShoulder = null,
            Action<DrawingContext>? drawHead = null, Action<DrawingContext>? drawCollar = null,
            DrawingGroup[]? spriteTurns = null, double armWidthScale = 1)
        {
            Body = Layer(drawBody);
            Head = drawHead == null ? null : Layer(drawHead);
            Collar = drawCollar == null ? null : Layer(drawCollar);
            SpriteTurns = spriteTurns;
            DrawFace = drawFace;
            MouseSleeve = mouseSleeve;
            KeyboardSleeve = keyboardSleeve;
            Hand = hand;
            Fingers = fingers;
            Paw = drawPaw == null ? null : Layer(drawPaw);
            ArmOutline = armOutline ?? Ink;
            MousePawAngle = mousePawAngle;
            MouseShoulder = mouseShoulder ?? new Point(244, 210);
            KeyboardShoulder = keyboardShoulder ?? new Point(390, 207);
            ArmWidthScale = armWidthScale;
        }
    }

    private static Geometry Curve(Point start, Point control1, Point control2, Point end)
    {
        StreamGeometry curve = new();
        using (StreamGeometryContext context = curve.Open())
        {
            context.BeginFigure(start, false, false);
            context.BezierTo(control1, control2, end, true, false);
        }
        return curve;
    }

    private static void Ellipse(DrawingContext dc, Brush fill, double x, double y, double radiusX, double radiusY) =>
        dc.DrawEllipse(fill, null, new Point(x, y), radiusX, radiusY);

    private static DrawingGroup Layer(Action<DrawingContext> draw)
    {
        DrawingGroup group = new();
        using (DrawingContext context = group.Open())
            draw(context);
        return Frozen(group);
    }

    private static T Frozen<T>(T resource) where T : Freezable
    {
        resource.Freeze();
        return resource;
    }

    private static Brush Solid(string color)
    {
        if (!BrushesByColor.TryGetValue(color, out Brush brush))
        {
            brush = Frozen(new SolidColorBrush(Tint(color)));
            BrushesByColor.Add(color, brush);
        }
        return brush;
    }

    private static Pen Stroke(Brush brush, double size)
    {
        var key = (brush, size);
        if (!Pens.TryGetValue(key, out Pen pen))
        {
            pen = Frozen(new Pen(brush, size) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round });
            Pens.Add(key, pen);
        }
        return pen;
    }

    private static Geometry Shape(string data)
    {
        if (!Geometries.TryGetValue(data, out Geometry geometry))
        {
            geometry = Frozen(Geometry.Parse(data));
            Geometries.Add(data, geometry);
        }
        return geometry;
    }

    private static Brush Gradient(string start, string end) =>
        Frozen(new LinearGradientBrush(Tint(start), Tint(end), new Point(0.15, 0), new Point(0.85, 1)));

    private static Color Tint(string value) => (Color)ColorConverter.ConvertFromString(value);
}

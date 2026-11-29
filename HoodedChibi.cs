using System;
using System.Windows;
using System.Windows.Media;

namespace PandaDesk;

internal sealed partial class PandaScene
{
    private static void DrawHoodedChibiBody(DrawingContext dc)
    {
        dc.DrawGeometry(Gradient("#FFD39C", "#EC7544"), Stroke(Ink, 4),
            Shape("M 233,240 C 210,225 211,196 228,180 C 250,161 277,167 320,168 C 366,165 405,167 420,193 Q 438,218 412,243 Z"));
    }

    private static void DrawHoodedChibiHead(DrawingContext dc)
    {
        Brush hood = Gradient("#FFA052", "#E95A37");
        Brush innerHood = Gradient("#984338", "#BD593E");
        Brush skin = Gradient("#FFE8D8", "#FFD2C4");
        Brush hair = Gradient("#FFF0C2", "#F3BE8B");
        Brush shine = Solid("#A0FFF4D2");
        Brush orangeEdge = Solid("#B94C36");

        dc.DrawGeometry(hood, Stroke(Ink, 4.2),
            Shape("M 216,97 C 198,84 202,56 222,50 C 240,43 255,59 255,78 Z M 393,76 C 389,54 414,42 432,52 C 449,62 446,86 429,97 Z"));
        dc.DrawGeometry(Gradient("#FFE4BC", "#FFB387"), null,
            Shape("M 219,84 C 209,76 213,62 223,61 C 232,59 242,66 244,75 Z M 405,73 C 410,62 422,59 429,65 C 434,70 432,79 425,84 Z"));
        dc.DrawGeometry(hood, Stroke(Ink, 4.5),
            Shape("M 211,221 C 196,177 198,129 218,95 C 242,55 289,47 321,47 C 370,45 413,60 433,101 C 447,131 446,180 432,221 C 421,226 408,224 394,217 L 246,217 Q 225,227 211,221 Z"));
        dc.DrawGeometry(null, Stroke(Solid("#A0FFD999"), 3.6),
            Shape("M 221,113 C 237,76 278,56 323,56 Q 377,53 407,81"));
        dc.DrawGeometry(innerHood, Stroke(orangeEdge, 2.6),
            Shape("M 224,205 C 213,159 222,124 248,103 C 265,89 293,83 323,84 C 355,84 384,93 402,114 C 422,139 425,176 414,204 Q 393,225 320,225 Q 257,225 224,205 Z"));

        dc.DrawGeometry(hair, Stroke(Ink, 3.1),
            Shape("M 227,159 C 230,116 256,90 319,91 C 364,90 399,104 411,149 C 413,170 415,187 408,209 L 381,207 L 253,208 L 230,214 Q 224,191 227,159 Z"));
        dc.DrawGeometry(skin, Stroke(Solid("#D28978"), 1.8),
            Shape("M 239,148 C 247,123 274,107 318,107 C 359,107 390,120 402,150 L 402,171 C 401,197 369,216 322,219 C 278,217 244,203 239,178 Z"));
        dc.DrawGeometry(hair, Stroke(Solid("#B77960"), 1.75),
            Shape("M 231,147 C 234,122 251,103 280,96 C 308,85 348,89 375,104 C 394,115 405,133 409,155 C 414,177 412,202 403,214 C 401,188 395,165 383,146 C 378,136 370,127 361,122 Q 365,137 363,150 C 353,140 346,129 336,121 C 331,137 319,151 311,158 Q 312,138 316,124 C 307,135 298,141 284,146 C 286,136 288,130 291,122 C 272,135 262,155 256,177 C 250,164 250,153 252,141 C 239,164 239,191 236,214 Q 224,192 231,147 Z"));
        dc.DrawGeometry(null, Stroke(shine, 2.2),
            Shape("M 244,134 Q 261,108 290,103 M 300,101 Q 325,95 346,102 M 368,109 Q 390,120 398,140"));
        dc.DrawGeometry(null, Stroke(Solid("#F3AA74"), 1.9), Shape("M 239,212 Q 247,225 261,228 M 405,207 Q 398,222 388,225"));
        dc.DrawGeometry(null, Stroke(orangeEdge, 1.7),
            Shape("M 311,68 Q 312,65 315,65 M 333,65 Q 336,65 337,68 M 319,70 Q 324,76 329,70"));
        Ellipse(dc, shine, 383, 76, 5.4, 4.1);
        Ellipse(dc, shine, 393, 83, 2.5, 2.1);
    }

    private static void DrawHoodedChibiFace(DrawingContext dc, double blink, double x, double y)
    {
        dc.DrawGeometry(null, Stroke(Solid("#B67B75"), 2.15),
            Shape("M 250,141 Q 259,135 268,138 M 366,137 Q 376,134 386,140"));

        Ellipse(dc, Solid("#BFF49199"), 251, 184, 13, 6);
        Ellipse(dc, Solid("#BFF49199"), 390, 184, 13, 6);
        dc.DrawGeometry(null, Stroke(Solid("#BBD66F76"), 1.25),
            Shape("M 246,182 L 244,186 M 252,182 L 250,186 M 391,182 L 389,186 M 397,182 L 395,186"));
        dc.DrawGeometry(null, Stroke(Solid("#CF887B"), 2.0), Shape("M 320,175 Q 322,173 324,175"));
        dc.DrawGeometry(Solid("#9E4E60"), Stroke(Solid("#7F3C4F"), 1.5),
            Shape("M 310,190 Q 315,187 319,189 Q 323,191 332,189 Q 332,197 324,198 Q 317,199 310,190 Z"));
        dc.DrawGeometry(Solid("#D98493"), null, Shape("M 317,195 Q 323,192 329,195 Q 324,200 317,195 Z"));

        DrawChibiEye(dc, 272, 157, 1, blink, x, y);
        DrawChibiEye(dc, 367, 157, -1, blink, x, y);
    }

    private static void DrawChibiEye(DrawingContext dc, double centerX, double centerY, double direction, double blink, double x, double y)
    {
        dc.PushTransform(new TranslateTransform(centerX, centerY));
        dc.PushTransform(new ScaleTransform(direction, 1));
        if (blink >= 0.88)
        {
            dc.DrawGeometry(null, Stroke(Ink, 3.45), Shape("M -23,-2 Q -8,9 16,2"));
        }
        else
        {
            dc.PushTransform(new ScaleTransform(1, Math.Max(0.14, 1 - blink)));
            Geometry eyeOpening = Shape("M -25,-4 C -17,-12 -1,-13 18,-7 C 16,5 11,13 0,14 C -13,14 -21,6 -25,-4 Z");
            dc.DrawGeometry(White, Stroke(Solid("#A85E63"), 1.1), eyeOpening);
            dc.PushClip(eyeOpening);
            double pupilX = -3 + x * direction;
            Ellipse(dc, Solid("#643B4C"), pupilX, 1 + y, 12.5, 13.6);
            Ellipse(dc, Ink, pupilX, -0.4 + y, 9.8, 12);
            Ellipse(dc, Solid("#A96268"), pupilX + 2, 8.7 + y, 6.6, 3);
            Ellipse(dc, White, pupilX - 5, -5 + y, 4.35, 3.9);
            Ellipse(dc, Solid("#FFDDCF"), pupilX + 4, 5 + y, 1.9, 1.8);
            dc.Pop();
            dc.DrawGeometry(null, Stroke(Ink, 3.9), Shape("M -27,-9 Q -20,-9 -19,-7 C -10,-11 3,-13 16,-7"));
            dc.DrawGeometry(null, Stroke(Ink, 1.9), Shape("M -19,-7 L -22,-12 M -13,9 Q -7,13 -1,13"));
            dc.Pop();
        }
        dc.Pop();
        dc.Pop();
    }
}

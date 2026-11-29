using System.Windows;
using System.Windows.Media;

namespace PandaDesk;

internal sealed partial class PandaScene
{
    private static CharacterArt CreateHoodedChibiArt()
    {
        DrawingGroup[] frames = LoadSpriteFrames("HoodedChibiTurns", new Rect(194, 48, 248, 176), 6);
        Brush skin = Solid("#FFE9E8");
        Brush outline = Solid("#BC8283");

        return new CharacterArt(dc => dc.DrawDrawing(frames[5]), null, skin, skin, skin, outline,
            DrawVideoChibiHand, armOutline: outline, mousePawAngle: 37,
            mouseShoulder: new Point(250, 211), keyboardShoulder: new Point(384, 211),
            spriteTurns: frames, armWidthScale: 0.58);
    }

    private static void DrawVideoChibiHand(DrawingContext dc)
    {
        dc.DrawGeometry(Solid("#FFE9E8"), Stroke(Solid("#BC8283"), 1.35), Shape(
            "M -4,-12 L 4,-12 Q 4,-7 6,-4 Q 9,-3 11,-1 Q 12,1 10,2 L 6,1 L 7,5 Q 7,8 4,7 L 2,3 L 2,7 Q 1,9 -1,7 L -2,3 L -3,6 Q -5,7 -6,5 L -6,1 Q -8,4 -9,2 Q -10,0 -8,-3 L -5,-6 Z"));
    }
}

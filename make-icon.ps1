$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class PandaIcon
{
    public static void Write(string output)
    {
        int[] sizes = { 16, 32, 48, 64 };
        byte[][] images = new byte[sizes.Length][];
        for (int i = 0; i < sizes.Length; i++)
        {
            using (var bitmap = new Bitmap(sizes[i], sizes[i], PixelFormat.Format32bppArgb))
            using (var graphics = Graphics.FromImage(bitmap))
            using (var buffer = new MemoryStream())
            using (var ink = new SolidBrush(ColorTranslator.FromHtml("#302439")))
            using (var ginger = new SolidBrush(ColorTranslator.FromHtml("#F29964")))
            using (var cream = new SolidBrush(ColorTranslator.FromHtml("#FFE9C5")))
            using (var mint = new SolidBrush(ColorTranslator.FromHtml("#79E1C9")))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.ScaleTransform(sizes[i] / 64f, sizes[i] / 64f);
                graphics.FillEllipse(ink, 5, 3, 22, 25);
                graphics.FillEllipse(ink, 37, 3, 22, 25);
                graphics.FillEllipse(ginger, 8, 6, 16, 19);
                graphics.FillEllipse(ginger, 40, 6, 16, 19);
                graphics.FillEllipse(cream, 12, 10, 11, 13);
                graphics.FillEllipse(cream, 41, 10, 11, 13);
                graphics.FillEllipse(ink, 2, 12, 60, 46);
                graphics.FillEllipse(ginger, 5, 14.5f, 54, 40);
                graphics.FillEllipse(cream, 9, 33, 46, 21);
                graphics.FillEllipse(cream, 15, 21, 13, 8);
                graphics.FillEllipse(cream, 36, 21, 13, 8);
                graphics.FillEllipse(ink, 16, 28, 11, 14);
                graphics.FillEllipse(ink, 37, 28, 11, 14);
                graphics.FillEllipse(Brushes.White, 18, 30, 4, 4);
                graphics.FillEllipse(Brushes.White, 39, 30, 4, 4);
                graphics.FillEllipse(ink, 28, 39, 8, 5);
                graphics.FillEllipse(ink, 16, 50, 32, 13);
                graphics.FillEllipse(mint, 19, 52, 26, 8);
                bitmap.Save(buffer, ImageFormat.Png);
                images[i] = buffer.ToArray();
            }
        }

        using (var file = new BinaryWriter(File.Create(output)))
        {
            file.Write((ushort)0);
            file.Write((ushort)1);
            file.Write((ushort)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                file.Write((byte)sizes[i]);
                file.Write((byte)sizes[i]);
                file.Write((ushort)0);
                file.Write((ushort)1);
                file.Write((ushort)32);
                file.Write(images[i].Length);
                file.Write(offset);
                offset += images[i].Length;
            }
            foreach (byte[] image in images)
                file.Write(image);
        }
    }
}
'@
[PandaIcon]::Write((Join-Path $PSScriptRoot 'panda.ico'))

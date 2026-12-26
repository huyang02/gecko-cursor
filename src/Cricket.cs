using System.Drawing;
using System.Drawing.Drawing2D;

namespace Mochi {
    internal static class Cricket {
        // The eye is the hotspot. Keep the entire silhouette inside a 32px cursor.
        public static void Draw(Graphics g,float x,float y,float scale) {
            var state=g.Save();
            g.TranslateTransform(x,y);
            g.ScaleTransform(scale,scale);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            Color ink=Color.FromArgb(54,46,35);
            using(var legs=new GraphicsPath())
            using(var halo=new Pen(Color.White,3.4f))
            using(var line=new Pen(ink,1.45f))
            using(var eye=new SolidBrush(ink))
            using(var leaf=new SolidBrush(Color.FromArgb(163,207,90)))
            using(var head=new SolidBrush(Color.FromArgb(216,234,122)))
            using(var wing=new SolidBrush(Color.FromArgb(99,156,76))) {
                halo.LineJoin=line.LineJoin=LineJoin.Round;
                halo.StartCap=halo.EndCap=line.StartCap=line.EndCap=LineCap.Round;
                legs.AddBezier(-2,-2,-4,-8,-9,-8,-12,-7);
                legs.StartFigure();
                legs.AddBezier(0,-3,-1,-8,-4,-11,-7,-12);
                legs.StartFigure();
                legs.AddLines(new[]{new Point(1,3),new Point(-2,7),new Point(-5,7)});
                legs.StartFigure();
                legs.AddLines(new[]{new Point(4,3),new Point(4,7),new Point(2,7)});
                legs.StartFigure();
                legs.AddLines(new[]{new Point(6,2),new Point(9,-5),new Point(12,7),new Point(9,7)});
                g.DrawPath(halo,legs);
                g.DrawEllipse(halo,1,-2,11,6);
                g.DrawEllipse(halo,-4,-4,9,9);
                g.DrawPath(line,legs);
                g.FillEllipse(wing,1,-2,11,6);
                g.DrawEllipse(line,1,-2,11,6);
                g.DrawLine(line,5,2,9,-5);
                g.DrawLine(line,6,3,9,-5);
                using(var thigh=new Pen(leaf,1.45f)) g.DrawLine(thigh,5.5f,2,9,-4.6f);
                g.FillEllipse(head,-4,-4,9,9);
                g.DrawEllipse(line,-4,-4,9,9);
                g.FillEllipse(Brushes.Salmon,1,1,2.7f,1.9f);
                g.FillEllipse(eye,-1.8f,-1.8f,3.6f,3.6f);
                g.FillEllipse(Brushes.White,-1.3f,-1.3f,1.4f,1.4f);
            }
            g.Restore(state);
        }
    }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace Mochi {
    static class Preview {
        static void Main(string[] args) {
            Directory.CreateDirectory(".build");
            IconFile();
            Portraits();
            BellyPreview();
            SizePreview();
            using(var b=new Bitmap(1152,508))
            using(var g=Graphics.FromImage(b)) {
                g.Clear(Color.FromArgb(255,246,232));
                using(var dark=new SolidBrush(Color.FromArgb(49,54,68))) g.FillRectangle(dark,0,254,1152,254);
                var m=new Motion();
                for(int i=0;i<6;i++) {
                    m.Angle=new[]{0,.86f,.61f,-.79f,1.22f,.53f}[i];
                    var p=m.Pose;
                    p.Phase=.62f;p.Time=1;p.Lick=p.Love=i==3?.9f:0;
                    p.Curl=i==4?.16f:1;p.Sleep=i==2?1:0;
                    p.Look=-.35f*m.Angle*p.Curl;
                    p.Stretch=i==4?1:0;
                    p.Tuck=i==5?.97f:0;
                    p.Roll=i==5?2.58f:0;
                    p.Blink=i==5?1:0;
                    p.Jump=29*p.Stretch+15*p.Tuck;
                    float x=192+384*(i%3),y=178+254*(i/3);
                    if(i==4)x+=42;
                    m.Draw(g,x,y,2,0,true);
                    if(i==4) Cricket.Draw(g,x+115,y-1,2);
                }
                m.Dispose();
                b.Save("poses3D.png");
            }
            if(args.Length>0) {Animate(); CircleAnimation();}
        }
        // Two angles for checking the outline of the crown and snout.
        static void Portraits() {
            using(var b=new Bitmap(1160,492))
            using(var g=Graphics.FromImage(b)) {
                g.Clear(Color.FromArgb(49,54,68));
                var m=new Motion();
                var p=m.Pose;
                m.Angle=-.14f;
                p.Crouch=.97f;p.Time=.9f;p.Curl=.045f;p.Bend=.55f;
                m.Draw(g,279,333,5.35f,0,true);
                m.Angle=.85f;
                p.Crouch=0;p.Time=2.75f;p.Curl=1;p.Look=-.88f;p.Bend=0;
                m.Draw(g,820,330,5.4f,0,true);
                m.Dispose();
                b.Save("head3D.png");
            }
        }
        static void SizePreview() {
            using(var b=new Bitmap(720,290))
            using(var g=Graphics.FromImage(b))
            using(var label=new Font("Microsoft YaHei UI",14,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var format=new StringFormat{Alignment=StringAlignment.Center}) {
                g.Clear(Color.FromArgb(49,54,68));
                using(var cream=new SolidBrush(Color.FromArgb(255,246,232))) g.FillRectangle(cream,0,0,720,130);
                for(int i=0;i<PetSizes.Scales.Length;i++) {
                    float scale=PetSizes.Scales[i], x=90+180*i;
                    string text=PetSizes.Labels[i]+(scale==PetSizes.Standard?"（默认）":"");
                    g.DrawString(text,label,Brushes.SaddleBrown,x,12,format);
                    var m=new Motion();
                    var p=m.Pose;
                    p.Curl=1;p.Time=1.6f;p.Look=-.32f;m.Angle=.91f;
                    m.Draw(g,x+49*scale,87+31*scale,scale,0);
                    p.Belly=p.Dizzy=1;p.Roll=(float)Math.PI;p.Orbit=1.25f;
                    p.Curl=p.Look=0;
                    m.Draw(g,x+5*scale,210+14*scale,scale,0);
                    m.Dispose();
                }
                b.Save("sizes3D.png");
            }
        }
        static void BellyPreview() {
            using(var b=new Bitmap(480,600))
            using(var g=Graphics.FromImage(b)) {
                g.Clear(Color.FromArgb(49,54,68));
                var m=new Motion();
                var p=m.Pose;
                p.Time=1.6f;p.Belly=1;p.Roll=(float)Math.PI;
                p.Dizzy=1;p.Orbit=1.25f;
                m.Draw(g,267,366,3.44f,0,true);
                m.Dispose();
                b.Save("belly3D.png");
            }
        }
        static void IconFile() {
            using(var file=new BinaryWriter(File.Create(".build/mochi.ico"))) {
                file.Write((short)0); file.Write((short)1); file.Write((short)1);
                using(var b=new Bitmap(128,128))
                using(var g=Graphics.FromImage(b))
                using(var ms=new MemoryStream()) {
                    using(var clay=new Clay(2.02f)) {
                        new Gecko(clay,new Pose{Curl=1},0).Model(true);
                        clay.Present(g,64,64);
                    }
                    b.Save(ms,ImageFormat.Png);
                    file.Write((byte)128); file.Write((byte)128); file.Write((short)0);
                    file.Write((short)1); file.Write((short)32);
                    file.Write((int)ms.Length); file.Write(22); file.Write(ms.ToArray());
                }
            }
        }
        static void CircleAnimation() {
            var motion=new Motion();
            var screen=new Rectangle(0,0,600,390);
            for(int i=-60;i<150;i++) {
                double t=Math.Max(0,Math.Min(1,(i-18)/32.0));
                double a=.48+Math.PI*2*t;
                var pt=new Point(293+(int)Math.Round(94*Math.Cos(a)),193+(int)Math.Round(86*Math.Sin(a)));
                motion.Update(pt,new MouseActions{Held=false},.04f,screen,1.52f);
                if(i<0) continue;
                if(i==75&&(motion.Pose.Belly<.99f||motion.Pose.Dizzy<.99f)) throw new Exception("Circle not recognized");
                if(i==106&&(motion.Pose.Dizzy!=0||motion.Pose.Belly<.99f)) throw new Exception("Dizzy recovery");
                if(i==145&&motion.Acting) throw new Exception("Circle recovery");
                using(var b=new Bitmap(600,390))
                using(var g=Graphics.FromImage(b)) {
                    g.Clear(Color.FromArgb(49,54,68));
                    motion.Draw(g,motion.X,motion.Y,1.52f,5);
                    Cricket.Draw(g,pt.X,pt.Y,1.45f);
                    b.Save(".build/c"+i+".png",ImageFormat.Png);
                }
            }
            motion.Dispose();
        }
        static void Animate() {
            var motion=new Motion();
            var rect=new Rectangle(-500,-500,1600,1400);
            for(int i=-200;i<200;i++) {
                double t=(200+i)%200/25.0;
                double a=Math.Min(1,Math.Max(0,(t-.4)/4.4))*Math.PI*2;
                var pt=new Point(296+(int)Math.Round(132*Math.Sin(a)),255-(int)Math.Round(52*(1-Math.Cos(a))));
                var actions=new MouseActions {
                    Left=i==160, Right=i==116, Wheel=i==70?1:i==183?-1:0
                };
                motion.Update(pt,actions,.04f,rect,1.24f);
                if(i<0) continue;
                using(var b=new Bitmap(600,390))
                using(var g=Graphics.FromImage(b)) {
                    g.Clear(Color.FromArgb(252,244,234));
                    for(int x=12;x<600;x+=24) for(int y=12;y<390;y+=24)
                        g.FillEllipse(Brushes.AntiqueWhite,x,y,3,3);
                    motion.Draw(g,motion.X,motion.Y,1.24f,5);
                    Cricket.Draw(g,pt.X,pt.Y,1.3f);
                    b.Save(".build/f"+i+".png",ImageFormat.Png);
                }
            }
            motion.Dispose();
        }
    }
}

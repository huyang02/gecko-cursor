using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Mochi {
    internal class Pose {
        public float Time,Phase,Run,Bend,Curl,Sleep,Lick,Love,Press,Look,Blink,Jump,Roll,Tuck,Stretch,Crouch,Thrust,Dive,Impact,Belly,Dizzy,Orbit;
    }
    internal sealed class Gecko {
        readonly Clay clay;
        readonly Pose p;
        readonly V f,l,up,pivot;
        static readonly V vertical=new V(0,-.90752f,.42f);
        readonly float angle;
        V face,heading,side,top;
        const int Milk=Clay.Milk,Peach=Clay.Peach,Honey=Clay.Honey;
        static float S(float a){return (float)Math.Sin(a);}
        static float C(float a){return (float)Math.Cos(a);}
        static V Forward(float a){return new V(S(a),.42f*C(a),.90752f*C(a));}
        static V Side(float a){return new V(C(a),-.42f*S(a),-.90752f*S(a));}
        V Body(float a,float b,float c){return pivot+Offset(a,b,c);}
        V Offset(float a,float b,float c){return l*a+f*b+up*c;}
        V Head(float a,float b,float c){return face+side*a+heading*b+top*c;}
        public Gecko(Clay target,Pose pose,float yaw) {
            clay=target;p=pose;
            // As the animal rolls onto its back, raise its chest toward the
            // viewer and turn the long axis upright in the camera frame.
            yaw+=(float)Math.IEEERemainder(Math.PI-yaw,2*Math.PI)*p.Belly;
            angle=yaw;
            float lift=.93f*p.Belly;
            V forward=Forward(yaw),normal=vertical*C(lift)-forward*S(lift);
            f=forward*C(lift)+vertical*S(lift);
            V right=Side(yaw);
            l=right*C(p.Roll)+normal*S(p.Roll);
            up=normal*C(p.Roll)-right*S(p.Roll);
            // Roll around the spine while the shadow stays on the floor.
            pivot=vertical*(21+p.Jump)-up*21;
        }
        V Relax(V point,V resting) {return point+(resting-point)*p.Belly;}
        void Tail(float wiggle) {
            V a=Body(wiggle,-28,17);
            float r=8.3f,back=-28,off=wiggle,arch=0;
            // Keep the curled tail visible when the gecko turns either way.
            float c=C(angle);
            float curlTilt=.88f*c*c*c*c-.27f*S(2*angle);
            for(int i=1;i<=23;i++) {
                float t=i/23f;
                float theta=p.Curl*(.14f*S(5*t)-.26f*C(angle)*C(angle))+p.Bend*1.35f*t+
                    .50f*S(4*t-p.Phase)*p.Run+.08f*S(3*p.Time+t*6);
                float turn=p.Curl*Math.Max(0,t-.27f)*6.58f;
                arch+=3.69f*S(turn)*C(curlTilt);
                off+=3.69f*(S(theta)*C(turn)-C(theta)*S(turn)*S(curlTilt));
                back-=3.69f*(C(theta)*C(turn)+S(theta)*S(turn)*S(curlTilt));
                float z=6+11*(1-t)*(1-t)+arch+
                    4*p.Run*t*(1+S(5*t-p.Phase))+p.Tuck*11*t-p.Stretch*12*t;
                V b=Body(off,back,z);
                if(p.Belly>0) {
                    float sway=7*S(p.Time*3.5f-3*t);
                    b=Relax(b,Body((-51+sway)*t*t,-28-71*t+22*t*t*t,17-3*t));
                }
                float radius=8.3f-6.6f*t;
                int color=i<=4?Honey:i%7<2?0xF6C9A7:Milk;
                clay.Bone(a,b,r,radius,color,.6f);
                if(i%3==0)clay.Ground(b,17-t*5,.25f*(1-p.Curl*t)*(1-p.Tuck)*(1-p.Belly));
                a=b;r=radius;
            }
        }
        float air {get{return Math.Min(1,p.Jump/20);}}
        void Paw(int sign,bool hind,float wiggle) {
            float phase=p.Phase+((sign==1)^hind?3.141593f:0);
            float step=C(phase)*p.Run,lift=Math.Max(0,S(phase))*p.Run;
            float x=(hind?wiggle:0)+sign*((hind?25:24)+lift*3-p.Sleep*3-8*p.Tuck+3*p.Stretch);
            float y=(hind?-32:26)+step*13+(hind?-15:19)*p.Stretch;
            float z=3.6f+lift*10+10*p.Tuck+5*p.Stretch;
            V root=Body((hind?wiggle:0)+sign*11,hind?-25:12,17-p.Sleep*4-5*p.Crouch);
            V joint=Body(x+sign*(hind?2.25f:2.3f),y+(hind?14:-15)-step*4,(hind?13:8)+lift*7+6*p.Tuck-p.Sleep*4-4*p.Crouch);
            V palm=Body(x,y,z);
            float kick=S(p.Time*6.8f+sign*1.57f);
            if(p.Belly>0) {
                // Elbows open outward, wrists fold in toward the chest.
                root=Relax(root,Body(sign*9.6f,hind?-25:11,16));
                joint=Relax(joint,Body(sign*(hind?21:18.5f),hind?-25+4*kick:6,8));
                palm=Relax(palm,hind?Body(sign*(19+3*kick),-38+3*kick,4-3*kick)
                    :Body(sign*(12.5f+1.5f*kick),9+3*kick+3*sign,-1));
            }
            clay.Ground(palm,17,.65f*(1-.68f*lift)*(1-.95f*air)*(1-p.Belly));
            clay.Bone(root,joint,hind?8.2f:6.5f,5.7f,Honey,2);
            clay.Bone(joint,palm,5.7f,4.1f,Peach,1.8f);
            for(int j=-2;j<=2;j++) {
                float angle=sign*(hind?1.07f:.41f)+j*.58f;
                float reach=11.7f-Math.Abs(j)*1.4f;
                V pad=palm+Offset(S(angle)*reach,C(angle)*reach,-1.3f+lift*1.7f);
                if(p.Belly>0) {
                    float fan=(hind?1.93f:-2.55f)*sign+j*.49f;
                    float length=reach*(hind?.97f:.79f);
                    pad=Relax(pad,palm+Offset(S(fan)*length,C(fan)*length,-1.5f-1.2f*kick));
                }
                V knuckle=palm+(pad-palm)*.6f;
                clay.Bone(palm,knuckle,2.04f,1.15f,0xFFD1A5,.65f);
                clay.Bone(knuckle,pad,1.1f,1.84f,Milk,.4f);
            }
        }
        void Eyes(int sign) {
            // Eyelash fringe over the eye, flaring into a low triangular crest.
            V last=Head(sign*12.9f,10,8.6f);
            for(int i=0;i<=13;i++) {
                float t=i/13f;
                float x=13.35f+9.65f*t+1.7f*S(t*3.14159f);
                float y=12.1f-22.2f*t;
                float z=12.7f-5.1f*Math.Min(1,t*1.8f);
                V ridge=Head(sign*x,y,z);
                V basePoint=Head(sign*(x-4.8f),y-2.3f,z-4.35f);
                clay.Bone(basePoint,ridge,2.45f,1.28f,Peach,1.8f);
                clay.Bone(last,ridge,1.14f,1.14f,0xFFDBA9,1.35f);
                float length=1.8f+4.4f*t*t*t+(i%2==0?1.6f:0);
                V tip=ridge+HeadOffset(sign*length,2.5f-3.9f*t,2.45f-2.05f*t);
                clay.Bone(ridge,tip,1.25f,.28f,0xFFDAA5,.55f);
                last=ridge;
            }
            V front=heading*.75f+side*(.66144f*sign);
            clay.L=side*.75f-heading*(.66144f*sign);
            clay.F=front*.976f+top*.218f;clay.U=top*.976f-front*.218f;
            V eye=Head(15.95f*sign,10.65f,5.7f);
            clay.Egg(eye-clay.F*1.3f,8.55f,5.2f,8.35f,Peach,1.75f);
            clay.Gaze=-.16f*sign;
            clay.Egg(eye,7.65f,4.55f,7.25f,Clay.Eye);
        }
        V HeadOffset(float x,float y,float z){return side*x+heading*y+top*z;}
        public void Model(bool icon=false) {
            clay.Clear();
            clay.Dizzy=p.Dizzy;clay.Orbit=p.Orbit;
            clay.Run=p.Run;clay.Sleep=Math.Max(p.Sleep,p.Blink);
            float breath=S(p.Time*3.2f),bob=p.Run*(1-C(2*p.Phase))*2.7f;
            float wiggle=p.Run*S(p.Phase)*4+p.Bend*5;
            if(!icon) {
                Tail(wiggle);
                clay.Ground(Body(0,-10,0),44,(.48f-.26f*air)*(1-p.Belly));
                clay.Ground(Body(0,22,0),34,(.34f-.21f*air)*(1-p.Belly));
                foreach(int s in new[]{-1,1}) {Paw(s,true,wiggle);Paw(s,false,wiggle);}
                clay.L=l;clay.F=f;clay.U=up;
                float spine=17.8f+bob*.45f+breath*.65f-5*p.Crouch-3*p.Sleep;
                clay.Egg(Body(wiggle*.45f,-8,spine),
                    17.7f+p.Belly*(-1.2f+.32f*breath),34,15.9f+p.Belly*(-1.65f+.35f*breath),Clay.Back,3);
                // Low, paired serrations continue from the crest across the shoulders.
                for(int s=-1;s<=1;s+=2) {
                    V last=Body(wiggle*.45f+s*9,10,spine+9);
                    for(int j=0;j<16;j++) {
                        float along=17-2.95f*j;
                        float section=(float)Math.Sqrt(1-along*along/(34*34));
                        V root=Body(wiggle*.45f+s*10.8f*section,-8+along,spine+12.25f*section);
                        clay.Bone(last,root,.84f,.84f,0xFFCA96,1.45f);
                        clay.Bone(root,root+Offset(s*.95f,-.9f,1.88f-.06f*j),1,.3f,0xFFDAA9,.55f);
                        last=root;
                    }
                }
                clay.Bone(Body(0,8,20-5*p.Crouch-3*p.Sleep),
                    Body(0,27,24+8*p.Curl-7*p.Crouch-13*p.Sleep-13*p.Belly),12.3f,11.5f,Peach,3);
            }
            float pitch=-.045f+.488f*p.Curl+.035f*breath-.22f*p.Press-.15f*p.Sleep-.11f*p.Stretch-.18f*p.Crouch-(.20f+.28f*p.Curl)*p.Lick;
            float roll=.12f*p.Bend+.07f*p.Run*S(p.Phase)+.10f*p.Curl*S(p.Time*1.75f);
            pitch+=(-1.78f+.055f*breath-pitch)*p.Belly;
            roll+=p.Belly*(-.085f+.115f*S(p.Time*3));
            roll+=p.Dizzy*.19f*S(p.Orbit);
            pitch+=p.Dizzy*.08f*C(p.Orbit);
            V front=f*C(p.Look)+l*S(p.Look),right=l*C(p.Look)-f*S(p.Look);
            heading=front*C(pitch)+up*S(pitch);
            V normal=up*C(pitch)-front*S(pitch);
            side=right*C(roll)+normal*S(roll);top=normal*C(roll)-right*S(roll);
            face=icon?new V(0,0,0):Body(0,32+3*p.Press+5*p.Stretch,26+11*p.Curl+bob+breath*1.2f-8*p.Crouch-3*p.Stretch-5*p.Press-21*p.Sleep-3*p.Lick);
            if(p.Belly>0) face=Relax(face,Body(1.4f*S(p.Time*2)+2.2f*p.Dizzy*S(p.Orbit),32+breath*.7f,5));
            clay.L=side;clay.F=heading;clay.U=top;
            clay.Skull(face);
            Eyes(-1);Eyes(1);
            if(p.Lick>.005f) {
                V a=Head(0,28,-5.8f);
                V b=Head(0,28+7*p.Lick,-5.8f-11*p.Lick);
                clay.Bone(a,b,2.8f,3.55f,0xFF7290);
            }
        }
        void Accents(Graphics g,float x,float y,float scale) {
            var state=g.Save();
            g.TranslateTransform(x,y);
            g.ScaleTransform(scale,scale);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            if(p.Tuck>.18f) {
                V center=Body(0,0,21);
                g.TranslateTransform(center.x,center.y);
                g.RotateTransform(p.Roll*57.29578f);
                using(var border=new Pen(Color.FromArgb(205,168,98,68),3.7f*p.Tuck))
                using(var cream=new Pen(Color.Cornsilk,1.9f*p.Tuck)) {
                    border.StartCap=border.EndCap=cream.StartCap=cream.EndCap=LineCap.Round;
                    foreach(var pen in new[]{border,cream}) {
                        g.DrawArc(pen,-50,-50,100,100,-55,65*p.Tuck);
                        g.DrawArc(pen,-56,-56,112,112,-43,26*p.Tuck);
                        g.DrawArc(pen,-49,-49,98,98,125,48*p.Tuck);
                    }
                }
            } else {
                V at=Body(0,35,1);
                // Two little bursts just outside the front paws.
                using(var outline=new Pen(Color.Sienna,1.3f))
                using(var gold=new SolidBrush(Color.FromArgb(255,213,111))) {
                    foreach(int s in new[]{-1,1}) {
                        float u=at.x+s*(27+7*p.Impact),v=at.y-6*p.Impact;
                        float r=(s<0?6:8)*p.Impact,d=r*.31f;
                        var star=new[]{new PointF(u,v-r),new PointF(u+d,v-d),new PointF(u+r*.76f,v),
                            new PointF(u+d,v+d),new PointF(u,v+r),new PointF(u-d,v+d),
                            new PointF(u-r*.76f,v),new PointF(u-d,v-d)};
                        g.FillPolygon(gold,star);g.DrawPolygon(outline,star);
                    }
                }
            }
            g.Restore(state);
        }
        void DizzyStars(Graphics g,float x,float y,float scale) {
            var state=g.Save();
            g.TranslateTransform(x+face.x*scale,y+(face.y-26)*scale);
            g.ScaleTransform(scale,scale);
            g.RotateTransform(6*S(p.Orbit));
            g.SmoothingMode=SmoothingMode.AntiAlias;
            float opacity=p.Dizzy;
            float radius=22+4*opacity;
            float stroke=Math.Max(1.25f,.9f/scale);
            using(var trail=new Pen(Color.FromArgb((int)(210*opacity),255,230,147),stroke))
            using(var rim=new Pen(Color.FromArgb((int)(225*opacity),119,67,44),stroke+1.3f))
            using(var border=new Pen(Color.FromArgb((int)(255*opacity),111,58,43),stroke))
            using(var gold=new SolidBrush(Color.FromArgb((int)(255*opacity),255,209,73)))
            using(var light=new SolidBrush(Color.FromArgb((int)(255*opacity),255,248,191))) {
                trail.StartCap=trail.EndCap=rim.StartCap=rim.EndCap=LineCap.Round;
                border.LineJoin=LineJoin.Round;
                var points=new PointF[10];
                for(int i=0;i<3;i++) {
                    float a=p.Orbit+i*2.094395f;
                    float start=a*57.29578f,arc=p.Roll<0?60:-60;
                    g.DrawArc(rim,-radius,-5,radius*2,10,start,arc);
                    g.DrawArc(trail,-radius,-5,radius*2,10,start,arc);
                }
                for(int i=0;i<3;i++) {
                    float a=p.Orbit+i*2.094395f;
                    float cx=radius*C(a),cy=5*S(a);
                    float r=Math.Max(6.2f,3.4f/scale)*(.92f+.16f*S(a))*opacity;
                    for(int j=0;j<10;j++) {
                        float theta=j*.62831853f-1.57f+.35f*C(a);
                        float d=j%2==0?r:r*.52f;
                        points[j]=new PointF(cx+C(theta)*d,cy+S(theta)*d);
                    }
                    g.FillPolygon(i==1?light:gold,points);
                    g.DrawPolygon(border,points);
                    g.FillEllipse(light,cx-r*.31f,cy-r*.34f,r*.39f,r*.39f);
                }
            }
            g.Restore(state);
        }
        public void Effect(Graphics g,float x,float y,float scale) {
            if(p.Dizzy>.03f) DizzyStars(g,x,y,scale);
            if(p.Impact>.1f||p.Tuck>.18f) Accents(g,x,y,scale);
            if(p.Love<=0&&p.Sleep<.1f)return;
            var st=g.Save();
            g.TranslateTransform(x+face.x*scale,y+face.y*scale);
            g.ScaleTransform(scale,scale);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var pen=new Pen(Color.FromArgb(91,48,52),2.1f)) {
                if(p.Love>0) {
                    g.TranslateTransform(28,-29-17*(1-p.Love));
                    float k=Math.Min(1,p.Love*5);g.ScaleTransform(k,k);
                    using(var path=new GraphicsPath()) {
                        path.AddBezier(0,8,-20,-3,-7,-15,0,-7);
                        path.AddBezier(0,-7,7,-15,20,-3,0,8);
                        g.FillPath(Brushes.LightCoral,path);g.DrawPath(pen,path);
                        g.FillEllipse(Brushes.White,-6,-6,3,3);
                    }
                } else {
                    g.TranslateTransform(27,-30+S(p.Time*3)*2);g.ScaleTransform(p.Sleep,p.Sleep);
                    for(int i=0;i<2;i++) {
                        var v=new[]{new Point(-4,-4),new Point(4,-4),new Point(-4,4),new Point(4,4)};
                        pen.Width=5;g.DrawLines(pen,v);
                        using(var light=new Pen(Color.Bisque,2))g.DrawLines(light,v);
                        g.TranslateTransform(12,-14);g.ScaleTransform(1.3f,1.3f);
                    }
                }
            }
            g.Restore(st);
        }
    }
}

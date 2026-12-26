using System;
using System.Drawing;
using System.Collections.Generic;

namespace Mochi {
    internal static class PetSizes {
        public const float Standard=.55f;
        public static readonly float[] Scales={.37f,Standard,.70f,.87f};
        public static readonly string[] Labels={"迷你","标准","大号","特大"};
    }

    // Button presses and scroll direction accumulated between animation frames.
    internal struct MouseActions {
        public bool Left,Right,Held;
        public int Wheel;
    }
    // A short rolling window lets the pointer approach the pet before drawing
    // the loop. Use screen coordinates because the pet itself follows the mouse.
    internal sealed class CircleGesture {
        struct Sample {
            public Point Point;
            public double Time;
        }
        readonly List<Sample> path=new List<Sample>(160);
        double clock;
        public void Reset() {path.Clear();}
        public int Track(Point mouse,float dt,float scale,out PointF center) {
            center=PointF.Empty;
            clock+=dt;
            if(path.Count>0) {
                var last=path[path.Count-1];
                if(clock-last.Time>.34) Reset();
                else if(Math.Abs(mouse.X-last.Point.X)+Math.Abs(mouse.Y-last.Point.Y)<3*scale) return 0;
            }
            while(path.Count>0&&clock-path[0].Time>2.4) path.RemoveAt(0);
            path.Add(new Sample{Point=mouse,Time=clock});
            int left=mouse.X,right=mouse.X,top=mouse.Y,bottom=mouse.Y;
            for(int i=path.Count-2;i>=0;i--) {
                var v=path[i].Point;
                left=Math.Min(left,v.X);right=Math.Max(right,v.X);
                top=Math.Min(top,v.Y);bottom=Math.Max(bottom,v.Y);
                if(path.Count-i<9||clock-path[i].Time<.15) continue;
                float w=right-left,h=bottom-top;
                if(Math.Max(w,h)>560*scale) break;
                if(Math.Min(w,h)<34*scale||Math.Min(w,h)<.47f*Math.Max(w,h)) continue;
                float cx=left+w*.5f,cy=top+h*.5f;
                float dx=(v.X-mouse.X)/w,dy=(v.Y-mouse.Y)/h;
                if(dx*dx+dy*dy>.12f) continue;
                // Normalize ellipses. A full sweep needs a consistent direction
                // and a clear center, ruling out shakes and figure eights.
                double sweep=0,total=0;
                double x=(v.X-cx)/w,y=(v.Y-cy)/h;
                bool valid=true;
                for(int j=i+1;j<path.Count;j++) {
                    var q=path[j].Point;
                    double u=(q.X-cx)/w,t=(q.Y-cy)/h;
                    double r2=u*u+t*t;
                    if(r2<.065||r2>.44) {valid=false;break;}
                    double turn=Math.Atan2(x*t-y*u,x*u+y*t);
                    if(Math.Abs(turn)>1.38) {valid=false;break;}
                    sweep+=turn;total+=Math.Abs(turn);
                    x=u;y=t;
                }
                if(valid&&Math.Abs(sweep)>5.56&&total-Math.Abs(sweep)<1.15) {
                    center=new PointF(cx,cy);
                    Reset();
                    return Math.Sign(sweep);
                }
            }
            return 0;
        }
    }
    internal sealed class Motion {
        public readonly Pose Pose=new Pose();
        public float X,Y,Angle=-0.6f;
        float still,idle,sinceClick=5,sincePounce=5,rollTime=1;
        int spin,nextSpin;
        bool queuedPounce;
        const float RollDuration=.56f, PounceDuration=.66f;
        readonly CircleGesture circle=new CircleGesture();
        PointF circleCenter;
        int bellyDirection;
        float bellyTime;
        MouseActions afterBelly;
        const float TurnOver=.46f,RestUntil=2.58f;
        public bool Acting {get{return bellyDirection!=0||spin!=0||sincePounce<PounceDuration||sinceClick<.58f;}}
        Point last;
        float leadX,leadY,above,side=-1;
        bool started;
        static float Approach(float x,float target,float rate,float dt) {
            return target+(x-target)*(float)Math.Exp(-rate*dt);
        }
        static float Limit(float n) {return Math.Max(0,Math.Min(1,n));}
        static float Arc(float radians) {
            return (float)Math.IEEERemainder(radians,Math.PI*2);
        }
        static float Ease(float t) {
            t=Limit(t);
            return t*t*(3-2*t);
        }
        static float Pulse(float t) {
            return t<=0||t>=1?0:(float)Math.Sin(Math.PI*t);
        }
        void Act(MouseActions input,float dt) {
            sinceClick+=dt;
            sincePounce+=dt;
            rollTime+=dt;
            if(input.Left) sinceClick=0;
            if(input.Right) queuedPounce=true;
            // At most one follow-up turn. A wheel burst must never build a backlog.
            if(input.Wheel!=0 && (spin==0||rollTime>RollDuration*.52f))
                nextSpin=Math.Sign(input.Wheel);
            if(rollTime>=RollDuration) spin=0;
            if(spin==0&&sincePounce>=PounceDuration) {
                if(queuedPounce) {
                    sincePounce=0;
                    queuedPounce=false;
                    nextSpin=0;
                } else if(nextSpin!=0) {
                    spin=nextSpin;
                    nextSpin=0;
                    rollTime=0;
                }
            }
            var p=Pose;
            float t=rollTime/RollDuration;
            p.Roll=spin*6.2831853f*Ease(t);
            p.Tuck=Pulse(t);
            float launch=(sincePounce-.13f)/.33f;
            float land=(sincePounce-.46f)/.20f;
            p.Stretch=Pulse(launch);
            p.Crouch=Pulse(sincePounce/.18f)+Pulse(land);
            p.Thrust=-24*Ease(sincePounce/.13f)+27*Ease(launch)-3*Ease(land);
            p.Dive=Ease((launch-.48f)/.62f)*(1-Ease(land));
            p.Impact=Pulse(land);
            p.Jump=15*p.Tuck+29*p.Stretch+5*Pulse(land*1.6f-.6f);
            if(spin==0&&sincePounce>=PounceDuration)
                p.Jump+=7*Pulse((sinceClick-.1f)/.26f);
            p.Love=Limit(1-sinceClick/.58f);
            p.Lick=Pulse(sinceClick/.29f);
            p.Press=Approach(p.Press,sinceClick<.10f?1:0,26,dt);
        }
        void Gesture(Point mouse,ref MouseActions input,float dt,Rectangle screen,float scale) {
            bool pressed=input.Left||input.Right||input.Wheel!=0;
            if(Acting||pressed||input.Held||dt>.25f) circle.Reset();
            else {
                bellyDirection=circle.Track(mouse,dt,scale,out circleCenter);
                if(bellyDirection!=0) {
                    bellyTime=0;
                    Pose.Orbit=0;
                    circleCenter.X=Math.Max(screen.Left+60*scale,Math.Min(screen.Right-60*scale,circleCenter.X));
                    circleCenter.Y=Math.Max(screen.Top+102*scale,Math.Min(screen.Bottom-72*scale,circleCenter.Y+12*scale));
                }
            }
            if(bellyDirection==0) return;
            bellyTime+=Math.Min(dt,.08f);
            float dx=mouse.X-circleCenter.X,dy=mouse.Y-circleCenter.Y;
            if(pressed||dx*dx+dy*dy>320*320*scale*scale) {
                // Reverse the current transition and play a new click on landing.
                bellyTime=Math.Max(bellyTime,RestUntil+Math.Max(0,TurnOver-bellyTime));
                afterBelly.Left|=input.Left;afterBelly.Right|=input.Right;
                if(input.Wheel!=0) afterBelly.Wheel=input.Wheel;
            }
            input=new MouseActions();
            Pose.Belly=Ease(Math.Min(bellyTime,RestUntil+TurnOver-bellyTime)/TurnOver);
            // Ease the dizzy pose in after landing and clear it before getting up.
            Pose.Orbit+=bellyDirection*6.6f*Math.Min(dt,.08f);
            float dizzy=Ease((bellyTime-.40f)/.23f)*Ease((2.25f-bellyTime)/.42f);
            Pose.Dizzy=Math.Max(dizzy,Pose.Dizzy-dt*6)*Ease(Pose.Belly/.9f);
            if(bellyTime>=RestUntil+TurnOver) {
                Pose.Dizzy=0;
                bellyDirection=0;
                input=afterBelly;
                afterBelly=new MouseActions();
            }
        }
        public void Update(Point mouse, MouseActions input,float dt,Rectangle screen,float scale) {
            if(!started) {X=mouse.X; Y=mouse.Y; last=mouse; started=true;}
            float dx=mouse.X-last.X,dy=mouse.Y-last.Y;
            float dist=(float)Math.Sqrt(dx*dx+dy*dy);
            last=mouse;
            Gesture(mouse,ref input,dt,screen,scale);
            dt=Math.Max(.001f,Math.Min(.08f,dt));
            Act(input,dt);
            idle=Acting||dist>0?0:idle+dt;
            still=dist>0?0:still+dt;
            var p=Pose;
            p.Time+=dt;
            if(bellyDirection!=0) {
                p.Roll=bellyDirection*3.141593f*p.Belly;
                p.Jump=11*(float)Math.Sin(p.Belly*Math.PI);
                p.Blink=Math.Max(Limit(1-Math.Abs(p.Belly-.55f)*5),Pulse((bellyTime-2.22f)/.21f));
                p.Run=Approach(p.Run,0,15,dt);
                p.Look=Approach(p.Look,0,13,dt);
                p.Curl=Approach(p.Curl,0,12,dt);
                p.Bend=Approach(p.Bend,0,12,dt);
                leadX=leadY=0;
                float mix=Ease(p.Belly*1.6f);
                X=Approach(X,mouse.X+(circleCenter.X-mouse.X)*mix,18,dt);
                Y=Approach(Y,mouse.Y+(circleCenter.Y-mouse.Y)*mix,18,dt);
                return;
            }
            X=Approach(X,mouse.X,23,dt); Y=Approach(Y,mouse.Y,23,dt);
            // Bound lag on rapid movements and jumps across screens.
            double lag=Math.Sqrt((X-mouse.X)*(X-mouse.X)+(Y-mouse.Y)*(Y-mouse.Y));
            if(lag>110*scale) {
                X=mouse.X+(float)((X-mouse.X)*110*scale/lag);
                Y=mouse.Y+(float)((Y-mouse.Y)*110*scale/lag);
            }
            // Face the direction of a short trailing path on the ground plane.
            leadX=Approach(leadX,dx/dt,24,dt);
            leadY=Approach(leadY,dy/dt,24,dt);
            if(Math.Abs(leadX)>35)side=Math.Sign(leadX);
            float turn=0;
            if(dist>0) {
                turn=Arc((float)Math.Atan2(leadX,leadY/.58f)-Angle);
                if(Math.Abs(turn)>2.35f&&Math.Cos(Angle+.5f*turn)<0)
                    turn-=Math.Sign(turn)*6.2831853f;
            } else if(idle>.27f) {
                float margin=135*scale+22;
                if(mouse.X-screen.Left<margin)side=-1;
                else if(screen.Right-mouse.X<margin)side=1;
                turn=Arc(side*.91f-Angle);
            }
            float clearance=(mouse.Y-screen.Top)/scale;
            above=Approach(above,Limit((100-clearance)/40),14,dt);
            float rotation=Approach(0,turn,dist>0?14:6.8f,dt);
            Angle=Arc(Angle+Math.Max(-13*dt,Math.Min(13*dt,rotation)));
            float look=dist>0?Math.Max(-.38f,Math.Min(.38f,turn*.43f)):
                (still>.26f?-side*(.46f+.17f*(float)Math.Sin(p.Time*2.2f)):0);
            p.Look=Approach(p.Look,sincePounce<PounceDuration||sinceClick<.27f?0:look,16,dt);
            p.Blink=Limit(1-Math.Abs((p.Time%3.9f)-2.51f)/.115f);
            p.Blink=Math.Max(p.Blink,Math.Max(Pulse((sincePounce-.43f)/.15f),Limit((p.Tuck-.36f)*2)));
            p.Bend=Approach(p.Bend,Math.Max(-1,Math.Min(1,rotation/dt*.08f)),10,dt);
            float speed=dist/(scale*dt);
            p.Run=Approach(p.Run,Limit(speed/240)*(1-p.Tuck)*(1-p.Stretch),dist>0?23:10,dt);
            p.Phase=(p.Phase+dt*p.Run*(11+Math.Min(20,speed*.022f)))%6.2831853f;
            p.Curl=Approach(p.Curl,Math.Max(p.Tuck,Limit((still-.12f)*1.25f)*(1-p.Stretch)),still>.12f?4:12,dt);
            p.Sleep=Approach(p.Sleep,idle>5?1:0,idle>5?4:20,dt);
        }
        Clay clay;
        float lastScale;
        public void Dispose(){if(clay!=null)clay.Dispose();clay=null;}
        public void Draw(Graphics g,float x,float y,float scale,float gap,bool center=false) {
            if(clay==null||scale!=lastScale){Dispose();clay=new Clay(scale,center);lastScale=scale;}
            if(!center) {
                float offset=(53+9*Pose.Lick-Pose.Thrust)*scale;
                x-=(1-Pose.Belly)*(float)Math.Sin(Angle)*(offset+gap);
                y-=(1-Pose.Belly)*((float)Math.Cos(Angle)*.42f*offset+gap-above*(94*scale+gap));
                // Finish near the pointer without diving off screen at the top edge.
                y+=(18*Pose.Dive+10*Pose.Lick)*(1-above)*scale;
            }
            var gecko=new Gecko(clay,Pose,Angle);
            gecko.Model();
            clay.Present(g,x,y);
            gecko.Effect(g,x,y,scale);
        }
    }
}

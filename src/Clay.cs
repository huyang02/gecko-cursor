using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Mochi {
    // View coordinates in model units. +Z points at the viewer.
    internal struct V {
        public float x,y,z;
        public V(float a,float b,float c) { x=a;y=b;z=c; }
        public static V operator +(V a,V b){return new V(a.x+b.x,a.y+b.y,a.z+b.z);}
        public static V operator -(V a,V b){return new V(a.x-b.x,a.y-b.y,a.z-b.z);}
        public static V operator *(V a,float s){return new V(a.x*s,a.y*s,a.z*s);}
        public static float Dot(V a,V b){return a.x*b.x+a.y*b.y+a.z*b.z;}
    }

    // Orthographic software renderer. Intersect each view ray with the solid,
    // retain the closest surface, then light the resulting depth field.
    internal sealed class Clay : IDisposable {
        readonly int w,h,ss,width,height;
        readonly float k,unit;
        readonly float[] depth,shadow;
        readonly int[] pigment,output;
        readonly Bitmap image;
        public const int Eye=-1,Face=-2,Back=-3;
        public const int Milk=0xFFF1D9,Honey=0xE6A076,Peach=0xFFBB88,Ink=0x38212A;
        const int Gloss=1<<24, Shine=2<<24;
        public float Sleep,Run,Gaze,Dizzy,Orbit;
        public V F,L,U;
        public Clay(float scale,bool still=false) {
            ss=still?3:scale<.48f?5:scale<.64f?4:scale<.82f?3:scale<1.5f?2:1;
            width=2*(int)Math.Ceiling(136*scale);
            height=2*(int)Math.Ceiling(122*scale);
            w=width*ss;h=height*ss;
            k=scale*ss;unit=1/k;
            image=new Bitmap(width,height,PixelFormat.Format32bppPArgb);
            depth=new float[w*h];pigment=new int[w*h];shadow=new float[w*h];
            output=new int[width*height];
        }
        public void Clear() {
            Array.Clear(depth,0,depth.Length);
            Array.Clear(shadow,0,shadow.Length);
        }
        public void Dispose(){image.Dispose();}
        static float Sq(float a){return a*a;}
        static float Root(float x){return (float)Math.Sqrt(x);}
        static int Tint(int a,int b,float t){
            int s=(int)(t*256),r=256-s;
            return (int)((((uint)(a&0xff00ff)*r+(uint)(b&0xff00ff)*s)>>8)&0xff00ff)
                | ((((a&0xff00)*r+(b&0xff00)*s)>>8)&0xff00);
        }
        public void Ground(V c,float r,float intensity) {
            float cx=c.x*k+w/2,cy=(c.y*.1764f+c.z*.38115f)*k+h/2;
            int x0=Math.Max(0,(int)(cx-r*k)),x1=Math.Min(w-1,(int)(cx+r*k));
            int y0=Math.Max(0,(int)(cy-r*k*.49f)),y1=Math.Min(h-1,(int)(cy+r*k*.49f));
            for(int y=y0;y<=y1;y++) {
                float v=1-Sq((y-cy)*unit/(r*.49f));
                for(int x=x0;x<=x1;x++) {
                    float t=v-Sq((x-cx)*unit/r);
                    if(t>0) {int i=y*w+x;shadow[i]+=t*t*intensity*(1-shadow[i]);}
                }
            }
        }
        int ColorAt(int kind,V d,float rx,float ry,float rz) {
            float a=V.Dot(d,L),b=V.Dot(d,F),c=V.Dot(d,U);
            float ax=Math.Abs(a);
            if(kind==Eye) {
                float x=a/rx,y=c/rz;
                if(Sleep>.08f && Math.Abs(y+.06f)>1.15f*(1-Sleep)) {
                    if(Sleep>.83f && Math.Abs(y+.15f-.4f*x*x)<.115f&&b>0) return Ink;
                    return Peach;
                }
                if(b<0) return Peach;
                float t=x*x+y*y;
                if(t>.84f) return 0x49272E;
                if(Dizzy>0) {
                    // Spiral follows each iris in local coordinates as the head tilts.
                    float u=x-Gaze*.64f,r=Root(u*u+y*y);
                    double wave=Math.Cos(Math.Atan2(y,u)-11.8*r+Orbit);
                    int swirl=r<.13f||wave>.08?0x4F2833:0xFFE0A5;
                    int iris=Sq((x-Gaze)/.245f)+Sq(y/.90f)<1?0x241322:0xB97666;
                    return Gloss|Tint(iris,swirl,Dizzy);
                }
                if(Sq(x-Gaze+.25f)+Sq(y-.4f)<.029f ||
                    Sq(x-Gaze-.29f)+Sq(y+.20f)<.005f) return Shine|0xffffff;
                if(Sq((x-Gaze)/(.245f+.08f*Run))+Sq(y/.90f)<1)
                    return Gloss|Tint(0x190F1D,0x392133,Math.Max(0,-y));
                return Gloss|Tint(0x654053,0xF6AB82,Math.Min(1,.45f-y*.59f));
            }
            if(kind==Face) {
                float lip=-3.4f-.084f*b+.0036f*ax*ax;
                if(b>-7 && Math.Abs(c-lip)<.56f*Math.Min(1,(b+7)*.2f)) return 0x884C44;
                if(c<lip) return Milk;
                if(b>23 && Sq((ax-4.5f)/1.04f)+Sq((c+1.72f)/1.42f)<1) return 0x68333B;
                if(b>9 && Sq((b-15.8f)/4.3f)+Sq((c+1.25f)/1.72f)<1) return 0xFF9183;
                if(c>8 && ((Sq(ax-8)+Sq(b-3))<5 || (Sq(ax-4)+Sq(b+3))<2.5f)) return Milk;
                if(ax<12+3*(float)Math.Cos(b*.31f)&&c>6) return 0xFFD59E;
                return Tint(Peach,0xFFCA98,Math.Min(1,Math.Max(0,(b-10)/12)));
            }
            if(c<-.5f+1.8f*(float)Math.Sin(b*.38f)+1.1f*(float)Math.Cos(b*.81f)) {
                // Broken apricot markings on the flanks and a pale center.
                // Local coordinates keep the pattern attached through a roll.
                if(c>-.32f*rz) return Milk;
                float u=ax/rx,v=b/ry;
                float stripe=v+.22f*u*u+(a<0?.04f:0);
                float edge=.69f+.065f*(float)Math.Sin(19*stripe)-.23f*v*v;
                int baseColor=Tint(Milk,0xFFDCA8,Math.Min(1,Math.Max(0,(u-edge+.12f)*4)));
                if(Sq((u-.63f)/.215f)+Sq((stripe-.33f)/.094f)<1||
                   Sq((u-.69f)/.245f)+Sq((stripe+.008f)/.108f)<1||
                   Sq((u-.56f)/.20f)+Sq((stripe+.34f)/.082f)<1)
                    return 0xF5B485;
                if(Sq((u-.36f)/.083f)+Sq((stripe-.18f)/.045f)<1||
                   Sq((u-.39f)/.094f)+Sq((stripe+.20f)/.05f)<1)
                    return 0xF9C691;
                return baseColor;
            }
            if(ax<8+2*(float)Math.Cos(b*.5f)&&c>8) return 0xFFDAA9;
            if(c>3 && (Sq(ax-12)+Sq(b+4)<9||Sq(ax-13)+Sq(b-10)<5||Sq(ax-10)+Sq(b+16)<6)) return Milk;
            return Honey;
        }
        void Put(int index,float z,int color,float softness) {
            float old=depth[index],delta=z-old;
            if(softness>0&&Math.Abs(delta)<softness) {
                float t=.5f+.5f*delta/softness;
                depth[index]=old+softness*t*t;
                pigment[index]=Tint(pigment[index],color,t);
            } else if(delta>0) {depth[index]=z;pigment[index]=color;}
        }
        // A continuous skull lofted from transverse sections, from nape to nose.
        // Each row gives distance forward, half width, crown and chin height.
        const int Sides=56;
        static readonly V[] skull=BuildSkull();
        readonly V[] projected=new V[skull.Length];
        static V[] BuildSkull() {
            float[,] shape={
                {-18,0,0,0},{-17,10,7,-6},{-13,18,11,-10},{-8,22.6f,12.4f,-12.6f},
                {-2,22.1f,12.6f,-13.7f},{6,19.2f,11.8f,-13.8f},{12,16.7f,10.1f,-13.4f},
                {18,13.4f,6.5f,-12.2f},{24,10,3.7f,-11.2f},{27,7,1.8f,-9.2f},
                {28.6f,4,-.3f,-7},{29.3f,0,-3.8f,-3.8f}
            };
            int n=shape.GetLength(0)-1;
            var vertices=new V[(n*3+1)*Sides];
            float[] row=new float[4];
            for(int j=0;j<=n*3;j++) {
                int i=Math.Min(n-1,j/3);
                float t=j/3f-i;
                for(int m=0;m<4;m++) {
                    float a=shape[Math.Max(0,i-1),m],b=shape[i,m],c=shape[i+1,m],d=shape[Math.Min(n,i+2),m];
                    row[m]=b+.5f*t*(c-a+t*(2*a-5*b+4*c-d+t*(3*(b-c)+d-a)));
                }
                for(int h=0;h<Sides;h++) {
                    double theta=h*Math.PI*2/Sides;
                    float s=(float)Math.Sin(theta);
                    float x=row[1]*(float)Math.Cos(theta)*(1+.19f*s*s);
                    float z=.5f*((1+s)*row[2]+(1-s)*row[3]);
                    vertices[j*Sides+h]=new V(x,row[0],z);
                }
            }
            return vertices;
        }
        public void Skull(V center) {
            for(int i=0;i<skull.Length;i++) {
                V v=skull[i];
                projected[i]=L*v.x+F*v.y+U*v.z;
            }
            for(int i=0;i<skull.Length-Sides;i++) {
                int j=(i+1)%Sides==0?i+1-Sides:i+1;
                SkullTriangle(center,projected[i],projected[i+Sides],projected[j]);
                SkullTriangle(center,projected[j],projected[i+Sides],projected[j+Sides]);
            }
        }
        void SkullTriangle(V center,V p,V q,V r) {
            V u=q-p,v=r-p;
            float area=u.x*v.y-v.x*u.y;
            if(area<=.00001f) return;
            float cx=w/2+center.x*k,cy=h/2+center.y*k;
            int x0=Math.Max(1,(int)(cx+k*Math.Min(p.x,Math.Min(q.x,r.x))));
            int x1=Math.Min(w-2,(int)(cx+k*Math.Max(p.x,Math.Max(q.x,r.x))));
            int y0=Math.Max(1,(int)(cy+k*Math.Min(p.y,Math.Min(q.y,r.y))));
            int y1=Math.Min(h-2,(int)(cy+k*Math.Max(p.y,Math.Max(q.y,r.y))));
            for(int y=y0;y<=y1;y++) {
                float dy=(y-cy)*unit-p.y;
                for(int x=x0;x<=x1;x++) {
                    float dx=(x-cx)*unit-p.x;
                    float a=dx*v.y-dy*v.x,b=dy*u.x-dx*u.y;
                    if(a<-.00001f||b<-.00001f||a+b>area+.00001f) continue;
                    float z=p.z+(a*u.z+b*v.z)/area;
                    var d=new V(dx+p.x,dy+p.y,z);
                    Put(y*w+x,200+center.z+z,ColorAt(Face,d,1,1,1),0);
                }
            }
        }
        public void Egg(V center,float rx,float ry,float rz,int material,float smooth=0) {
            V l=L*(1/rx),f=F*(1/ry),u=U*(1/rz);
            float a=l.z*l.z+f.z*f.z+u.z*u.z;
            float r=Math.Max(rx,Math.Max(ry,rz));
            int x0=Math.Max(1,(int)(w/2+(center.x-r)*k)),x1=Math.Min(w-2,(int)(w/2+(center.x+r)*k));
            int y0=Math.Max(1,(int)(h/2+(center.y-r)*k)),y1=Math.Min(h-2,(int)(h/2+(center.y+r)*k));
            for(int y=y0;y<=y1;y++) {
                float dy=(y-h/2)*unit-center.y;
                for(int x=x0;x<=x1;x++) {
                    float dx=(x-w/2)*unit-center.x;
                    float i=dx*l.x+dy*l.y,j=dx*f.x+dy*f.y,m=dx*u.x+dy*u.y;
                    float b=i*l.z+j*f.z+m*u.z;
                    float det=b*b-a*(i*i+j*j+m*m-1);
                    if(det<=0) continue;
                    float dz=(Root(det)-b)/a;
                    int color=material<0?ColorAt(material,new V(dx,dy,dz),rx,ry,rz):material;
                    Put(y*w+x,200+center.z+dz,color,smooth);
                }
            }
        }
        // Envelope of spheres with linearly varying radii. The maximizing
        // parameter along the segment gives a smooth tapered limb.
        public void Bone(V a,V b,float r,float s,int color,float smooth=0) {
            V v=b-a;
            float dr=s-r,den=v.x*v.x+v.y*v.y-dr*dr;
            float inv=den>0?1/den:0;
            float slope=den>0?v.z/Root(den+v.z*v.z):0;
            int x0=Math.Max(1,(int)(w/2+Math.Min(a.x-r,b.x-s)*k)),x1=Math.Min(w-2,(int)(w/2+Math.Max(a.x+r,b.x+s)*k));
            int y0=Math.Max(1,(int)(h/2+Math.Min(a.y-r,b.y-s)*k)),y1=Math.Min(h-2,(int)(h/2+Math.Max(a.y+r,b.y+s)*k));
            for(int y=y0;y<=y1;y++) {
                float dy=(y-h/2)*unit-a.y;
                for(int x=x0;x<=x1;x++) {
                    float dx=(x-w/2)*unit-a.x;
                    float q=r*r-dx*dx-dy*dy,j=dx*v.x+dy*v.y+r*dr;
                    float t=0;
                    if(den>0) {
                        float d=j*j+q*den;
                        if(d<0) continue;
                        t=(j+slope*Root(d))*inv;
                        if(t<0)t=0; else if(t>1)t=1;
                    } else {
                        float end=q+2*j-den;
                        if(end>=0&&(q<0||v.z+Root(end)>Root(q)))t=1;
                    }
                    float z=q+t*(2*j-t*den);
                    if(z>=0) Put(y*w+x,200+a.z+t*v.z+Root(z),color,smooth);
                }
            }
        }
        float Occlude(int i,float z) {
            float delta=depth[i]-z;
            return delta>0?Math.Min(1,delta*.12f):0;
        }
        static int Clip(float a){return a>=255?255:a<=0?0:(int)a;}
        int Shade(int i,float z,int far,int edge) {
            int c=pigment[i];
            if((c&Shine)!=0)return 0xffffff;
            float dx=(depth[i-1]-depth[i+1])*.5f*k,dy=(depth[i-w]-depth[i+w])*.5f*k;
            float nz=1/Root(1+dx*dx+dy*dy),nx=dx*nz,ny=dy*nz;
            float light=-.44f*nx-.74f*ny+.50f*nz;
            float ao=Occlude(i+far,z)+Occlude(i-far,z)+Occlude(i+w*far,z)+Occlude(i-w*far,z);
            bool eye=(c&Gloss)!=0;
            float diffuse=(eye?.94f+.16f*light:.83f+.28f*light)-.073f*ao;
            float rim=Sq(1-nz)*Math.Max(0,.57f*nx-.7f*ny+.25f);
            float dot=Math.Max(0,-.25f*nx-.44f*ny+.86f*nz);
            float spec=Sq(Sq(Sq(Sq(dot))));
            float shine=(eye?Sq(spec)*73:spec*21)+rim*64;
            float outline=Math.Min(Math.Min(depth[i-edge],depth[i+edge]),Math.Min(depth[i-w*edge],depth[i+w*edge]));
            if(outline==0) return 0x905F52;
            if(outline<z-6) {diffuse*=.84f;shine*=.72f;}
            int red=Clip((c>>16&255)*diffuse+shine+6);
            int green=Clip((c>>8&255)*diffuse+shine);
            int blue=Clip((c&255)*diffuse+shine+5);
            return (red<<16)|(green<<8)|blue;
        }
        public void Present(Graphics g,float x,float y) {
            int far=Math.Max(2,(int)(5*k)),edge=Math.Max(1,(int)Math.Round(1.05f*k)),n=ss*ss;
            for(int oy=0,p=0;oy<height;oy++) for(int ox=0;ox<width;ox++,p++) {
                int r=0,b=0,green=0,alpha=0;
                for(int j=0;j<ss;j++) {
                    int i=(oy*ss+j)*w+ox*ss;
                    for(int t=0;t<ss;t++,i++) {
                        if(depth[i]>0&&oy*ss>=far&&oy*ss<h-far-ss&&ox*ss>=far&&ox*ss<w-far-ss) {
                            int c=Shade(i,depth[i],far,edge);
                            r+=c>>16;green+=(c>>8)&255;b+=c&255;alpha+=255;
                        } else if(shadow[i]>0) {
                            int a=(int)(shadow[i]*155);
                            alpha+=a;r+=a/5;green+=a/9;b+=a/7;
                        }
                    }
                }
                output[p]=((alpha/n)<<24)|((r/n)<<16)|((green/n)<<8)|(b/n);
            }
            var bits=image.LockBits(new Rectangle(0,0,width,height),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
            Marshal.Copy(output,0,bits.Scan0,output.Length);
            image.UnlockBits(bits);
            g.DrawImageUnscaled(image,(int)Math.Round(x)-width/2,(int)Math.Round(y)-height/2);
        }
    }
}

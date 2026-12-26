using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Mochi {
    // A reusable premultiplied BGRA surface. The overlay never receives mouse input.
    internal sealed class Surface : IDisposable {
        [StructLayout(LayoutKind.Sequential)]
        struct Header {
            public int bytes,width,height;
            public short planes,bits;
            public int compression,imageBytes,xppm,yppm,colors,important;
        }
        [StructLayout(LayoutKind.Sequential,Pack=1)]
        struct Blend {public byte op,flags,opacity,alpha;}
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc,ref Header h,uint usage,out IntPtr bits,IntPtr map,uint offset);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
        [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr window,IntPtr dest,ref Point pos,ref Size size,IntPtr dc,ref Point src,int key,ref Blend blend,int flags);

        readonly IntPtr dc,dib,previous;
        readonly Bitmap pixels;
        readonly Graphics graphics;
        readonly int half;
        public Surface(int radius) {
            half=radius;
            var h=new Header { bytes=40,width=2*half,height=-2*half,planes=1,bits=32 };
            IntPtr buf;
            dc=CreateCompatibleDC(IntPtr.Zero);
            dib=CreateDIBSection(dc,ref h,0,out buf,IntPtr.Zero,0);
            if(dc==IntPtr.Zero||dib==IntPtr.Zero) throw new Win32Exception();
            previous=SelectObject(dc,dib);
            pixels=new Bitmap(2*half,2*half,8*half,PixelFormat.Format32bppPArgb,buf);
            graphics=Graphics.FromImage(pixels);
        }
        public void Paint(IntPtr hwnd,Motion motion,float scale,float gap,byte opacity) {
            graphics.Clear(Color.Transparent);
            motion.Draw(graphics,half,half,scale,gap);
            graphics.Flush(FlushIntention.Sync);
            var origin=new Point();
            var pos=new Point((int)Math.Round(motion.X)-half,(int)Math.Round(motion.Y)-half);
            var size=pixels.Size;
            var blend=new Blend { opacity=opacity,alpha=1 };
            if(!UpdateLayeredWindow(hwnd,IntPtr.Zero,ref pos,ref size,dc,ref origin,0,ref blend,2))
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        public void Dispose() {
            graphics.Dispose(); pixels.Dispose();
            SelectObject(dc,previous); DeleteObject(dib); DeleteDC(dc);
        }
    }

    internal static class Desktop {
        [StructLayout(LayoutKind.Sequential)]
        struct CursorInfo {public int size,flags; public IntPtr handle; public Point pt;}
        [StructLayout(LayoutKind.Sequential)]
        struct IconInfo {public int icon,x,y; public IntPtr mask,color;}
        [DllImport("user32.dll")] internal static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] internal static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [DllImport("user32.dll")] internal static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mods,int key);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr hwnd,int id);
        [DllImport("user32.dll")] static extern bool GetCursorInfo(ref CursorInfo ci);
        [StructLayout(LayoutKind.Sequential)]
        struct Device {public ushort page,usage; public uint flags; public IntPtr target;}
        [StructLayout(LayoutKind.Sequential)]
        struct RawHeader {public uint type,size; public IntPtr device,param;}
        [StructLayout(LayoutKind.Sequential)]
        struct RawMouse {
            public RawHeader header;
            public ushort flags,padding,buttons;
            public short delta;
            public uint rawButtons;
            public int dx,dy;
            public uint extra;
        }
        [DllImport("user32.dll",SetLastError=true)]
        static extern bool RegisterRawInputDevices(ref Device device,uint count,uint bytes);
        [DllImport("user32.dll")]
        static extern uint GetRawInputData(IntPtr input,uint command,out RawMouse data,ref uint bytes,uint header);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        static readonly uint MouseBytes=(uint)Marshal.SizeOf(typeof(RawMouse));
        static readonly uint HeaderBytes=(uint)Marshal.SizeOf(typeof(RawHeader));

        // RIDEV_INPUTSINK receives copies of mouse reports without intercepting clicks.
        public static bool Listen(IntPtr hwnd) {
            var device=new Device{page=1,usage=2,flags=hwnd==IntPtr.Zero?1u:0x100u,target=hwnd};
            return RegisterRawInputDevices(ref device,1,(uint)Marshal.SizeOf(typeof(Device)));
        }
        public static void Receive(IntPtr input,ref MouseActions actions) {
            RawMouse mouse;
            uint bytes=MouseBytes;
            if(GetRawInputData(input,0x10000003,out mouse,ref bytes,HeaderBytes)==MouseBytes&&mouse.header.type==0)
                Accumulate(mouse.buttons,mouse.delta,ref actions);
        }
        public static void Accumulate(ushort buttons,short delta,ref MouseActions actions) {
            if((buttons&1)!=0) actions.Left=true;
            if((buttons&4)!=0) actions.Right=true;
            if((buttons&0x400)!=0&&delta!=0) actions.Wheel=Math.Sign(delta);
        }
        public static int HeldButtons() {
            return (GetAsyncKeyState(1)<0?1:0)|(GetAsyncKeyState(2)<0?4:0);
        }
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Point pt,uint flags);
        [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr monitor,int kind,out uint x,out uint y);
        [DllImport("user32.dll")] static extern bool SetSystemCursor(IntPtr cursor,uint id);
        [DllImport("user32.dll")] static extern bool GetIconInfo(IntPtr icon,out IconInfo info);
        [DllImport("user32.dll")] static extern IntPtr CreateIconIndirect(ref IconInfo info);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
        [DllImport("user32.dll")] static extern bool DestroyCursor(IntPtr cursor);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
        [DllImport("user32.dll")] static extern bool SystemParametersInfo(int action,int param,IntPtr value,int flags);
        public static bool Read(out Point pt) {
            var ci=new CursorInfo{size=Marshal.SizeOf(typeof(CursorInfo))};
            bool ok=GetCursorInfo(ref ci);
            pt=ci.pt;
            return ok && ci.flags==1;
        }
        public static float Dpi(Point pt) {
            uint x,y;
            return GetDpiForMonitor(MonitorFromPoint(pt,2),0,out x,out y)==0?x/96f:1;
        }
        public static bool Restore() {return SystemParametersInfo(0x0057,0,IntPtr.Zero,0);}
        // Optional, session-only replacement of OCR_NORMAL. Leave text, link and resize cursors intact.
        public static bool UseCricket(float dpi) {
            var cursor=CreateCricket(dpi);
            return cursor!=IntPtr.Zero && SetSystemCursor(cursor,32512);
        }
        public static void TestCricket(float dpi) {
            var cursor=CreateCricket(dpi);
            if(cursor==IntPtr.Zero) throw new Exception("Cricket cursor");
            IconInfo info;
            try {
                if(!GetIconInfo(cursor,out info)) throw new Exception("Cursor info");
                try {
                    int center=(int)(16*dpi);
                    if(info.icon!=0||info.x!=center||info.y!=center||info.color==IntPtr.Zero)
                        throw new Exception("Cursor hotspot");
                } finally {DeleteObject(info.color);DeleteObject(info.mask);}
            } finally {DestroyCursor(cursor);}
        }
        static IntPtr CreateCricket(float dpi) {
            int size=Math.Max(32,(int)(32*dpi)), center=size/2;
            using(var b=new Bitmap(size,size)) {
                using(var g=Graphics.FromImage(b)) {
                    Cricket.Draw(g,center+.5f,center+.5f,dpi);
                }
                var h=b.GetHicon();
                IconInfo ii;
                try { if(!GetIconInfo(h,out ii)) return IntPtr.Zero; }
                finally {DestroyIcon(h);}
                try {
                    ii.icon=0; ii.x=ii.y=center;
                    return CreateIconIndirect(ref ii);
                } finally { DeleteObject(ii.color); DeleteObject(ii.mask); }
            }
        }
    }
}

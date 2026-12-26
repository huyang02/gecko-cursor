using System;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Threading;
using System.IO;

namespace Mochi {
    internal sealed class Pet : Form {
        readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer { Interval=15 };
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly ToolStripMenuItem pause=new ToolStripMenuItem("暂停跟随");
        readonly ToolStripMenuItem cricket=new ToolStripMenuItem("用小蟋蟀替换普通箭头");
        readonly ToolStripMenuItem fade=new ToolStripMenuItem("休息时半透明"){CheckOnClick=true};
        readonly ContextMenuStrip menu=new ContextMenuStrip();
        readonly NotifyIcon tray=new NotifyIcon();
        Motion motion=new Motion();
        Surface surface;
        float size=PetSizes.Standard,dpi=1;
        bool paused,hotkey,changed,cleaned;
        MouseActions pending;
        bool listening;
        int held;
        double last,painted;
        EventWaitHandle restored;
        public Pet() {
            FormBorderStyle=FormBorderStyle.None;
            StartPosition=FormStartPosition.Manual;
            Bounds=new Rectangle(0,0,1,1);
            ShowInTaskbar=false; TopMost=true;
            Text="麻薯 3D · 睫角守宫";
        }
        protected override bool ShowWithoutActivation {get{return true;}}
        protected override CreateParams CreateParams {
            get {
                var cp=base.CreateParams;
                cp.ExStyle|=0x80000|0x20|0x80|0x8000000; // layered, click-through, tool window, no activation
                return cp;
            }
        }
        protected override void WndProc(ref Message m) {
            if(m.Msg==0x0312 && m.WParam.ToInt32()==1) { Toggle(); return; }
            if(m.Msg==0x00FF&&listening&&!paused) Desktop.Receive(m.LParam,ref pending);
            base.WndProc(ref m);
        }
        public void Start(bool test=false) {
            hotkey=!test&&Desktop.RegisterHotKey(Handle,1,0x4007,(int)Keys.G);
            if(hotkey) pause.ShortcutKeyDisplayString="Ctrl+Alt+Shift+G";
            menu.Items.Add(new ToolStripMenuItem("麻薯  ·  睫角守宫"){Enabled=false});
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(pause);
            pause.Click+=delegate {Toggle();};
            var sizes=new ToolStripMenuItem("守宫大小");
            menu.Items.Add(sizes);
            foreach(var s in PetSizes.Scales) {
                float value=s;
                var item=new ToolStripMenuItem(PetSizes.Labels[sizes.DropDownItems.Count]);
                item.Checked=value==size;
                item.Click+=delegate {
                    foreach(ToolStripMenuItem it in sizes.DropDownItems) it.Checked=it==item;
                    size=value; ResizeSurface();
                };
                sizes.DropDownItems.Add(item);
            }
            menu.Items.Add(fade);
            menu.Items.Add(cricket);
            cricket.Click+=delegate {
                bool enable=!cricket.Checked;
                if(SetCricket(enable)) cricket.Checked=enable;
            };
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出麻薯",null,delegate {Application.ExitThread();});
            tray.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            tray.Text=Text+(hotkey?"  ·  Ctrl+Alt+Shift+G":"");
            tray.ContextMenuStrip=menu;
            tray.MouseClick+=delegate(object sender,MouseEventArgs e) {
                if(e.Button==MouseButtons.Left) menu.Show(Cursor.Position);
            };
            tray.Visible=!test;
            Listen(true);
            if(!test&&!listening)
                tray.ShowBalloonTip(3000,Text,"无法接收滚轮事件，左右键动作仍可用。",ToolTipIcon.Warning);
            timer.Tick+=Tick;
            timer.Start();
        }
        void Listen(bool enable) {
            pending=new MouseActions();
            if(enable) {
                listening=Desktop.Listen(Handle);
                held=Desktop.HeldButtons();
            } else if(listening) {
                Desktop.Listen(IntPtr.Zero);
                listening=false;
            }
        }
        void Toggle() {
            paused=!paused;
            pause.Text=paused?"继续跟随":"暂停跟随";
            cricket.Enabled=!paused;
            Listen(!paused);
            if(paused) {timer.Stop(); Hide(); SetCricket(false);}
            else {
                motion.Dispose(); motion=new Motion();
                if(cricket.Checked&&!SetCricket(true)) cricket.Checked=false;
                timer.Start();
            }
        }
        bool SetCricket(bool enable) {
            if(enable==changed) return true;
            if(enable) {
                // The helper only waits for a normal restore or an unexpected parent exit.
                string name="Local\\MochiRestore"+Guid.NewGuid().ToString("N");
                restored=new EventWaitHandle(false,EventResetMode.ManualReset,name);
                try {
                    using(var me=Process.GetCurrentProcess())
                    using(var guard=Process.Start(new ProcessStartInfo(Application.ExecutablePath,
                        "--watch "+me.Id+" "+name) {UseShellExecute=false,CreateNoWindow=true})) {
                        changed=Desktop.UseCricket(dpi);
                    }
                } catch(System.ComponentModel.Win32Exception) { changed=false; }
            } else {
                changed=!Desktop.Restore();
            }
            if(!changed && restored!=null) {restored.Set(); restored.Dispose(); restored=null;}
            if(changed!=enable && !cleaned)
                tray.ShowBalloonTip(3000,Text,"指针切换失败，可在 Windows 鼠标属性中重新应用指针方案。",ToolTipIcon.Warning);
            return changed==enable;
        }
        void ResizeSurface() {
            if(surface!=null) surface.Dispose();
            surface=new Surface((int)Math.Ceiling((181*size+32)*dpi));
        }
        void Tick(object sender,EventArgs e) {
            Point pt;
            var actions=pending;
            pending=new MouseActions();
            int current=Desktop.HeldButtons();
            actions.Held=current!=0;
            if(!listening) {
                Desktop.Accumulate((ushort)(current&~held),0,ref actions);
                held=current;
            }
            if(!Desktop.Read(out pt)) {
                if(Visible) Hide();
                return;
            }
            var now=clock.Elapsed.TotalSeconds;
            var dt=(float)(now-last); last=now;
            float d=Desktop.Dpi(pt);
            if(surface==null||dpi!=d) {dpi=d; ResizeSurface();}
            float scale=dpi*size;
            motion.Update(pt,actions,dt,Screen.FromPoint(pt).Bounds,scale);
            var p=motion.Pose;
            if(Visible&&!motion.Acting&&p.Run<.001f&&p.Curl>.995f&&p.Blink<=0&&now-painted<.065) return;
            painted=now;
            float gap=changed?3*dpi:6*dpi;
            surface.Paint(Handle,motion,scale,gap,(byte)(255-(fade.Checked?146*p.Sleep:0)));
            if(!Visible) Show();
        }
        public void Test() {
            Start(true);
            if(!listening) throw new Exception("Mouse registration");
            Toggle();
            if(listening||timer.Enabled||cricket.Enabled) throw new Exception("Pause");
            Toggle();
            if(!listening||!timer.Enabled||!cricket.Enabled) throw new Exception("Resume");
            timer.Stop();
            var sizes=(ToolStripMenuItem)menu.Items[3];
            if(size!=.55f||!((ToolStripMenuItem)sizes.DropDownItems[1]).Checked)
                throw new Exception("Default size");
            foreach(ToolStripMenuItem item in sizes.DropDownItems) {
                item.PerformClick();
                if(!item.Checked||surface==null) throw new Exception("Size");
            }
            if((CreateParams.ExStyle&0x8080020)!=0x8080020) throw new Exception("Overlay style");
            using(var icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                if(icon==null) throw new Exception("Icon");
            var r=new Rectangle(-1920,0,1920,1080);
            using(var canvas=new Surface(180)) {
                for(int i=0;i<480;i++) {
                    var pt=new Point(i<60?-1200+i*10:-600,400);
                    motion.Update(pt,new MouseActions{Left=i==61},.016f,r,.62f);
                    if(i==55&&motion.Pose.Run<.9f) throw new Exception("Run");
                    if(i==68&&motion.Pose.Lick<.8f) throw new Exception("Lick");
                    if(i%8==0) canvas.Paint(Handle,motion,.62f,18,255);
                }
            }
            if(motion.Pose.Sleep<.95||motion.Pose.Curl<.99||Math.Abs(motion.X+600)>.01)
                throw new Exception("Idle");
            for(int i=0;i<80;i++) motion.Update(new Point(-1918,2),new MouseActions(),.016f,r,.62f);
            if(Math.Sin(motion.Angle)>-.5||Math.Cos(motion.Angle)<.5) throw new Exception("Corner");
            TestActions(r);
            TestCircles(r);
            foreach(float d in new[]{1f,1.25f,1.5f,2f}) Desktop.TestCricket(d);
        }
        void TestActions(Rectangle screen) {
            var actions=new MouseActions();
            Desktop.Accumulate(1,0,ref actions);
            Desktop.Accumulate(2,0,ref actions);
            if(!actions.Left||actions.Right) throw new Exception("Short click");
            actions=new MouseActions();
            Desktop.Accumulate(4,0,ref actions);
            Desktop.Accumulate(8,0,ref actions);
            var pt=new Point(-600,400);
            for(int i=0;i<=44;i++) {
                motion.Update(pt,actions,.016f,screen,1);
                actions=new MouseActions();
                var p=motion.Pose;
                if(p.Lick!=0||p.Love!=0) throw new Exception("Right click");
                if(i==6&&(p.Crouch<.9f||p.Thrust>-15)) throw new Exception("Crouch");
                if(i==18&&(p.Jump<28||p.Stretch<.95f)) throw new Exception("Leap");
                if(i==29&&(p.Thrust<2||p.Dive<.9f)) throw new Exception("Land");
            }
            foreach(short delta in new short[]{120,-120}) {
                for(int i=0;i<80;i++) {
                    if(i<25) Desktop.Accumulate(0x400,delta,ref actions);
                    motion.Update(pt,actions,.016f,screen,1);
                    actions=new MouseActions();
                    if(i==17&&(motion.Pose.Roll*Math.Sign(delta)<2.8f||motion.Pose.Tuck<.95f))
                        throw new Exception("Wheel direction");
                    if(i==41&&!motion.Acting) throw new Exception("Repeat roll");
                }
                if(motion.Acting||motion.Pose.Jump!=0||motion.Pose.Roll!=0)
                    throw new Exception("Settle");
            }
        }
        static void TestCircles(Rectangle screen) {
            foreach(float scale in new[]{PetSizes.Scales[0],PetSizes.Standard,PetSizes.Scales[2],PetSizes.Scales[3],2.6f}) {
                foreach(int direction in new[]{-1,1}) {
                    var m=new Motion();
                    var point=Point.Empty;
                    int count=direction>0?78:16;
                    for(int i=0;i<=count;i++) {
                        double a=direction*2*Math.PI*i/count;
                        point=new Point(-800+(int)Math.Round(scale*(79*Math.Cos(a)+2*Math.Sin(5*a))),
                            475+(int)Math.Round(scale*(60*Math.Sin(a)+2*Math.Cos(3*a))));
                        m.Update(point,new MouseActions(),.016f,screen,scale);
                    }
                    for(int i=0;i<40;i++) m.Update(point,new MouseActions(),.016f,screen,scale);
                    if(m.Pose.Dizzy<.9f||m.Pose.Orbit*direction<=0||m.Pose.Belly<.99f||m.Pose.Roll*direction<3||Math.Abs(m.X+800)>5*scale||
                        Math.Abs(m.Y-475-12*scale)>5*scale) throw new Exception("Circle position and direction");
                    bool interrupted=false;
                    for(int i=0;i<200;i++) {
                        m.Update(point,new MouseActions{Right=direction<0&&i==0},.016f,screen,scale);
                        if(m.Pose.Stretch>.8f) interrupted=true;
                    }
                    if(interrupted!=(direction<0)||m.Acting||m.Pose.Dizzy!=0||m.Pose.Belly!=0||m.Pose.Roll!=0)
                        throw new Exception("Belly recovery");
                }
            }
            // A half turn, horizontal shaking, a drag, jitter and a stale arc.
            for(int mode=0;mode<5;mode++) {
                var m=new Motion();
                for(int i=0;i<=80;i++) {
                    double a=i*Math.PI/(mode==0?80:40);
                    int r=mode==3?6:72;
                    var pt=new Point(-600+(int)(r*Math.Cos(mode==1?8*a:a)),400+(int)(mode==1?0:r*Math.Sin(a)));
                    m.Update(pt,new MouseActions{Held=mode==2},mode==4&&i==40?.55f:.016f,screen,1);
                    if(m.Acting) throw new Exception("False circle "+mode);
                }
            }
        }
        protected override void Dispose(bool disposing) {
            if(disposing&&!cleaned) {
                cleaned=true;
                Listen(false);
                timer.Dispose();
                motion.Dispose();
                SetCricket(false);
                if(hotkey) Desktop.UnregisterHotKey(Handle,1);
                tray.Visible=false;
                if(tray.Icon!=null) tray.Icon.Dispose();
                tray.Dispose(); menu.Dispose();
                if(surface!=null) surface.Dispose();
            }
            base.Dispose(disposing);
        }
    }
    internal static class Program {
        static void Watch(int id,string name) {
            try {
                using(var done=EventWaitHandle.OpenExisting(name))
                using(var parent=Process.GetProcessById(id)) {
                    while(!done.WaitOne(500)) {
                        if(parent.HasExited) {if(!done.WaitOne(0)) Desktop.Restore(); return;}
                    }
                }
            } catch(WaitHandleCannotBeOpenedException) {}
            catch(ArgumentException) {Desktop.Restore();}
        }
        [STAThread]
        static int Main(string[] args) {
            bool test=args.Length==1&&args[0]=="--test";
            try {
                if(args.Length==3&&args[0]=="--watch") {Watch(int.Parse(args[1]),args[2]); return 0;}
                try {Desktop.SetProcessDpiAwarenessContext(new IntPtr(-4));}
                catch(EntryPointNotFoundException) {Desktop.SetProcessDPIAware();}
                Application.EnableVisualStyles();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                if(test) {using(var pet=new Pet()) pet.Test(); return 0;}
                bool first;
                using(var single=new Mutex(true,"Local\\MochiGeckoV1",out first)) {
                    if(!first) {MessageBox.Show("已有一个版本的麻薯在运行。请先从任务栏守宫图标选择「退出麻薯」，再启动 3D 版。","守宫光标");return 0;}
                    using(var pet=new Pet()) {pet.Start(); Application.Run();}
                }
                return 0;
            } catch(Exception e) {
                if(test) File.WriteAllText(".build/test-error.txt",e.ToString());
                else if(args.Length==0) MessageBox.Show(e.Message,"守宫光标");
                return 1;
            }
        }
    }
}

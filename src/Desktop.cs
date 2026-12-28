using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;


namespace Astra {
    internal static class Win {
        [StructLayout(LayoutKind.Sequential)] internal struct Rect { public int l,t,r,b; }
        [StructLayout(LayoutKind.Sequential)] struct GuiInfo {
            public int size,flags; public IntPtr active,focus,capture,menu,move,caret; public Rect caretRect;
        }
        // This build targets x64. INPUT contains an 8-byte-aligned union.
        [StructLayout(LayoutKind.Explicit, Size=40)] internal struct Input {
            [FieldOffset(0)] public uint type;
            [FieldOffset(8)] public ushort vk;
            [FieldOffset(10)] public ushort scan;
            [FieldOffset(12)] public uint keyFlags;
            [FieldOffset(16)] public int wheel;
            [FieldOffset(20)] public uint mouseFlags;
        }
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] internal static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint vk);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr h,int id);
        [DllImport("user32.dll")] internal static extern bool SetProcessDpiAwarenessContext(IntPtr context);
        [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] internal static extern bool IsWindowEnabled(IntPtr h);
        [DllImport("user32.dll")] internal static extern IntPtr GetAncestor(IntPtr h,uint flag);
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr h,out int id);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder name,int length);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder text,int n);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Rect rect);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref Point pt);
        [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint tid,ref GuiInfo info);
        [DllImport("user32.dll")] static extern bool GetCursorPos(out Point p);
        [DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);
        [DllImport("user32.dll")] static extern uint SendInput(uint count,Input[] input,int size);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h,uint msg,IntPtr w,IntPtr l,uint flags,uint timeout,out UIntPtr result);
        [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] internal static extern IntPtr WindowFromPoint(Point p);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,uint command);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rect rect);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int opt,out int value,int size);
        [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")] static extern int FrameBounds(IntPtr h,int opt,out Rect value,int size);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
        internal delegate bool ChildCallback(IntPtr h,IntPtr param);
        [DllImport("user32.dll")] internal static extern bool EnumChildWindows(IntPtr h,ChildCallback callback,IntPtr param);

        internal static int Pid(IntPtr h) { int id; GetWindowThreadProcessId(h,out id); return id; }
        internal static string Class(IntPtr h) {
            var s=new StringBuilder(256); GetClassName(h,s,s.Capacity); return s.ToString();
        }
        internal static string Title(IntPtr h) {
            var s=new StringBuilder(1024); GetWindowText(h,s,s.Capacity); return s.ToString();
        }
        internal static Rectangle Area(IntPtr h) {
            Rect r; var origin=Point.Empty;
            Policy.Require(GetClientRect(h,out r) && ClientToScreen(h,ref origin) && IsWindowVisible(h) &&
                !IsIconic(h) && IsWindowEnabled(h),"Target closed, hidden, minimised or busy. Pin it again.");
            return new Rectangle(origin,new Size(r.r,r.b));
        }
        internal static IntPtr Focus(IntPtr root) {
            int id; var info=new GuiInfo { size=Marshal.SizeOf(typeof(GuiInfo)) };
            uint tid=GetWindowThreadProcessId(root,out id);
            Policy.Require(tid!=0 && GetGUIThreadInfo(tid,ref info) && info.active==root &&
                (info.flags & 30)==0 && info.menu==IntPtr.Zero && info.capture==IntPtr.Zero,
                "Target busy. Close its menu or dialog and try again.");
            return info.focus;
        }
        internal static void ClearView(IntPtr h,Rectangle area) {
            Policy.Require(area.Width>=80 && area.Height>=50 && (long)area.Width*area.Height<=17000000 &&
                Screen.FromRectangle(area).Bounds.Contains(area),"Keep the whole target on one monitor, in a smaller window.");
            // Refuse intersections above the chosen window even when most of it is visible.
            int count=0;
            for(IntPtr above=GetWindow(h,3);above!=IntPtr.Zero;above=GetWindow(above,3)) {
                Policy.Require(++count<2500,"Cannot check visible windows.");
                if(!IsWindowVisible(above) || IsIconic(above)) continue;
                int cloaked;
                if(DwmGetWindowAttribute(above,14,out cloaked,4)==0 && cloaked!=0) continue;
                Rect r;
                Policy.Require(FrameBounds(above,9,out r,16)==0 || GetWindowRect(above,out r),
                    "Cannot verify window visibility. Close pop-ups and try again.");
                if(Rectangle.FromLTRB(r.l,r.t,r.r,r.b).IntersectsWith(area))
                    throw new InvalidOperationException("Window covered. Place Astra and the target side by side. Close pop-ups.");
            }
            foreach(int x in new int[]{10,500,989})
                foreach(int y in new int[]{10,500,989})
                    Policy.Require(GetAncestor(WindowFromPoint(Policy.MapPoint(area,x,y)),2)==h,
                        "Target partly hidden. Check window position and try again.");
        }
        internal static void NoModifiers() {
            foreach(int k in new int[]{1,2,4,16,17,18,27,91,92,120})
                Policy.Require(GetAsyncKeyState(k)>=0,"Release the mouse, Esc and modifier keys. Action stopped.");
        }
        internal static bool IsTextChild(IntPtr root, IntPtr h, IntPtr practiceEdit) {
            string c=Class(h).ToLowerInvariant();
            return h!=IntPtr.Zero && GetAncestor(h,2)==root && IsWindowVisible(h) && IsWindowEnabled(h) &&
                (GetWindowLong(h,-16) & (4|32|2048))==4 && // multiline, not password or read-only
                (practiceEdit!=IntPtr.Zero ? h==practiceEdit : c=="edit" || c=="richeditd2dpt" || c=="richedit50w");
        }
        static ulong ReadMessage(IntPtr h,uint kind,int size,IntPtr dst) {
            UIntPtr value;
            Policy.Require(SendMessageTimeout(h,kind,(IntPtr)size,dst,0x22,230,out value)!=IntPtr.Zero,
                "Editor did not respond. Check the document before proceeding.");
            return value.ToUInt64();
        }
        internal static string EditorText(IntPtr edit) {
            ulong size=ReadMessage(edit,14,0,IntPtr.Zero);
            Policy.Require(size<=60000,"Use a short plain document under 60,000 characters.");
            int n=(int)size+2; var buffer=Marshal.AllocHGlobal(2*n);
            try {
                ulong got=ReadMessage(edit,13,n,buffer);
                Policy.Require(got<(ulong)(n-1) && (got>0 || size==0),"Cannot verify editor contents.");
                return Marshal.PtrToStringUni(buffer,(int)got);
            } finally { Marshal.FreeHGlobal(buffer); }
        }
        internal static int Caret(IntPtr edit) {
            ulong sel=ReadMessage(edit,0xb0,0,IntPtr.Zero);
            Policy.Require(sel<0xffffffff && (sel & 65535)==(sel>>16),"Clear selected text and place the caret first.");
            return (int)(sel&65535);
        }
        internal static Input[] KeyBatch(string s,bool line) {
            var events=new Input[2*s.Length];
            for(int i=0;i<s.Length;i++) for(int j=0;j<2;j++)
                events[2*i+j]=new Input{type=1,vk=(ushort)(line ? 13 : 0),scan=(ushort)(line ? 0 : (int)s[i]),
                    keyFlags=(uint)((line ? 0 : 4)+j*2)};
            return events;
        }
        internal static void Send(Input[] events) {
            NoModifiers();
            Policy.Require(SendInput((uint)events.Length,events,40)==events.Length,
                "Windows blocked some input. Inspect the target. Do not retry automatically.");
        }
        internal static void Mouse(IntPtr root,IntPtr expected,Point pt,string kind) {
            NoModifiers();
            Policy.Require(SetCursorPos(pt.X,pt.Y),"Could not move pointer.");
            Point now;
            Policy.Require(GetCursorPos(out now) && pt==now && WindowFromPoint(now)==expected &&
                GetAncestor(expected,2)==root && GetForegroundWindow()==root,"Mouse or focus changed. No click or scroll.");
            if(kind=="click") Send(new Input[]{new Input{mouseFlags=2},new Input{mouseFlags=4}});
            else Send(new Input[]{new Input{mouseFlags=0x800,wheel=kind=="up" ? 360 : -360}});
        }
    }

    internal sealed class Target {
        internal readonly IntPtr H, PracticeEdit;
        internal readonly int Pid;
        internal readonly string App;
        internal readonly Access Scope;
        readonly long started;
        internal Target(IntPtr h, IntPtr practice, IntPtr editor) {
            Policy.Require(h!=IntPtr.Zero && Win.GetAncestor(h,2)==h,"Select a normal app window.");
            H=h; Pid=Win.Pid(h);
            using(var proc=Process.GetProcessById(Pid)) {
                started=proc.StartTime.ToUniversalTime().Ticks;
                App=proc.ProcessName.ToLowerInvariant();
                if(Pid==Process.GetCurrentProcess().Id) {
                    Policy.Require(practice==h && editor!=IntPtr.Zero,"Choose another app or press Practice.");
                    PracticeEdit=editor; Scope=Access.Editor; App="Practice"; return;
                }
                Policy.Require(!("|lsass|credentialuibroker|consent|lockapp|logonui|keepass|keepassxc|1password|bitwarden|windowssecurity|windowsterminal|powershell|pwsh|cmd|conhost|securityhealthsystray|").Contains("|"+App+"|")
                    && Win.Class(h)!="#32770" && Win.Class(h)!="Shell_TrayWnd" && Win.Class(h)!="Progman" && Win.Class(h)!="WorkerW",
                    "This window is excluded. Choose a regular, non-sensitive app.");
                Scope=Access.View;
                if(App=="notepad" && Win.Class(h)=="Notepad") {
                    string path=proc.MainModule.FileName;
                    string store=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"WindowsApps\Microsoft.WindowsNotepad_");
                    if(String.Equals(path,Path.Combine(Environment.SystemDirectory,"notepad.exe"),StringComparison.OrdinalIgnoreCase) ||
                       String.Equals(path,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"notepad.exe"),StringComparison.OrdinalIgnoreCase) ||
                       (path.StartsWith(store,StringComparison.OrdinalIgnoreCase) && path.EndsWith(@"\Notepad.exe",StringComparison.OrdinalIgnoreCase))) Scope=Access.Editor;
                }
                if(App=="msedge" || App=="chrome" || App=="firefox") Scope=Access.Browse;
            }
        }
        internal Rectangle Check() {
            Policy.Require(Win.Pid(H)==Pid,"Window identity changed. Pin again.");
            using(var p=Process.GetProcessById(Pid))
                Policy.Require(!p.HasExited && p.StartTime.ToUniversalTime().Ticks==started,"App restarted. Pin again.");
            var rect=Win.Area(H);
            Win.ClearView(H,rect); return rect;
        }
        internal bool Editor(IntPtr child) { return Scope==Access.Editor && Win.IsTextChild(H,child,PracticeEdit); }
        internal IntPtr UniqueEditor() {
            IntPtr found=IntPtr.Zero; int count=0;
            Win.EnumChildWindows(H,delegate(IntPtr w,IntPtr p) {
                if(Editor(w)) {found=w; count++;}
                return count<2;
            }, IntPtr.Zero);
            Policy.Require(count==1,"A single editable document is required. Close side panes or try Practice.");
            return found;
        }
    }

    internal sealed class Shot : IDisposable {
        internal readonly Target T;
        internal readonly Rectangle Bounds;
        internal readonly string Title;
        internal readonly Bitmap Image;
        internal readonly Stopwatch Age=Stopwatch.StartNew();
        internal Shot(Target target) {
            T=target; Bounds=T.Check(); Title=Win.Title(T.H);
            double ratio=Math.Min(1,1280.0/Math.Max(Bounds.Width,Bounds.Height));
            using(var full=new Bitmap(Bounds.Width,Bounds.Height,PixelFormat.Format32bppRgb)) {
                using(var g=Graphics.FromImage(full)) g.CopyFromScreen(Bounds.Location,Point.Empty,Bounds.Size,CopyPixelOperation.SourceCopy);
                Policy.Require(T.Check()==Bounds && Win.Title(T.H)==Title,"Window moved during capture. Try again.");
                Image=new Bitmap(full,Math.Max(1,(int)(Bounds.Width*ratio)),Math.Max(1,(int)(Bounds.Height*ratio)));
            }
        }
        public void Dispose() {Image.Dispose();}
        internal byte[] Png() {
            using(var mem=new MemoryStream()) {
                Image.Save(mem,ImageFormat.Png);
                Policy.Require(mem.Length<4500000,"Use a smaller window.");
                return mem.ToArray();
            }
        }
        internal static bool Similar(Bitmap a,Bitmap b,Point? local) {
            if(a.Size!=b.Size) return false;
            var rect=new Rectangle(Point.Empty,a.Size);
            var bits=new byte[a.Width*a.Height*4];
            var other=new byte[bits.Length];
            int j=0;
            foreach(Bitmap img in new Bitmap[]{a,b}) {
                var data=img.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                try { Marshal.Copy(data.Scan0,j++==0 ? bits : other,0,bits.Length); }
                finally {img.UnlockBits(data);}
            }
            // Ignore a small blinking caret, but never tolerate a changed click region.
            int changed=0;
            for(int k=0;k<bits.Length;k+=4) {
                if(Math.Abs(bits[k]-other[k])+Math.Abs(bits[k+1]-other[k+1])+Math.Abs(bits[k+2]-other[k+2])<32) continue;
                if(local.HasValue && Math.Abs(local.Value.X-((k/4)%a.Width))<16 && Math.Abs(local.Value.Y-((k/4)/a.Width))<16) return false;
                if(++changed>90) return false;
            }
            return true;
        }
        internal void Recheck(Step a) {
            Policy.Require(Age.Elapsed.TotalSeconds<70,"Frame expired. Capture again.");
            using(var newer=new Shot(T)) {
                Point? where=null;
                if(a.Kind=="click") where=Policy.MapPoint(new Rectangle(Point.Empty,Image.Size),a.X,a.Y);
                Policy.Require(newer.Title==Title && Bounds==newer.Bounds && Similar(Image,newer.Image,where),
                    "The window changed. Review a fresh frame. No input sent.");
            }
        }
    }
    internal sealed class GuardedInput {
        readonly Shot shot;
        readonly Step a;
        readonly Target t;
        readonly IntPtr child;
        readonly Point point;
        readonly string before;
        readonly int caret;
        internal GuardedInput(Shot frozen,Step step) {
            shot=frozen; t=shot.T; a=step;
            Policy.Check(a,t.Scope,true);
            Policy.Require(!a.Passive && !a.Launch,"Invalid executor route.");
            if(a.Kind=="type" || a.Kind=="line") {
                child=t.UniqueEditor();
                Policy.Require(t.Editor(child),"Click inside the document, then try again. This editor may not be supported.");
                caret=Win.Caret(child); before=Win.EditorText(child);
            } else {
                int x=a.Kind=="click" ? a.X : 500, y=a.Kind=="click" ? a.Y : 500;
                point=Policy.MapPoint(shot.Bounds,x,y);
                child=Win.WindowFromPoint(point);
                Policy.Require(Win.GetAncestor(child,2)==t.H && (t.Scope==Access.Browse || t.Editor(child)),
                    "Point outside the editable document. Try another point.");
                if(t.Scope==Access.Editor) {
                    Rectangle inner=Win.Area(child); inner.Inflate(-5,-5);
                    Policy.Require(inner.Contains(point),"Choose a point inside the document, away from edges.");
                }
            }
        }
        void Ready(CancellationToken cancel) {
            cancel.ThrowIfCancellationRequested();
            Policy.Require(Win.GetForegroundWindow()==t.H && Win.Pid(t.H)==t.Pid && Win.Area(t.H)==shot.Bounds,
                "Focus or geometry changed. Inspect the document before retrying.");
            Win.NoModifiers();
        }
        internal async Task<string> Execute(CancellationToken cancel) {
            cancel.ThrowIfCancellationRequested();
            shot.Recheck(a);
            Policy.Require(Win.SetForegroundWindow(t.H) || Win.GetForegroundWindow()==t.H,
                "Windows declined focus. Click the target and re-pin it.");
            await Task.Delay(170,cancel);
            Ready(cancel);
            Policy.Require(Win.Title(t.H)==shot.Title && t.Check()==shot.Bounds,"Target changed during activation.");
            if(a.Kind=="type" || a.Kind=="line") {
                Policy.Require(t.Editor(child) && Win.Focus(t.H)==child && Win.Caret(child)==caret && Win.EditorText(child)==before,
                    "Caret, focus or contents changed. Review again.");
                bool line=a.Kind=="line";
                string value=line ? "\r" : a.Text;
                for(int i=0;i<value.Length;) {
                    int n=Math.Min(12,value.Length-i);
                    if(char.IsHighSurrogate(value[i+n-1])) n--;
                    Ready(cancel);
                    Policy.Require(t.Editor(child) && Win.Focus(t.H)==child && Win.Caret(child)==caret+i,
                        "Typing stopped because the focus or caret changed. Check for partial input.");
                    Win.Send(Win.KeyBatch(value.Substring(i,n),line));
                    i+=n; await Task.Delay(20,cancel);
                }
                await Task.Delay(130,cancel);
                Ready(cancel);
                string after=Win.EditorText(child);
                string old=before.Replace("\r\n","\n").Replace('\r','\n');
                string fresh=after.Replace("\r\n","\n").Replace('\r','\n');
                string expected=line ? "\n" : value;
                int offset=Math.Min(caret,before.Length);
                int normalized=before.Substring(0,offset).Replace("\r\n","\n").Length;
                if((normalized<=old.Length && old.Insert(normalized,expected)==fresh) ||
                    (caret<=old.Length && old.Insert(caret,expected)==fresh)) return "Verified the exact insertion in the editor.";
                return "Input sent, but text could not be verified. Inspect it before doing anything else.";
            }
            Ready(cancel);
            Policy.Require(Win.WindowFromPoint(point)==child && (t.Scope==Access.Browse || t.Editor(child)),
                "The control changed. No input sent.");
            Win.Mouse(t.H,child,point,a.Kind);
            await Task.Delay(220,cancel);
            Ready(cancel);
            if(a.Kind=="click") return Win.Focus(t.H)==child ? "Click sent. Editor focus verified. Check the caret." : "Click sent. Check the caret and focus.";
            using(var result=new Shot(t))
                return Shot.Similar(shot.Image,result.Image,null) ? "Wheel sent. No visible change detected. You may be at the end." : "Wheel sent. The view changed. Check its position.";
        }
    }
}

using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Timer=System.Windows.Forms.Timer;

namespace Astra {
    internal static class Entry {
        [STAThread]
        public static int Main(string[] args) {
            try {
                Win.SetProcessDpiAwarenessContext(new IntPtr(-4));
                ServicePointManager.SecurityProtocol=SecurityProtocolType.SystemDefault;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
#if ASTRA_CHECKS
                if(args.Length==1 && args[0]=="--test") return Tests.Run();
                if(args.Length==1 && args[0]=="--check-models") return Tests.LiveModels();
                if(args.Length==1 && args[0]=="--test-pipe") return Tests.PipeProbe();
                return 2;
#else
                if(new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))
                    throw new InvalidOperationException("Run as a normal desktop user. Elevated mode is disabled.");
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                using(var app=new Desk()) Application.Run(app);
                return 0;
#endif
            } catch(Exception ex) {
                if(args.Length>0) Console.WriteLine("FAIL: "+ex);
                else MessageBox.Show(ex is InvalidOperationException ? ex.Message : "Astra stopped. Check for partial input. Restart as a standard user. "+ex.GetType().Name,"Astra");
                return 1;
            }
        }
    }

    internal class Surface : Form {
        internal static readonly Color Ink=Color.FromArgb(14,20,32), PanelBg=Color.FromArgb(27,38,56),
            Soft=Color.FromArgb(164,185,210),White=Color.FromArgb(240,246,255),Teal=Color.FromArgb(105,235,210),
            Rose=Color.FromArgb(255,137,163),Blue=Color.FromArgb(45,90,173);
        internal float scale;
        internal int Px(int x) { return (int)Math.Round(x*scale); }
        internal Font Face(float n,bool bold=false) {
            return new Font("Segoe UI",n*scale,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        }
        internal Surface(float ratio) {
            scale=ratio; BackColor=Ink; ForeColor=White; Font=Face(15);
            AutoScaleMode=AutoScaleMode.None; FormBorderStyle=FormBorderStyle.FixedSingle;
            StartPosition=FormStartPosition.Manual; MaximizeBox=false;
            DoubleBuffered=true;
        }
        internal T Place<T>(T c,int x,int y,int w,int h) where T:Control {
            c.SetBounds(Px(x),Px(y),Px(w),Px(h)); Controls.Add(c); return c;
        }
        internal Label LabelAt(string s,int x,int y,int w,int h,int sz,Color fg,bool bold=false) {
            return Place(new Label{Text=s,ForeColor=fg,AutoEllipsis=true,UseMnemonic=false,
                TextAlign=ContentAlignment.MiddleLeft,Font=Face(sz,bold)},x,y,w,h);
        }
        internal Button Btn(string s,int x,int y,int w,int h,Color bg,Color fg,Action action) {
            var b=Place(new Button{Text=s,FlatStyle=FlatStyle.Flat,BackColor=bg,ForeColor=fg,
                UseMnemonic=false,Font=Face(14,true),Cursor=Cursors.Hand},x,y,w,h);
            b.FlatAppearance.BorderSize=0;
            if(action!=null) b.Click+=(o,e)=>action();
            return b;
        }
        internal TextBox Box(int x,int y,int w,int h,bool multi) {
            return Place(new TextBox{Multiline=multi,BorderStyle=BorderStyle.FixedSingle,AutoSize=false,
                BackColor=PanelBg,ForeColor=White,Font=Face(16),ScrollBars=multi ? ScrollBars.Vertical : ScrollBars.None},x,y,w,h);
        }
    }
    internal sealed class PracticePad : Surface {
        internal TextBox Edit;
        internal PracticePad(float ratio,Rectangle rect) : base(ratio) {
            Bounds=rect; Text="Astra   /   Practice pad";
            LabelAt("PRACTICE    /    LOCAL ONLY",22,14,360,25,13,Teal,true);
            LabelAt("Try a command here",22,41,360,43,27,White,true);
            LabelAt("This scratchpad is discarded when closed.",22,86,405,27,15,Soft);
            Edit=Box(22,132,320,230,true);
            Edit.Size=new Size(ClientSize.Width-Px(44),ClientSize.Height-Px(168));
            Edit.Font=Face(20); Edit.BackColor=Color.FromArgb(237,242,249); Edit.ForeColor=Ink;
            Edit.AcceptsReturn=true; Edit.MaxLength=50000;
            ActiveControl=Edit; Shown+=(o,e)=>Edit.Focus();
        }
    }
    internal sealed class ModelsPanel : Surface {
        internal ComboBox Speech,Vision;
        internal ModelsPanel(float ratio,int voice,int ai,string health) : base(ratio) {
            Text="Astra Local   /   Models"; StartPosition=FormStartPosition.CenterParent;
            ClientSize=new Size(Px(492),Px(446)); MinimizeBox=false;
            LabelAt("Local engines",22,15,441,37,24,White,true);
            LabelAt("WHISPER    /    SPEECH",23,65,440,23,13,Teal,true);
            Speech=Place(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},24,94,444,32);
            Speech.Items.AddRange(new string[]{"Auto   ·   Prefer Small","Small   ·   Faster","Medium   ·   Try for Telugu accuracy"});
            Speech.SelectedIndex=voice;
            LabelAt("OLLAMA    /    LANGUAGE AND VISION",23,142,442,24,13,Teal,true);
            Vision=Place(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},24,172,444,32);
            Vision.Items.AddRange(new string[]{"Auto   ·   Prefer 4B","Qwen3-VL 4B   ·   Quality","Qwen3-VL 2B   ·   Speed"});
            Vision.SelectedIndex=ai;
            var details=Box(24,228,444,103,true); details.ReadOnly=true;details.Text=health;
            LabelAt("Only installed models work. Preferences last for this session.",23,336,450,30,14,Soft);
            Btn("Cancel",148,384,108,41,PanelBg,White,()=>DialogResult=DialogResult.Cancel);
            Btn("Use for this session",264,384,204,41,Teal,Ink,()=>DialogResult=DialogResult.OK);
        }
    }
    internal sealed class Desk : Surface {
        readonly Gate gate=new Gate();
        readonly Timer timer=new Timer{Interval=100};
        readonly Stopwatch elapsed=new Stopwatch(), liveClock=new Stopwatch(), armed=new Stopwatch();
        CancellationTokenSource run;
        PracticePad pad;
        Target target;
        Shot shot;
        Step marker;
        GuardedInput guarded;
        Label mode,scope,phase,viewText;
        PictureBox preview;
        Form zoomWindow;
        TextBox command,report;
        Button practice,pin,live,keys,record,convert,local,ask,approve,back;
        ComboBox language;
        CheckBox dry,attach;
        Mic mic;
        byte[] audio;
        bool streaming,sharing,busy,picking,killHotkey,pinHotkey,dialog,closing;
        int voicePref,visionPref;
        readonly Stopwatch waiting=new Stopwatch();
        int ticket;
        int ticks;
        static float ScaleForScreen() {
            var area=Screen.PrimaryScreen.WorkingArea;
            return Math.Min(1.3f,Math.Min((area.Height-55)/776f,(area.Width-46)/1000f));
        }
        internal Desk() : base(ScaleForScreen()) {
            Text="Astra   /   Local   /   0.3.1";
            ClientSize=new Size(Px(536),Px(772));
            var area=Screen.PrimaryScreen.WorkingArea;
            Location=new Point(area.Right-Width-10,area.Top+Math.Max(0,(area.Height-Height)/2));
            LabelAt("ASTRA",20,8,136,42,30,White,true);
            mode=LabelAt("LOCAL",157,16,100,27,12,Teal,true);
            keys=Btn("Models",267,15,87,34,PanelBg,White,ModelsDialog);
            Btn("Stop   Ctrl+Shift+F9",362,15,154,34,Rose,Ink,Stop);
            LabelAt("01    WINDOW",20,61,138,23,13,Teal,true);
            scope=LabelAt("No window selected",160,60,356,24,14,Soft);
            practice=Btn("Practice",20,91,118,36,PanelBg,White,Practice);
            pin=Btn("Pick in 3s   /   Ctrl+Alt+F8",146,91,222,36,PanelBg,White,Pick);
            live=Btn("Pause preview",376,91,140,36,PanelBg,White,Live);
            preview=Place(new PictureBox{BackColor=Color.FromArgb(6,11,20),SizeMode=PictureBoxSizeMode.Zoom,Cursor=Cursors.Hand},20,137,496,167);
            preview.Paint+=PaintFrame;
            preview.Click+=(o,e)=>Zoom();
            viewText=LabelAt("Choose Practice to start. Place windows side by side.",20,306,496,25,13,Soft);
            LabelAt("02    INSTRUCTION",20,341,168,25,13,Teal,true);
            language=Place(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Font=Face(14)},193,340,91,30);
            language.Items.AddRange(new string[]{"Auto","తెలుగు","English"});language.SelectedIndex=0;
            record=Btn("Record",293,335,93,34,PanelBg,White,Record);
            convert=Btn("Transcribe",394,335,122,34,Blue,White,()=>SendVoice());
            command=Box(20,378,496,57,true); command.MaxLength=1400;
            command.Text="type నమస్తే! Hello from Astra.";
            command.TextChanged+=(o,e)=>{if(sharing || gate.Pending!=null || marker!=null) Reset("Instruction changed. Review again.");};
            dry=Place(new CheckBox{Text="Dry run",Checked=true,Font=Face(14,true),ForeColor=White},20,442,96,31);
            attach=Place(new CheckBox{Text="Include one frame with Ask AI",Font=Face(14),ForeColor=Soft},127,442,380,31);
            dry.CheckedChanged+=(o,e)=>Reset("Mode changed. Review again.");
            attach.CheckedChanged+=(o,e)=>Reset("Frame preference changed. Review again.");
            local=Btn("Review quick command",20,478,244,43,PanelBg,White,Local);
            ask=Btn("Ask AI   /   local model",272,478,244,43,Blue,White,Ask);
            phase=LabelAt("03    REVIEW",20,532,496,25,13,Teal,true);
            report=Box(20,562,496,124,true);report.ReadOnly=true;report.Font=Face(15);
            back=Btn("Discard",20,698,130,46,PanelBg,White,Discard);
            approve=Btn("Nothing pending",158,698,358,46,Teal,Ink,null);
            approve.TabStop=false;
            approve.MouseClick+=(o,e)=>{if(e.Button==MouseButtons.Left) Confirm();};
            LabelAt("Esc stops here   •   Click the preview to inspect it   •   One step per approval",20,746,499,23,13,Soft);
            KeyPreview=true;
            KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;Stop();}};
            timer.Tick+=(o,e)=>Tick();
            Shown+=(o,e)=>{
                killHotkey=Win.RegisterHotKey(Handle,1,0x4006,0x78);
                pinHotkey=Win.RegisterHotKey(Handle,2,0x4003,0x77);
                if(!pinHotkey) pin.Text="Pick in 3 seconds";
                Note("READY",killHotkey ? "1. Click Practice and review the sample command.\r\n2. Dry run only previews. Turn it off and review again to enable input.\r\n3. Approve once with your mouse." :
                    "Ctrl+Shift+F9 is in use. Input disabled. Close the other shortcut owner and restart Astra.");
                RefreshButtons();timer.Start();
            };
            FormClosing+=(o,e)=>{closing=true;timer.Stop();Halt();if(pad!=null && !pad.IsDisposed) pad.Close();
                if(killHotkey) Win.UnregisterHotKey(Handle,1);if(pinHotkey) Win.UnregisterHotKey(Handle,2);
                };
            RefreshButtons();
        }
        protected override void WndProc(ref Message m) {
            if(m.Msg==0x312) {
                if((int)m.WParam==1) Stop();
                if((int)m.WParam==2 && !busy && !dialog && mic==null && audio==null) Pin(Win.GetForegroundWindow());
                return;
            }
            base.WndProc(ref m);
        }
        void Note(string label,string message) {
            phase.Text="03    "+label; report.Text=message; report.SelectionStart=0; report.ScrollToCaret();
        }
        void DropFrame() {
            marker=null; preview.Image=null;
            if(shot!=null) shot.Dispose(); shot=null; preview.Invalidate();
        }
        void ForgetAudio() {
            if(mic!=null) mic.Dispose(); mic=null;
            if(audio!=null) Array.Clear(audio,0,audio.Length); audio=null;
        }
        void InvalidateStep() {
            gate.Cancel();armed.Reset();marker=null;guarded=null;sharing=false;preview.Invalidate();
        }
        void Halt() {
            if(run!=null) run.Cancel();
            InvalidateStep(); ForgetAudio(); picking=streaming=false; target=null;DropFrame();
        }
        void Stop() {
            Halt(); if(zoomWindow!=null) zoomWindow.Close();
            command.Clear(); attach.Checked=false; dry.Checked=true;
            if(!closing) {
                Note("STOPPED","Microphone and preview off. Check for partial input. Completed actions remain. Dry run is on.");
                RefreshButtons();
            }
        }
        void Discard() {
            ForgetAudio(); picking=false;Reset("Discarded. No pending action. Press Stop to release the window.");
        }
        void Reset(string info) {
            InvalidateStep(); Note("REVIEW",info);RefreshButtons();
        }
        void Fail(Exception ex) {
            InvalidateStep(); streaming=false;picking=false;ForgetAudio();
            Note("PAUSED",ex is InvalidOperationException ? ex.Message :
                "Stopped safely ("+ex.GetType().Name+"). Check app access, input and window position. Nothing will retry.");
            RefreshButtons();
        }
        void RefreshButtons() {
            bool idle=!busy && mic==null && audio==null && !picking;
            bool pending=sharing || gate.Pending!=null;
            mode.Text="OFFLINE";
            scope.Text=target==null ? "No window selected" : target.App+"    /    "+
                (target.Scope==Access.Editor ? "Editor" : target.Scope==Access.Browse ? "Scroll only" : "View only");
            bool ready=idle && !pending;
            practice.Enabled=pin.Enabled=keys.Enabled=ready;
            live.Enabled=ready && target!=null;
            live.Text=streaming ? "Pause preview" : "Live preview";
            viewText.Text=shot==null ? "Choose Practice or pick a visible window. Keep them side by side." :
                (streaming ? "LIVE   /   Local preview, about 2 fps" : "FROZEN   /   Click to inspect before acting");
            back.Enabled=!busy;
            record.Enabled=mic!=null || ready;
            record.Text=mic!=null ? "Stop mic" : audio!=null ? "Held" : "Record";
            record.BackColor=mic==null ? PanelBg : Rose;record.ForeColor=mic==null ? White : Ink;
            language.Enabled=ready || audio!=null && !busy;
            convert.Enabled=audio!=null && !busy;
            command.ReadOnly=!idle;
            dry.Enabled=idle;attach.Enabled=idle;
            local.Enabled=ask.Enabled=ready;
            approve.Enabled=idle && pending && Policy.ValidTime(armed.Elapsed) && (sharing || !dry.Checked && killHotkey);
            approve.Text=sharing ? (attach.Checked ? "Run local AI with frame" : "Run local AI on text") :
                gate.Pending==null ? (busy ? "Working…" : "Nothing pending") : "Approve once   /   "+gate.Pending.Kind;
        }
        void Tick() {
            try {
                if(busy && !dialog && waiting.Elapsed.TotalSeconds>1) approve.Text="Working locally   /   "+(int)waiting.Elapsed.TotalSeconds+" s";
                if(picking && elapsed.Elapsed.TotalSeconds>=3) {picking=false;Pin(Win.GetForegroundWindow());return;}
                if(mic!=null) {
                    phase.Text="02    RECORDING LOCALLY     /     "+(20-(int)elapsed.Elapsed.TotalSeconds)+" s left";
                    if(elapsed.Elapsed.TotalSeconds>=20) Record();
                }
                if(armed.IsRunning) {
                    if(armed.Elapsed.TotalSeconds>=45) Reset("Review expired. Nothing executed. Review again.");
                    else if(!approve.Enabled) RefreshButtons();
                }
                if(streaming && !busy && !dialog && !picking && liveClock.ElapsedMilliseconds>=500) {
                    if(WindowState==FormWindowState.Minimized || ++ticks>=240) {
                        streaming=false;DropFrame();RefreshButtons();return;
                    }
                    GrabFrame();
                }
            } catch(Exception ex) {DropFrame();Fail(ex);}
        }
        void GrabFrame() {
            Policy.Require(target!=null,"Pick a window or start Practice first.");
            DropFrame(); shot=new Shot(target);preview.Image=shot.Image;liveClock.Restart();
        }
        void Live() {
            try {
                InvalidateStep(); streaming=!streaming;ticks=0;
                if(streaming) GrabFrame();
                RefreshButtons();
            } catch(Exception ex) {DropFrame();Fail(ex);}
        }
        void Practice() {
            try {
                Halt(); var screen=Screen.FromControl(this).WorkingArea;
                Location=new Point(screen.Right-Width-10,screen.Top+Math.Max(0,(screen.Height-Height)/2));
                var rect=new Rectangle(screen.Left+12,Top,Math.Min(Px(650),Left-screen.Left-36),Height);
                Policy.Require(rect.Width>=Px(380),"Move Astra to a wider display.");
                if(pad==null || pad.IsDisposed) {
                    pad=new PracticePad(scale,rect);
                    pad.FormClosed+=(o,e)=>{if(!closing && target!=null && target.PracticeEdit!=IntPtr.Zero) Stop();};
                }
                pad.WindowState=FormWindowState.Normal;pad.Bounds=rect;pad.Show();pad.Activate();pad.Edit.Focus();pad.Update();
                Pin(pad.Handle);
            } catch(Exception ex){Fail(ex);}
        }
        void Pick() {
            Halt(); picking=true; elapsed.Restart();
            Note("PICK A WINDOW","Switch to the desired window now. In three seconds its visible client area will be previewed locally.");
            RefreshButtons();
        }
        void Pin(IntPtr h) {
            try {
                Halt();bool practiceOpen=pad!=null && !pad.IsDisposed;
                target=new Target(h,practiceOpen ? pad.Handle : IntPtr.Zero,practiceOpen ? pad.Edit.Handle : IntPtr.Zero);
                streaming=true;ticks=0;GrabFrame();
                Note("WINDOW SELECTED","Preview stays on this PC. Use a local command or review a single AI request. Keep confidential information off screen.");
                RefreshButtons();
            } catch(Exception ex){Fail(ex);}
        }
        async void ModelsDialog() {
            Halt(); var token=Begin();Note("CHECKING MODELS","Checking files and local Ollama. No image or audio is used.");
            try {
                string health="Whisper files   ·   Small "+(Services.VoiceInstalled(Services.Small)?"found":"missing")+
                    "   /   Medium "+(Services.VoiceInstalled(Services.Medium)?"found":"missing")+"\r\n";
                try {
                    var list=await Services.Models(token);
                    health+="Ollama   ·   4B "+(list.Contains(Services.Quality)?"found":"missing")+
                        "   /   2B "+(list.Contains(Services.Fast)?"found":"missing");
                } catch(Exception) {health+="Ollama offline or unresponsive.";}
                token.ThrowIfCancellationRequested();
                health+="\r\nUse Setup-Voice.cmd or Setup-Vision.cmd if needed.";
                dialog=true;
                using(var f=new ModelsPanel(scale,voicePref,visionPref,health)) {
                    if(f.ShowDialog(this)==DialogResult.OK && !token.IsCancellationRequested) {
                        voicePref=f.Speech.SelectedIndex;visionPref=f.Vision.SelectedIndex;
                    }
                }
                if(!token.IsCancellationRequested) Note("LOCAL MODE",health+"\r\nPick a window again when ready.");
            } catch(OperationCanceledException) {} catch(Exception ex){if(!token.IsCancellationRequested)Fail(ex);}
            finally {dialog=false;End();}
        }
        void PaintFrame(object sender,PaintEventArgs e) {
            var box=preview.ClientRectangle;
            if(shot==null) {
                using(var font=Face(18,true)) TextRenderer.DrawText(e.Graphics,"Local preview is off",font,box,Soft,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
            } else if(marker!=null) DrawMark(e.Graphics,box,shot.Image,marker);
        }
        static void DrawMark(Graphics g,Rectangle box,Image img,Step a) {
            double z=Math.Min(box.Width/(double)img.Width,box.Height/(double)img.Height);
            int w=(int)(img.Width*z),h=(int)(img.Height*z);
            if(w<1 || h<1) return;
            var p=Policy.MapPoint(new Rectangle((box.Width-w)/2,(box.Height-h)/2,w,h),a.X,a.Y);
            using(var pen=new Pen(Color.DeepPink,3)) {g.DrawEllipse(pen,p.X-10,p.Y-10,20,20);g.DrawLine(pen,p.X-4,p.Y,p.X+4,p.Y);g.DrawLine(pen,p.X,p.Y-4,p.X,p.Y+4);}
        }
        void Zoom() {
            if(shot==null || mic!=null || busy) return;
            streaming=false;RefreshButtons(); dialog=true;
            using(var img=(Bitmap)shot.Image.Clone())
            using(var f=new Form{Text="Astra   /   Frozen preview   /   Close to return",StartPosition=FormStartPosition.CenterScreen,BackColor=Ink}) {
                var screen=Screen.FromControl(this).WorkingArea;
                f.ClientSize=new Size(Math.Min(screen.Width-80,img.Width+40),Math.Min(screen.Height-80,img.Height+40));
                var pic=new PictureBox{Dock=DockStyle.Fill,Image=img,SizeMode=PictureBoxSizeMode.Zoom};
                pic.Paint+=(o,e)=>{if(marker!=null) DrawMark(e.Graphics,pic.ClientRectangle,img,marker);};
                f.Controls.Add(pic);zoomWindow=f;f.ShowDialog(this);zoomWindow=null;
            }
            dialog=false;
        }
        void Record() {
            try {
                if(mic==null) {
                    Policy.Require(Services.VoiceInstalled(Services.SelectVoice(voicePref)),"Run Setup-Voice.cmd or choose an installed model in Models. You can still type commands.");
                    streaming=false;InvalidateStep(); mic=new Mic();elapsed.Restart();
                    Note("RECORDING LOCALLY","Speak for up to 20 seconds. Stop mic holds the clip locally. Discard deletes it.");
                } else {
                    audio=mic.Finish();mic=null;
                    Note("AUDIO READY",String.Format("{0:F1} seconds in memory. Transcribe runs Whisper here and replaces the command. Discard cancels.",(audio.Length-44)/32000.0));
                }
                RefreshButtons();
            } catch(Exception ex){Fail(ex);}
        }
        CancellationToken Begin() {
            busy=true;waiting.Restart();streaming=false;run=new CancellationTokenSource();RefreshButtons();return run.Token;
        }
        void End() {
            busy=false;waiting.Reset();run.Dispose();run=null;if(!closing) RefreshButtons();
        }
        async void SendVoice() {
            var token=Begin();
            try {
                var sw=Stopwatch.StartNew();Note("TRANSCRIBING","Whisper is transcribing on this PC. Review the result before using it.");
                string text=await Services.Transcribe(Services.SelectVoice(voicePref),audio,new[]{"auto","te","en"}[language.SelectedIndex],token);
                token.ThrowIfCancellationRequested();
                command.Text=text;Note("TRANSCRIPT    /    "+sw.ElapsedMilliseconds+" ms","Check the transcription and correct names, numbers and script. Choose local review or Ask AI.");
            } catch(OperationCanceledException) {} catch(Exception ex){if(!token.IsCancellationRequested)Fail(ex);}
            finally {ForgetAudio();End();}
        }
        void Local() {
            try {
                InvalidateStep();streaming=false;
                Step a=Policy.Local(command.Text);
                if(!a.Launch) GrabFrame(); else DropFrame();
                ShowStep(a,"LOCAL");
            } catch(Exception ex){Fail(ex);}
        }
        void Ask() {
            try {
                InvalidateStep();streaming=false;

                Policy.Require(command.Text.Trim()!="" && command.Text.Length<=1400,"Enter a short instruction.");
                if(attach.Checked || target!=null) GrabFrame(); else DropFrame();
                sharing=true;armed.Restart();
                Note("REVIEW LOCAL REQUEST",attach.Checked ?
                    "Local Qwen will receive the instruction, target category and one frozen frame. Enlarge the preview before confirming. Avoid sensitive information." :
                    "Local Qwen will receive the instruction and target category only. No screenshot. Use quick commands for the fastest response.");
                RefreshButtons();
            } catch(Exception ex){Fail(ex);}
        }
        void ShowStep(Step a,string origin) {
            Access scopeNow=target==null ? Access.None : target.Scope;
            Policy.Check(a,scopeNow,shot!=null);
            if(a.Kind=="click" || a.Kind=="point") marker=a;
            preview.Invalidate();
            if(a.Passive) {Note(origin+"    /    GUIDANCE ONLY",a.Explain());RefreshButtons();return;}
            if(!a.Launch) {
                shot.Recheck(a);
                guarded=new GuardedInput(shot,a);
            }
            if(dry.Checked || !killHotkey) {
                Note("PREVIEW ONLY    /    "+a.Kind.ToUpperInvariant(),a.Explain()+"\r\n"+(killHotkey ? "Dry run is on. Turn it off and review again to act." : "Stop shortcut unavailable. Execution disabled."));
                guarded=null;
            } else {
                gate.Arm(a,scopeNow,shot!=null);ticket=gate.Epoch;armed.Restart();
                Note(origin+"    /    "+(a.Launch ? "WINDOWS" : target.App)+"    /    APPROVE WITHIN 45 s",a.Explain());
            }
            RefreshButtons();
        }
        async void Confirm() {
            if(busy || !approve.Enabled || !Policy.ValidTime(armed.Elapsed) || dialog) return;
            bool share=sharing; var age=armed.Elapsed;armed.Reset();sharing=false;
            var token=Begin();
            try {
                if(share) {
                    var sw=Stopwatch.StartNew();Note("ASKING LOCAL AI","First use can take a while on CPU. Stop cancels this request. No desktop action is authorised.");
                    var available=await Services.Models(token);
                    token.ThrowIfCancellationRequested();
                    var engine=Services.ChooseModel(available,visionPref);
                    Step plan=await Services.Plan(engine,command.Text,target==null ? Access.None : target.Scope,
                        attach.Checked ? shot.Png() : null,token);
                    token.ThrowIfCancellationRequested();
                    ShowStep(plan,"AI "+(int)sw.Elapsed.TotalSeconds+" s");
                } else {
                    var a=gate.Take(ticket,age,dry.Checked || !killHotkey);
                    var work=guarded;guarded=null;
                    Note("ACTING","Release the mouse and keyboard. Ctrl+Shift+F9 stops remaining work.");
                    await Task.Delay(320,token);token.ThrowIfCancellationRequested();
                    Policy.Require(Win.GetForegroundWindow()==Handle,"Focus left Astra. No input sent. Review again.");
                    string result;
                    if(a.Launch) {
                        Win.NoModifiers();
                        using(Process proc=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,
                            a.Kind=="notepad" ? "notepad.exe" : "calc.exe")){UseShellExecute=false})) {}
                        result="Launch requested. Arrange the app beside Astra and pin it with Ctrl+Alt+F8.";
                    } else result=await work.Execute(token);
                    token.ThrowIfCancellationRequested();
                    DropFrame();
                    if(!a.Launch) {
                        try {GrabFrame();} catch {result+=" Preview unavailable. Check the target directly.";}
                    }
                    Note("RESULT",result);
                }
            } catch(OperationCanceledException) {} catch(Exception ex) {if(!token.IsCancellationRequested)Fail(ex);}
            finally {End();}
        }
    }
}

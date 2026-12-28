using System;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Runtime.InteropServices;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace Astra {
    // No driver input, screen capture, network access or microphone required.
    internal static class Tests {
        // Only for a hidden TextBox created here. No global SendInput or system cursor.
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr hwnd,uint msg,IntPtr w,IntPtr l);
        static int passed;
        static void Test(string name,bool ok) {
            if(!ok) throw new Exception(name);
            passed++; Console.WriteLine("PASS  "+name);
        }
        static void Block(string name,Action action) {
            try {action();} catch(InvalidOperationException){Test(name,true);return;}
            throw new Exception("Should have blocked: "+name);
        }
        static Map Response(string json) {
            return new Map{{"done",true},{"done_reason","stop"},{"message",new Map{{"role","assistant"},{"content",json}}}};
        }
        static string StepJson(string k,string s,int x=0,int y=0) {
            return Policy.Json().Serialize(new{kind=k,text=s,x=x,y=y});
        }
        static void Validate(Step a) { Policy.Check(a,Access.Editor,true); }
        static void CheckGate() {
            var g=new Gate();
            TimeSpan age=TimeSpan.FromSeconds(2);
            Step a=Policy.Local("type Hello");
            g.Arm(a,Access.Editor,true);
            int id=g.Epoch;
            Test("Single-use approval",g.Take(id,age,false)==a);
            Block("No replay",()=>g.Take(id,age,false));
            g.Arm(a,Access.Editor,true);
            Block("Dry run cannot execute",()=>g.Take(g.Epoch,age,true));
            g.Arm(a,Access.Editor,true);
            Block("Expired approval",()=>g.Take(g.Epoch,TimeSpan.FromSeconds(45),false));
            g.Arm(a,Access.Editor,true);
            Block("Fast accidental approval",()=>g.Take(g.Epoch,TimeSpan.FromMilliseconds(500),false));
            g.Arm(a,Access.Editor,true);id=g.Epoch;g.Cancel();
            Block("Stop cancels approval",()=>g.Take(id,age,false));
            g.Arm(a,Access.Editor,true);id=g.Epoch;g.Arm(new Step("line"),Access.Editor,true);
            Block("Old ticket after changing instruction",()=>g.Take(id,age,false));
            Block("Advice cannot execute",()=>g.Arm(new Step("answer","Help"),Access.View,false));
        }
        static void CheckRules() {
            var s=Policy.Local("టైప్ చేయి నమస్తే Astra!"); Validate(s);
            Test("Telugu with mixed dictation",s.Text=="నమస్తే Astra!");
            Test("Indian speech command",Policy.Local("Notepad ఓపెన్ చేయి.").Kind=="notepad");
            Test("English commands",Policy.Local("OPEN CALCULATOR.").Kind=="calculator" && Policy.Local("new line").Kind=="line");
            Test("Click in editor",Policy.Local("మధ్యలో క్లిక్ చేయి").X==500);
            Test("No shortcuts in literal text",Policy.Local("type ^c + % {ENTER}").Text=="^c + % {ENTER}");
            Validate(new Step("type","నమస్కారం 🌿")); Test("Unicode surrogate pairs",true);
            Block("Reject two lines at parsing",()=>Policy.Local("open\nnotepad"));
            Block("Reject a pasted multiline instruction",()=>Policy.Local("type\r\nHello"));
            Block("Block Unicode line breaks",()=>Policy.Local("open\u2028notepad"));
            Block("No empty command",()=>Policy.Local("   "));
            Block("No oversized command",()=>Policy.Local(new string('x',1401)));
            Test("Romanised calculator",Policy.Local("Calculator open cheyyi").Kind=="calculator");
            Test("Romanised new line",Policy.Local("kotta line").Kind=="line");
            Test("Keep a Telugu instruction literal",Policy.Local("type కొత్త లైన్").Text=="కొత్త లైన్");
            Test("Exact approval boundaries",Policy.ValidTime(TimeSpan.FromMilliseconds(650)) &&
                !Policy.ValidTime(TimeSpan.FromMilliseconds(649)) && !Policy.ValidTime(TimeSpan.FromSeconds(45)));
            Block("No shell",()=>Policy.Local("start cmd.exe"));
            Block("No arbitrary key combinations",()=>Validate(new Step("hotkey","win+r")));
            Block("No remote submit action",()=>Validate(new Step("submit")));
            Block("No multiline payload",()=>Validate(new Step("type","x\nsubmit")));
            Block("Hidden directional text",()=>Validate(new Step("type","x\u202ey")));
            Block("No invisible-only payload",()=>Validate(new Step("type","\u200d")));
            Validate(new Step("type",new string('a',320))); Test("Accept 320 UTF-16 units",true);
            Block("No long injection",()=>Validate(new Step("type",new string('a',321))));
            Block("No typing into browser",()=>Policy.Check(s,Access.Browse,true));
            Block("No typing into unknown app",()=>Policy.Check(s,Access.View,true));
            Block("No click in browser",()=>Policy.Check(new Step("click","",22,33),Access.Browse,true));
            Block("No scrolling outside supported apps",()=>Policy.Check(new Step("up"),Access.View,true));
            Policy.Check(new Step("down"),Access.Browse,true);Test("Reviewed browser wheel allowed",true);
            Block("No point without screenshot",()=>Policy.Check(new Step("point","here",22,8),Access.View,false));
            Block("No click beyond edge",()=>Validate(new Step("click","",1000,0)));
            Block("No malformed payload",()=>Validate(new Step("line","other")));
            Test("Negative monitor offset mapping",Policy.MapPoint(new Rectangle(-200,5,200,60),999,999)==new Point(-1,64));
        }
        static void CheckServices() {
            var data=Mic.Wav(new byte[32000]);
            Test("One second of 16 kHz mono audio",data.Length==32044 && BitConverter.ToInt32(data,24)==16000 &&
                BitConverter.ToInt32(data,40)==32000 && Encoding.ASCII.GetString(data,0,4)=="RIFF");
            Test("Silent recording blocked",!Services.Signal(data));
            for(int i=50;i<2000;i++) data[i]=40;
            Test("Audible recording accepted",Services.Signal(data));
            Test("Local endpoint only",new Uri(Services.Root).IsLoopback && !Services.LocalHandler.UseProxy && !Services.LocalHandler.AllowAutoRedirect);
            Test("Prefer installed 4B model",Services.ChooseModel(new[]{Services.Fast,Services.Quality},0)==Services.Quality);
            Test("Use installed 2B model",Services.ChooseModel(new[]{Services.Fast},0)==Services.Fast);
            Block("No implicit cloud fallback",()=>Services.ChooseModel(new[]{"qwen3-vl:4b-cloud"},0));
            Block("No fallback to unrequested model",()=>Services.ChooseModel(new[]{Services.Fast},1));
            Block("Reject remote model name",()=>Services.Body("remote-cloud","now",Access.View,null));
            Test("Whisper Telugu language lock",Services.VoiceArgs(Services.Medium,"te").Contains("-l te "));
            Block("Unknown voice file",()=>Services.VoiceArgs("etc","en"));
            Block("Voice arguments allow only language names",()=>Services.VoiceArgs(Services.Small,"te -x"));
            Test("Normalise transcript",Services.Transcript(" Hello\r\nనమస్తే ")=="Hello నమస్తే");
            Block("Ignore silent transcript",()=>Services.Transcript(" [BLANK_AUDIO] "));
            Block("Ignore invalid encoding",()=>Services.Transcript("a\uFFFD"));
            Test("Telugu suffix dictation",Policy.Local("రేపు మీటింగ్ ఉంది అని టైప్ చేయి.").Text=="రేపు మీటింగ్ ఉంది");
            Test("Transliterated quick command",Policy.Local("Notepad open cheyyi").Kind=="notepad");
            string body=Services.Body(Services.Fast,"ఏముంది?",Access.View,null);
            var b=(Map)Policy.Json().DeserializeObject(body);
            Test("Text only, no tools",!body.Contains("\"images\"") && !b.ContainsKey("tools") && (bool)b["stream"]==false);
            string visual=Services.Body(Services.Quality,"test",Access.Editor,new byte[]{1,2,3});
            Test("Frame and schema",visual.Contains("AQID") && visual.Contains("\"format\"") && visual.Contains("\"images\""));
            var a=Services.Parse(Response(StepJson("point","ఇక్కడ",21,300)),Access.View,true);
            Test("Decode model advice",a.Passive && a.X==21 && a.Text=="ఇక్కడ");
            Test("Decode typed step",Services.Parse(Response(StepJson("type","తెలుగు")),Access.Editor,false).Text=="తెలుగు");
            Block("Model cannot launch apps",()=>Services.Parse(Response(StepJson("notepad","")),Access.Editor,true));
            Block("Model cannot propose extra fields",()=>Policy.Decode("{\"kind\":\"line\",\"text\":\"\",\"x\":0,\"y\":0,\"script\":true}"));
            Block("Reject numeric strings",()=>Policy.Decode("{\"kind\":\"line\",\"text\":\"\",\"x\":\"0\",\"y\":0}"));
            Block("Ignore incomplete response",()=>Services.Parse(new Map{{"status","incomplete"}},Access.Editor,true));
            Block("Reject model click without frame",()=>Services.Parse(Response(StepJson("click","",1,1)),Access.Editor,false));
            Map wrong=Response(StepJson("type","test"));wrong["done_reason"]="length";
            Block("Reject truncated generation",()=>Services.Parse(wrong,Access.Editor,true));
            Map tool=Response(StepJson("type","test"));((Map)tool["message"])["tool_calls"]=new object[0];
            Block("Ignore tool calls",()=>Services.Parse(tool,Access.Editor,true));
            Block("Reject multi-action output",()=>Services.Parse(Response("[]"),Access.Editor,true));
            Test("Voice pipe can stream WAV bytes and receive Telugu without files",
                Services.RunPipe(Application.ExecutablePath,"--test-pipe",data,System.Threading.CancellationToken.None,8000)=="తెలుగు Hello");
            var ct=new System.Threading.CancellationToken(true);
            try {Services.RunPipe(Application.ExecutablePath,"--test-pipe",data,ct,1000);Test("Cancelled pipe",false);}
            catch(OperationCanceledException){Test("Cancel before starting transcription",true);}
        }
        internal static int PipeProbe() {
            using(var m=new MemoryStream()) {
                Console.OpenStandardInput().CopyTo(m);
                if(m.Length!=32044 || m.ToArray()[65]!=40 || Encoding.ASCII.GetString(m.ToArray(),0,4)!="RIFF") return 2;
                var text=Encoding.UTF8.GetBytes("తెలుగు Hello\n");
                var stream=Console.OpenStandardOutput();stream.Write(text,0,text.Length);stream.Flush();return 0;
            }
        }
        internal static int LiveModels() {
            bool ok=true;
            var token=System.Threading.CancellationToken.None;
            string model=Services.SelectVoice(0);
            try {
                if(!Services.VoiceInstalled(model)) throw new InvalidOperationException("Missing Whisper files. Run Setup-Voice.cmd.");
                string arg=Services.VoiceArgs(model,"en");
                try {
                    Services.RunPipe(Services.Cli,arg,Mic.Wav(new byte[64000]),token,90000);
                } catch(InvalidOperationException e) {
                    if(!e.Message.StartsWith("No clear transcript")) throw;
                }
                Console.WriteLine("Whisper loaded and exited successfully with synthetic silence. Test real speech separately.");
            } catch(Exception ex){Console.WriteLine("VOICE: "+ex.Message);ok=false;}
            try {
                string id=Services.ChooseModel(Services.Models(token).GetAwaiter().GetResult(),0);
                Console.WriteLine("Checking "+id+" with an artificial image. The first load may take a minute.");
                using(var img=new Bitmap(410,210)) using(var g=Graphics.FromImage(img))
                using(var font=new Font("Arial",40)) using(var buffer=new MemoryStream()) {
                    g.Clear(Color.White);g.DrawString("MANGO 472",font,Brushes.Black,18,60);
                    img.Save(buffer,System.Drawing.Imaging.ImageFormat.Png);
                    Step reply=Services.Plan(id,"Read both words or numbers in the image. Use answer.",Access.View,buffer.ToArray(),token).GetAwaiter().GetResult();
                    Policy.Require(reply.Kind=="answer" && reply.Text.ToLowerInvariant().Contains("mango") && reply.Text.Contains("472"),
                        "Model replied but misread the sample. Try 4B and inspect responses carefully.");
                }
                Console.WriteLine("PASS  Local model correctly read MANGO 472.");
            }catch(Exception ex){Console.WriteLine("VISION: "+ex.Message);ok=false;}
            Console.WriteLine(ok ? "Local model checks passed. Test the mic and Practice next." : "Some engines need attention. Quick commands still work.");
            return ok ? 0 : 1;
        }
        static void CheckWindows() {
            Test("Windows x64 INPUT layout",IntPtr.Size==8 && Marshal.SizeOf(typeof(Win.Input))==40);
            var batch=Win.KeyBatch("తA",false);
            Test("Unicode down and up pairs",batch.Length==4 && batch[0].scan=='త' && batch[3].keyFlags==6 && batch[0].vk==0);
            Test("Enter is a separate key",Win.KeyBatch("\r",true)[0].vk==13);
            using(var a=new Bitmap(200,160)) using(var b=new Bitmap(200,160)) {
                Test("Same frame",Shot.Similar(a,b,null));
                b.SetPixel(20,20,Color.White);
                Test("Allow small caret difference",Shot.Similar(a,b,null));
                Test("Detect change under pointer",!Shot.Similar(a,b,new Point(21,20)));
                using(var g=Graphics.FromImage(b))g.FillRectangle(Brushes.Red,5,5,15,15);
                Test("Reject changed frame",!Shot.Similar(a,b,null));
            }
            using(var edit=new TextBox{Multiline=true,Text="Test నమస్తే"}) {
                edit.Select(edit.TextLength,0);
                Test("Win32 readback in private test control",Win.EditorText(edit.Handle)==edit.Text);
                Test("Caret readback",Win.Caret(edit.Handle)==edit.TextLength);
                edit.Select(1,2);
                Block("No selection overwrite",()=>Win.Caret(edit.Handle));
                edit.Clear();
                var insert=Policy.Local("type నమస్తే! Hello from Astra.");
                var gate=new Gate();
                gate.Arm(insert,Access.Editor,true);
                var approved=gate.Take(gate.Epoch,TimeSpan.FromSeconds(1),false);
                foreach(var key in Win.KeyBatch(approved.Text,false)) {
                    if(key.keyFlags==4) SendMessage(edit.Handle,0x102,(IntPtr)(int)key.scan,(IntPtr)1);
                }
                Test("Mixed-script insertion into a private Win32 editor",Win.EditorText(edit.Handle)==approved.Text);
                Test("Insertion caret advances",Win.Caret(edit.Handle)==approved.Text.Length);
            }
            using(var desk=new Desk()) using(var pad=new PracticePad(1,new Rectangle(0,0,484,630)))
            using(var keys=new ModelsPanel(1,0,0,"test")) {
                Test("Build all three desktop forms",desk.Controls.Count>=15 && pad.Edit.Text=="" && keys.Speech.Items.Count==3 && keys.Vision.Items.Count==3);
                using(var bmp=new Bitmap(desk.Width,desk.Height)){
                    desk.DrawToBitmap(bmp,new Rectangle(Point.Empty,bmp.Size));
                    bool layout=true;
                    foreach(Control c in desk.Controls) {
                        if(!desk.ClientRectangle.Contains(c.Bounds)) layout=false;
                        c.DrawToBitmap(bmp,c.Bounds);
                    }
                    Test("Render desktop controls without capturing user's screen",bmp.Width>300 && layout);
                    bool simulation=false, noImage=false;
                    foreach(Control c in desk.Controls) {
                        var box=c as CheckBox;
                        if(box==null) continue;
                        if(box.Text=="Dry run") simulation=box.Checked;
                        else if(box.Text.StartsWith("Include")) noImage=!box.Checked;
                    }
                    Test("Dry run enabled and frame attachment off at startup",simulation && noImage);
                }
            }
        }
        internal static int Run() {
            CheckGate();CheckRules();CheckServices();CheckWindows();
            Console.WriteLine("\r\n"+passed+" offline checks passed. Live input, microphone and model accuracy require manual tests.");
            return 0;
        }
    }
}

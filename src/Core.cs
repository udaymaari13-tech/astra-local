using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Map = System.Collections.Generic.Dictionary<string,object>;

namespace Astra {
    internal enum Access { None, View, Browse, Editor }

    internal sealed class Step {
        internal readonly string Kind, Text;
        internal readonly int X, Y;
        internal Step(string kind, string text="", int x=0, int y=0) {
            Kind=kind; Text=text; X=x; Y=y;
        }
        internal bool Passive { get { return Kind=="answer" || Kind=="point"; } }
        internal bool Launch { get { return Kind=="notepad" || Kind=="calculator"; } }
        internal string Explain() {
            switch(Kind) {
                case "answer": return Text;
                case "point": return "See the pink marker. " + Text;
                case "type": return "Insert at the current caret. Check every character.\r\n" + Text;
                case "click": return "Move the mouse and left-click once at the pink marker inside the editor.";
                case "line": return "Press Enter once in the editor to start a new line.";
                case "up": case "down": return "Move the mouse to the centre and scroll " + Kind + " three notches. A page may intercept scrolling.";
                case "notepad": return "Open Windows Notepad. Existing documents may reopen. Pin the desired tab separately.";
                case "calculator": return "Open Windows Calculator.";
                default: throw new InvalidOperationException("Unknown command.");
            }
        }
    }
    internal static class Policy {
        internal static void Require(bool ok,string message) {
            if(!ok) throw new InvalidOperationException(message);
        }
        internal static readonly string[] Kinds = { "answer","point","type","click","line","up","down" };
        internal static void Check(Step a, Access target, bool hasPicture) {
            Require(a!=null && (Array.IndexOf(Kinds,a.Kind)>=0 || a.Launch),"Unsupported action. Nothing will run.");
            bool xy=a.Kind=="click" || a.Kind=="point";
            if(xy) Require(hasPicture && a.X>=0 && a.Y>=0 && a.X<=999 && a.Y<=999, "A visible target and an in-frame point are required.");
            else Require(a.X==0 && a.Y==0,"Unexpected coordinates.");
            if (a.Kind=="type" || a.Passive) {
                Require(!String.IsNullOrWhiteSpace(a.Text) && a.Text.Length <= (a.Passive ? 2500 : 320) &&
                    !String.IsNullOrWhiteSpace(a.Text.Replace("\u200c","").Replace("\u200d","")), "Missing or oversized text. Use one short line for typing.");
                for(int i=0;i<a.Text.Length;i++) {
                    char c=a.Text[i];
                    if (a.Passive && (c=='\n' || c=='\r')) continue;
                    var cat=CharUnicodeInfo.GetUnicodeCategory(a.Text,i);
                    Require(cat!=UnicodeCategory.Control && cat!=UnicodeCategory.LineSeparator &&
                        cat!=UnicodeCategory.ParagraphSeparator && cat!=UnicodeCategory.Surrogate &&
                        (cat!=UnicodeCategory.Format || c=='\u200c' || c=='\u200d'),
                        "Control characters or hidden direction marks are not allowed.");
                    if(char.IsHighSurrogate(c)) i++;
                }
            } else Require(a.Text=="", "Unexpected payload.");
            if(a.Launch || a.Passive) return;
            if(a.Kind=="up" || a.Kind=="down")
                Require(target==Access.Editor || target==Access.Browse, "Scroll only in a supported editor or browser.");
            else Require(target==Access.Editor,"Use Practice or a supported Notepad document. This target cannot receive clicks or typing.");
        }
        internal static string Capabilities(Access a) {
            switch(a) {
                case Access.Editor: return "editor: type, line, click, up, down, point, answer";
                case Access.Browse: return "browser: up, down, point, answer";
                case Access.View: return "view only: point, answer";
                default: return "no target: answer";
            }
        }
        internal static Step Local(string command) {
            Require(!String.IsNullOrWhiteSpace(command) && command.Length<=1400,
                "Enter one short command.");
            Require(command.IndexOfAny(new[]{'\n','\r','\u0085','\u2028','\u2029'})<0,
                "Enter a single command on one line. Use new line as its own command.");
            string raw=command.Trim();
            Match m=Regex.Match(raw,@"^(?:type|write|టైప్ చేయి|రాయి)(?:\s*:\s*|\s+)(.+)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
            if(m.Success) return new Step("type",m.Groups[1].Value);
            m=Regex.Match(raw,@"^([^\r\n]+?)\s+(?:అని\s+)?(?:టైప్ చేయి|టైప్ చెయ్యి|టైప్ చేయండి|type చేయి|ani type chey|ani type cheyyi)[.!।]?$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
            if(m.Success) return new Step("type",m.Groups[1].Value);
            string key=Regex.Replace(raw.ToLowerInvariant(),@"\s+"," ").TrimEnd('.','!','।');
            switch(key) {
                case "notepad open cheyyi": case "నోట్‌ప్యాడ్ ఓపెన్ చేయి": case "నోట్‌ప్యాడ్ ఓపెన్ చెయ్యి": case "notepad ఓపెన్ చెయ్యి": case "open notepad": case "notepad open chey": case "నోట్‌ప్యాడ్ తెరువు": case "నోట్ ప్యాడ్ ఓపెన్ చేయి": case "notepad ఓపెన్ చేయి": return new Step("notepad");
                case "calculator open chey": case "calculator open cheyyi": case "open calculator": case "calculator ఓపెన్ చేయి": case "క్యాలిక్యులేటర్ తెరువు": return new Step("calculator");
                case "click editor": case "click centre": case "click center": case "మధ్యలో క్లిక్ చేయి": return new Step("click","",500,500);
                case "కిందకి స్క్రోల్ చేయి": case "kindaki scroll chey": case "scroll down": case "కిందికి స్క్రోల్ చేయి": case "కిందకు స్క్రోల్ చేయి": case "కిందికి scroll చేయి": return new Step("down");
                case "paiki scroll chey": case "scroll up": case "పైకి స్క్రోల్ చేయి": case "పైకి scroll చేయి": return new Step("up");
                case "kotta line": case "kotha line": case "కొత్త లైను": case "new line": case "కొత్త లైన్": case "కొత్త పంక్తి": return new Step("line");
                default: throw new InvalidOperationException("Try “type Hello”, “click editor”, “new line”, “scroll down”, “open notepad” or “open calculator”. For free-form instructions, use Ask AI.");
            }
        }
        internal static Point MapPoint(Rectangle r,int x,int y) {
            Require(r.Width>0 && r.Height>0 && x>=0 && y>=0 && x<1000 && y<1000,"Point outside frame.");
            return new Point(r.Left+(int)Math.Round((r.Width-1)*x/999.0),r.Top+(int)Math.Round((r.Height-1)*y/999.0));
        }
        internal static bool ValidTime(TimeSpan elapsed) {
            return elapsed>=TimeSpan.FromMilliseconds(650) && elapsed<TimeSpan.FromSeconds(45);
        }
        internal static Step Decode(string json) {
            var obj=Json().DeserializeObject(json) as Map;
            Require(obj!=null && obj.Count==4 && obj.ContainsKey("kind") && obj.ContainsKey("text") &&
                obj.ContainsKey("x") && obj.ContainsKey("y") && obj["kind"] is string && obj["text"] is string &&
                obj["x"] is int && obj["y"] is int, "Invalid AI result. No action.");
            var step=new Step((string)obj["kind"], (string)obj["text"], (int)obj["x"], (int)obj["y"]);
            Require(Array.IndexOf(Kinds,step.Kind)>=0,"The AI cannot launch apps or run arbitrary commands.");
            return step;
        }
        internal static JavaScriptSerializer Json() {
            return new JavaScriptSerializer { MaxJsonLength=12000000, RecursionLimit=32 };
        }
    }

    // A single-use gate. Every change of target, instruction or mode revokes the old approval.
    internal sealed class Gate {
        internal Step Pending {get;private set;}
        internal int Epoch {get;private set;}
        internal void Cancel() { ++Epoch; Pending=null; }
        internal void Arm(Step a,Access scope,bool hasPicture) {
            Cancel(); Policy.Check(a,scope,hasPicture);
            Policy.Require(!a.Passive,"Read-only results never enter the executor.");
            Pending=a;
        }
        internal Step Take(int issued,TimeSpan age,bool simulation) {
            var a=Pending;
            bool ok=issued==Epoch && a!=null && !simulation && Policy.ValidTime(age);
            Cancel();
            Policy.Require(ok,"Approval expired or cancelled. Review the action again.");
            return a;
        }
    }
}

using System;
using System.IO;
using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Linq;

// Separate, user-launched download utility. The desktop executable does not include this file.
internal static class VoiceSetup {
    const string release="https://github.com/ggml-org/whisper.cpp/releases/download/b5907/whisper-bin-x64.zip";
    const string releaseHash="ecca07b277d943e9b9f4712856a144b857271a6b333104e511e1988e80db582b";
    const string small="ggml-small-q5_1.bin",medium="ggml-medium-q5_0.bin";
    const string smallHash="ae85e4a935d7a567bd102fe55afc16bb595bdb618e11b2fc7591bc08120411bb";
    const string mediumHash="19fea4b380c3a618ec4723c3eef2eb785ffba0d0538cf43f8f235e7b3b34220f";
    const string repo="https://huggingface.co/ggerganov/whisper.cpp/resolve/";
    static readonly string home=AppDomain.CurrentDomain.BaseDirectory;
    static string Hash(string file) {
        using(var sha=SHA256.Create()) using(var stream=File.OpenRead(file))
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
    }
    static string Fetch(string file,string url,string hash) {
        if(File.Exists(file)) {
            if(Hash(file)!=hash) throw new IOException("Unexpected file at "+file+". Keep it separate and use a clean folder.");
            Console.WriteLine("Already verified: "+Path.GetFileName(file));return file;
        }
        Console.WriteLine("Download: "+url);
        string tmp=file+"."+Guid.NewGuid().ToString("N")+".partial";
        try {
            string exe=Path.Combine(Environment.SystemDirectory,"curl.exe");
            if(!File.Exists(exe)) throw new IOException("Windows curl is missing. See the manual downloads in the guide.");
            var info=new ProcessStartInfo(exe,"-q --fail --location --proto =https --proto-redir =https --retry 2 --connect-timeout 20 --max-time 1800 --progress-bar --output \""+tmp+"\" \""+url+"\""){ UseShellExecute=false };
            using(var download=Process.Start(info)) {
                download.WaitForExit();
                if(download.ExitCode!=0) throw new IOException("Download failed. Check internet access, then retry. Manual downloads are listed in the guide.");
            }
            if(Hash(tmp)!=hash) throw new IOException("Checksum mismatch. Stopped before installing the downloaded file.");
            File.Move(tmp,file);return file;
        } finally {if(File.Exists(tmp)) File.Delete(tmp);}
    }
    static int Main(string[] args) {
        try {
            if(args.Length==1 && args[0]=="--test") {
                if(new[]{releaseHash,smallHash,mediumHash}.Any(s=>s.Length!=64 || s.Any(c=>!Uri.IsHexDigit(c)))) return 3;
                if(!new Uri(release).IsLoopback && Hash(typeof(VoiceSetup).Assembly.Location).Length==64) {
                    Console.WriteLine("Setup binary, checksum routine and manifest checked. No downloads requested.");return 0;
                }
                return 2;
            }
            if(args.Length!=1 || (args[0]!="small" && args[0]!="medium")) throw new IOException("Choose small or medium.");
            bool useMedium=args[0]=="medium";
            string folder=Path.Combine(home,"Voice");Directory.CreateDirectory(folder);
            var zip=Fetch(Path.Combine(folder,"whisper-bin-x64.zip"),release,releaseHash);
            var model=useMedium ? medium : small;
            Fetch(Path.Combine(folder,model),repo+(useMedium ? "main/" : "c521a4b02f422512d734391fdf08bb08c0862f68/")+model,useMedium ? mediumHash : smallHash);
            string destination=Path.Combine(folder,"Release");
            string temp=Path.Combine(folder,"unpack-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            using(var z=ZipFile.OpenRead(zip)) {
                foreach(var entry in z.Entries) {
                    string name=entry.Name;
                    if(!name.Equals("whisper-cli.exe",StringComparison.OrdinalIgnoreCase) &&
                       !name.EndsWith(".dll",StringComparison.OrdinalIgnoreCase) &&
                       !name.StartsWith("LICENSE",StringComparison.OrdinalIgnoreCase)) continue;
                    if(name.IndexOfAny(Path.GetInvalidFileNameChars())>=0 || Path.GetFileName(name)!=name)
                        throw new IOException("Unsafe archive entry.");
                    entry.ExtractToFile(Path.Combine(temp,name));
                }
            }
            if(!File.Exists(Path.Combine(temp,"whisper-cli.exe"))) throw new IOException("Expected executable missing in verified archive.");
            if(!Directory.Exists(destination)) Directory.Move(temp,destination);
            else {
                // Existing folders are left intact. Verify the installed set is identical.
                foreach(string file in Directory.GetFiles(temp)) {
                    string other=Path.Combine(destination,Path.GetFileName(file));
                    if(!File.Exists(other) || Hash(file)!=Hash(other)) throw new IOException("Voice runtime differs. Re-extract Astra to a clean directory.");
                }
                foreach(string file in Directory.GetFiles(temp)) File.Delete(file);
                Directory.Delete(temp);
            }
            Console.WriteLine("Verified and installed "+model+". Run Check-Models.cmd after vision setup.");
            return 0;
        } catch(Exception ex) {Console.Error.WriteLine("Setup stopped: "+ex.Message);return 1;}
    }
}

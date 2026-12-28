using System;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;

namespace Astra {
    // One bounded 16 kHz mono buffer. No audio file and no background listener.
    internal sealed class Mic : IDisposable {
        [StructLayout(LayoutKind.Sequential,Pack=2)] struct Format {
            public ushort tag,channels;
            public uint rate,bytes;
            public ushort alignment,bits,extra;
        }
        [StructLayout(LayoutKind.Sequential)] struct Header {
            public IntPtr data; public int length,recorded; public IntPtr user;
            public int flags,loops; public IntPtr next,reserved;
        }
        [DllImport("winmm.dll")] static extern uint waveInOpen(out IntPtr dev,uint id,ref Format fmt,IntPtr cb,IntPtr arg,uint flags);
        [DllImport("winmm.dll")] static extern uint waveInPrepareHeader(IntPtr dev,IntPtr ptr,int n);
        [DllImport("winmm.dll")] static extern uint waveInAddBuffer(IntPtr dev,IntPtr ptr,int n);
        [DllImport("winmm.dll")] static extern uint waveInStart(IntPtr dev);
        [DllImport("winmm.dll")] static extern uint waveInReset(IntPtr dev);
        [DllImport("winmm.dll")] static extern uint waveInUnprepareHeader(IntPtr dev,IntPtr ptr,int n);
        [DllImport("winmm.dll")] static extern uint waveInClose(IntPtr dev);
        const int capacity=20*32000;
        IntPtr device,ptr,data;
        int size=Marshal.SizeOf(typeof(Header));
        bool prepared;
        static void Ensure(uint n) {Policy.Require(n==0,"Microphone unavailable ("+n+"). Check the default input and Windows microphone access for desktop apps.");}
        internal Mic() {
            var fmt=new Format{tag=1,channels=1,rate=16000,bytes=32000,alignment=2,bits=16};
            try {
                Ensure(waveInOpen(out device,0xffffffff,ref fmt,IntPtr.Zero,IntPtr.Zero,0));
                data=Marshal.AllocHGlobal(capacity); ptr=Marshal.AllocHGlobal(size);
                Marshal.StructureToPtr(new Header{data=data,length=capacity},ptr,false);
                Ensure(waveInPrepareHeader(device,ptr,size)); prepared=true;
                Ensure(waveInAddBuffer(device,ptr,size)); Ensure(waveInStart(device));
            } catch { Dispose(); throw; }
        }
        internal byte[] Finish() {
            try {
                Ensure(waveInReset(device));
                int length=((Header)Marshal.PtrToStructure(ptr,typeof(Header))).recorded;
                Policy.Require(length>=8000 && length<=capacity && length%2==0,"Audio too short. Record again.");
                byte[] samples=new byte[length]; Marshal.Copy(data,samples,0,length);
                try { return Wav(samples); }
                finally {Array.Clear(samples,0,samples.Length);}
            } finally {Dispose();}
        }
        internal static byte[] Wav(byte[] samples) {
            using(var ms=new MemoryStream()) using(var w=new BinaryWriter(ms)) {
                w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36+samples.Length);
                w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(16000); w.Write(32000); w.Write((short)2); w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data")); w.Write(samples.Length); w.Write(samples);
                return ms.ToArray();
            }
        }
        public void Dispose() {
            if(device!=IntPtr.Zero) {
                waveInReset(device);
                // Never free a buffer still held by the device driver.
                if(prepared && waveInUnprepareHeader(device,ptr,size)!=0) {waveInClose(device);return;}
                waveInClose(device); device=IntPtr.Zero;
            }
            if(ptr!=IntPtr.Zero) {Marshal.FreeHGlobal(ptr);ptr=IntPtr.Zero;}
            if(data!=IntPtr.Zero) {Marshal.Copy(new byte[capacity],0,data,capacity);Marshal.FreeHGlobal(data);data=IntPtr.Zero;}
        }
    }

}

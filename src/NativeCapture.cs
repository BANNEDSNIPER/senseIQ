using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
namespace SenseIQ {
    static class Native {
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left,Top,Right,Bottom; }
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X,Y; }
        [StructLayout(LayoutKind.Sequential)] public struct RawDevice { public ushort Page,Usage;public uint Flags; public IntPtr Target; }
        [StructLayout(LayoutKind.Sequential)] public struct RawHeader { public uint Type,Size;public IntPtr Device,WParam; }
        [StructLayout(LayoutKind.Explicit,Size=24)] public struct RawMouse { [FieldOffset(0)] public ushort Flags; [FieldOffset(4)] public ushort Buttons; [FieldOffset(12)] public int X; [FieldOffset(16)] public int Y; }
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int virtualKey);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]public static extern int GetWindowText(IntPtr hwnd,System.Text.StringBuilder b,int capacity);
        [DllImport("user32.dll")]public static extern bool GetClientRect(IntPtr hwnd,out RECT rect);
        [DllImport("user32.dll")]public static extern bool ClientToScreen(IntPtr hwnd,ref POINT point);
        [DllImport("user32.dll")]public static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")]public static extern bool IsWindow(IntPtr hwnd);
        [DllImport("user32.dll")]public static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("user32.dll")]public static extern int ReleaseDC(IntPtr hwnd,IntPtr dc);
        [DllImport("gdi32.dll")]public static extern bool StretchBlt(IntPtr dest,int xd,int yd,int wd,int hd,IntPtr src,int xs,int ys,int ws,int hs,uint rop);
        [DllImport("gdi32.dll")]public static extern int SetStretchBltMode(IntPtr dc,int mode);
        [DllImport("user32.dll",SetLastError=true)]public static extern bool RegisterRawInputDevices(RawDevice[] d,uint count,uint size);
        [DllImport("user32.dll",SetLastError=true)]public static extern uint GetRawInputData(IntPtr h,uint cmd,IntPtr data,ref uint size,uint headerSize);
        [DllImport("user32.dll",SetLastError=true)]public static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mod,uint key);
        [DllImport("user32.dll")]public static extern bool UnregisterHotKey(IntPtr hwnd,int id);
        [DllImport("user32.dll")]public static extern bool SetProcessDPIAware();
    }
    static class CompactJpeg {
        public const long Quality=65L;
        public static ImageCodecInfo Codec(){
            foreach(var codec in ImageCodecInfo.GetImageEncoders())if(codec.FormatID==ImageFormat.Jpeg.Guid)return codec;
            throw new IOException("Windows JPEG encoder is unavailable.");
        }
        public static EncoderParameters Parameters(){
            var p=new EncoderParameters(1);p.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,Quality);return p;
        }
    }

}
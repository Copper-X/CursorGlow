using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

public sealed class GlowOverlay : NativeWindow, IDisposable
{
    static Bitmap sampleHalo;
    static int samplePercent;
    static Color sampleCursorColor,sampleGlowColor;
    readonly int percent,diameter,radius;
    readonly Color glowColor;
    readonly double factor;
    readonly Timer timer=new Timer();
    readonly IntPtr textCursor;
    IntPtr dc,bitmap,oldBitmap;
    bool visible;
    int lastX=int.MinValue,lastY=int.MinValue;
    public GlowOverlay(int percent) : this(percent,CursorArt.DefaultGlowColor) { }
    public GlowOverlay(int percent,Color glowColor)
    {
        this.percent=percent;
        this.glowColor=glowColor;
        textCursor=LoadCursor(IntPtr.Zero,new IntPtr(32513)); // IDC_IBEAM
        factor=CursorArt.ScaleFor(percent);
        diameter=2*(int)Math.Ceiling(112*factor);
        radius=diameter/2;
    }

    // The screenshot's diffuse blue light is separate from its sharp pointer.
    // Store premultiplied alpha so Windows can blend it over any background.
    static Bitmap CreateHalo(int percent,Color glowColor)
    {
        double factor=CursorArt.ScaleFor(percent),sigma=33.53*factor;
        int diameter=2*(int)Math.Ceiling(112*factor),radius=diameter/2;
        Bitmap image=new Bitmap(diameter,diameter,PixelFormat.Format32bppPArgb);
        Rectangle area=new Rectangle(0,0,diameter,diameter);
        BitmapData data=image.LockBits(area,ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
        try
        {
            byte[] pixels=new byte[data.Stride*diameter];
            for(int y=0;y<diameter;y++)
            for(int x=0;x<diameter;x++)
            {
                double dx=x-radius,dy=y-radius;
                double a=.71*Math.Exp(-(dx*dx+dy*dy)/(2*sigma*sigma));
                int alpha=(int)Math.Round(a*255);
                int i=y*data.Stride+x*4;
                pixels[i]=(byte)Math.Round(glowColor.B*alpha/255.0);
                pixels[i+1]=(byte)Math.Round(glowColor.G*alpha/255.0);
                pixels[i+2]=(byte)Math.Round(glowColor.R*alpha/255.0);
                pixels[i+3]=(byte)alpha;
            }
            Marshal.Copy(pixels,0,data.Scan0,pixels.Length);
        }
        finally { image.UnlockBits(data); }
        return image;
    }
    public static void PaintSample(Graphics g,int centerX,int centerY,int percent)
    {
        PaintSample(g,centerX,centerY,percent,CursorArt.DefaultCursorColor,CursorArt.DefaultGlowColor);
    }
    public static void PaintSample(Graphics g,int centerX,int centerY,int percent,Color cursorColor,Color glowColor)
    {
        PaintSample(g,centerX,centerY,percent,cursorColor,glowColor,true);
    }
    public static void PaintSample(Graphics g,int centerX,int centerY,int percent,Color cursorColor,Color glowColor,bool showGlow)
    {
        double factor=CursorArt.ScaleFor(percent);
        if(showGlow)
        {
            if(sampleHalo==null || samplePercent!=percent || sampleCursorColor!=cursorColor || sampleGlowColor!=glowColor)
            {
                if(sampleHalo!=null) sampleHalo.Dispose();
                sampleHalo=CreateHalo(percent,glowColor);samplePercent=percent;
                sampleCursorColor=cursorColor;sampleGlowColor=glowColor;
            }
            int radius=sampleHalo.Width/2;
            g.DrawImageUnscaled(sampleHalo,centerX-radius,centerY-radius);
        }
        using(Bitmap pointer=CursorArt.Pointer(32,percent,cursorColor))
            g.DrawImageUnscaled(pointer,centerX-(int)Math.Round(7*factor)-CursorArt.HotX,
                centerY-(int)Math.Round(10.5*factor)-CursorArt.HotY);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct POINT { public int X,Y; public POINT(int x,int y){X=x;Y=y;} }
    [StructLayout(LayoutKind.Sequential)]
    struct SIZE { public int Width,Height; public SIZE(int w,int h){Width=w;Height=h;} }
    [StructLayout(LayoutKind.Sequential)]
    struct CURSORINFO { public int Size,Flags; public IntPtr Cursor; public POINT Position; }
    [StructLayout(LayoutKind.Sequential)]
    struct BITMAPINFOHEADER
    {
        public uint Size;public int Width,Height;public ushort Planes,BitCount;
        public uint Compression,SizeImage;public int XPels,YPels;public uint ClrUsed,ClrImportant;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct BITMAPINFO { public BITMAPINFOHEADER Header; public uint Colors; }
    [StructLayout(LayoutKind.Sequential,Pack=1)]
    struct BLENDFUNCTION { public byte Op,Flags,Alpha,Format; }

    [DllImport("gdi32.dll",SetLastError=true)]
    static extern IntPtr CreateCompatibleDC(IntPtr hdc);
    [DllImport("gdi32.dll",SetLastError=true)]
    static extern IntPtr CreateDIBSection(IntPtr hdc,ref BITMAPINFO info,uint usage,
        out IntPtr bits,IntPtr section,uint offset);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("user32.dll",SetLastError=true)]
    static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dst,ref POINT pos,ref SIZE size,
        IntPtr src,ref POINT srcPos,uint colorKey,ref BLENDFUNCTION blend,uint flags);
    [DllImport("user32.dll",SetLastError=true)]
    static extern bool SetWindowPos(IntPtr hwnd,IntPtr insertAfter,int x,int y,int cx,int cy,uint flags);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd,int command);
    [DllImport("user32.dll")] static extern bool GetCursorInfo(ref CURSORINFO info);
    [DllImport("user32.dll")] static extern IntPtr LoadCursor(IntPtr instance,IntPtr name);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);

    public void Start(bool display)
    {
        CreateParams p=new CreateParams();
        p.Caption="Cursor Glow Halo";
        p.Style=unchecked((int)0x80000000); // WS_POPUP
        p.ExStyle=0x00080000|0x00000020|0x08000000|0x00000080;
        CreateHandle(p);
        dc=CreateCompatibleDC(IntPtr.Zero);
        if(dc==IntPtr.Zero) throw new Win32Exception();
        BITMAPINFO info=new BITMAPINFO();
        info.Header.Size=(uint)Marshal.SizeOf(typeof(BITMAPINFOHEADER));
        info.Header.Width=diameter;info.Header.Height=-diameter;
        info.Header.Planes=1;info.Header.BitCount=32;
        IntPtr bits;
        bitmap=CreateDIBSection(dc,ref info,0,out bits,IntPtr.Zero,0);
        if(bitmap==IntPtr.Zero) throw new Win32Exception();
        oldBitmap=SelectObject(dc,bitmap);
        using(Bitmap halo=CreateHalo(percent,glowColor))
        {
            BitmapData data=halo.LockBits(new Rectangle(0,0,diameter,diameter),
                ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
            try
            {
                byte[] pixels=new byte[data.Stride*diameter];
                Marshal.Copy(data.Scan0,pixels,0,pixels.Length);
                Marshal.Copy(pixels,0,bits,pixels.Length);
            }
            finally { halo.UnlockBits(data); }
        }
        POINT pos=new POINT(0,0),src=new POINT(0,0);
        SIZE size=new SIZE(diameter,diameter);
        BLENDFUNCTION blend=new BLENDFUNCTION();
        blend.Alpha=255;blend.Format=1;
        if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref pos,ref size,dc,ref src,0,ref blend,2))
            throw new Win32Exception();
        if(display)
        {
            timer.Interval=16;
            timer.Tick+=OnTick;
            OnTick(this,EventArgs.Empty);
            timer.Start();
        }
    }
    void OnTick(object sender,EventArgs e)
    {
        CURSORINFO cursor=new CURSORINFO();
        cursor.Size=Marshal.SizeOf(typeof(CURSORINFO));
        // Keep text selection readable. Also hide during a mouse drag in apps
        // that use their own text cursor instead of the standard I-beam.
        bool mouseHeld=(GetAsyncKeyState(0x01)&0x8000)!=0 || (GetAsyncKeyState(0x02)&0x8000)!=0;
        if(!GetCursorInfo(ref cursor) || (cursor.Flags&1)==0 ||
            (textCursor!=IntPtr.Zero && cursor.Cursor==textCursor) || mouseHeld)
        {
            if(visible) { ShowWindow(Handle,0);visible=false; }
            return;
        }
        int x=cursor.Position.X+(int)Math.Round(7*factor)-radius;
        int y=cursor.Position.Y+(int)Math.Round(10.5*factor)-radius;
        if(!visible || x!=lastX || y!=lastY)
        {
            // Topmost, no activation, no resize, and click-through.
            SetWindowPos(Handle,new IntPtr(-1),x,y,0,0,0x0010|0x0001|0x0040);
            lastX=x;lastY=y;visible=true;
        }
    }
    public void Dispose()
    {
        timer.Stop();timer.Dispose();
        if(Handle!=IntPtr.Zero) { ShowWindow(Handle,0);DestroyHandle(); }
        if(dc!=IntPtr.Zero && oldBitmap!=IntPtr.Zero) SelectObject(dc,oldBitmap);
        if(bitmap!=IntPtr.Zero) DeleteObject(bitmap);
        if(dc!=IntPtr.Zero) DeleteDC(dc);
        dc=bitmap=oldBitmap=IntPtr.Zero;
    }
}

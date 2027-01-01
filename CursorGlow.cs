using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Xml.Serialization;
using Microsoft.Win32;

[assembly: AssemblyTitle("CursorGlow")]
[assembly: AssemblyProduct("CursorGlow")]
[assembly: AssemblyDescription("CursorGlow — a Windows cursor and glow utility")]
[assembly: AssemblyVersion("1.2.0.0")]

public static class CursorArt
{
    public const int HotX=2, HotY=1;
    public static readonly Color DefaultCursorColor=Color.FromArgb(8,8,8);
    public static readonly Color DefaultGlowColor=Color.FromArgb(65,130,255);
    // The new 100% is 80% of the previous reference artwork.
    public static double ScaleFor(int percent) { return .8*percent/100.0; }

    public static Bitmap Pointer(int size,int percent)
    {
        return Pointer(size,percent,DefaultCursorColor);
    }
    public static Bitmap Pointer(int size,int percent,Color cursorColor)
    {
        using (Bitmap large=new Bitmap(256,256))
        {
            using (Graphics g=Graphics.FromImage(large))
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.ScaleTransform(8,8);
                float factor=(float)ScaleFor(percent);
                g.TranslateTransform(HotX,HotY);
                g.ScaleTransform(factor*.96f,factor);
                // Leave room inside the 32px cursor at the 150% setting.
                g.TranslateTransform(-4,-3);
                using (GraphicsPath p=new GraphicsPath())
                {
                    p.StartFigure();
                    p.AddBezier(6.1f,4.8f,4.7f,4.3f,4.1f,5.3f,4.8f,7.1f);
                    p.AddLine(4.8f,7.1f,10.5f,25.8f);
                    p.AddBezier(10.5f,25.8f,11.2f,28.7f,12.9f,28.7f,14.0f,25.8f);
                    p.AddLine(14.0f,25.8f,16.4f,19.4f);
                    p.AddBezier(16.4f,19.4f,17.0f,18.0f,17.7f,17.6f,19.0f,17.1f);
                    p.AddLine(19.0f,17.1f,26.3f,14.1f);
                    p.AddBezier(26.3f,14.1f,29.0f,13.0f,29.2f,11.7f,26.4f,10.7f);
                    p.CloseFigure();
                    double luminance=.299*cursorColor.R+.587*cursorColor.G+.114*cursorColor.B;
                    Color outline=luminance<140 ? Color.White : Color.FromArgb(32,32,32);
                    using (Brush ink=new SolidBrush(cursorColor))
                    using (Pen edge=new Pen(outline,1.8f))
                    {
                        edge.LineJoin=LineJoin.Round;
                        g.DrawPath(edge,p);
                        g.FillPath(ink,p);
                    }
                }
            }
            Bitmap result=new Bitmap(size,size,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics g=Graphics.FromImage(result))
            {
                g.CompositingMode=CompositingMode.SourceCopy;
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                g.DrawImage(large,new Rectangle(0,0,size,size));
            }
            return result;
        }
    }

    public static void WriteCursor(string path,int percent)
    {
        WriteCursor(path,percent,DefaultCursorColor);
    }
    public static void WriteCursor(string path,int percent,Color cursorColor)
    {
        int[] sizes={32,48,64,96};
        List<byte[]> frames=new List<byte[]>();
        foreach (int size in sizes)
        using (Bitmap image=Pointer(size,percent,cursorColor))
        using (MemoryStream buffer=new MemoryStream())
        using (BinaryWriter w=new BinaryWriter(buffer))
        {
            int stride=((size+31)/32)*4;
            w.Write(40);w.Write(size);w.Write(size*2);
            w.Write((ushort)1);w.Write((ushort)32);w.Write(0);
            w.Write(size*size*4+stride*size);
            w.Write(0);w.Write(0);w.Write(0);w.Write(0);
            byte[] mask=new byte[stride*size];
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                Color c=image.GetPixel(x,size-1-y);
                w.Write(c.B);w.Write(c.G);w.Write(c.R);w.Write(c.A);
                if(c.A==0) mask[y*stride+x/8]|=(byte)(0x80>>(x%8));
            }
            w.Write(mask);w.Flush();frames.Add(buffer.ToArray());
        }
        using(BinaryWriter w=new BinaryWriter(File.Create(path)))
        {
            w.Write((ushort)0);w.Write((ushort)2);w.Write((ushort)sizes.Length);
            int offset=6+16*sizes.Length;
            for(int i=0;i<sizes.Length;i++)
            {
                int s=sizes[i];
                w.Write((byte)s);w.Write((byte)s);w.Write((byte)0);w.Write((byte)0);
                w.Write((ushort)Math.Round(HotX*s/32.0));w.Write((ushort)Math.Round(HotY*s/32.0));
                w.Write(frames[i].Length);w.Write(offset);offset+=frames[i].Length;
            }
            foreach(byte[] frame in frames) w.Write(frame);
        }
    }
}

public class SavedValue
{
    public string Name;
    public bool Exists;
    public int Kind;
    public string Text;
}
public class CursorBackup
{
    public List<SavedValue> Values=new List<SavedValue>();
}
public static class CursorSettings
{
    const string RegistryPath=@"Control Panel\Cursors";
    static readonly string Folder=Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CursorGlow");
    static readonly string BackupPath=Path.Combine(Folder,"previous-settings.xml");
    public static bool HasBackup { get { return File.Exists(BackupPath); } }
    public static bool IsApplied
    {
        get
        {
            try
            {
                using(RegistryKey key=Registry.CurrentUser.OpenSubKey(RegistryPath))
                {
                    string path=key==null?null:key.GetValue("Arrow") as string;
                    if(String.IsNullOrEmpty(path)) return false;
                    string full=Path.GetFullPath(path);
                    string name=Path.GetFileName(full);
                    return String.Equals(Path.GetDirectoryName(full),Folder,StringComparison.OrdinalIgnoreCase)
                        && (String.Equals(name,"GlowPointer.cur",StringComparison.OrdinalIgnoreCase)
                        || ((name.StartsWith("GlowPointer-v2-",StringComparison.OrdinalIgnoreCase)
                            || name.StartsWith("GlowPointer-v3-",StringComparison.OrdinalIgnoreCase)
                            || name.StartsWith("GlowPointer-v4-",StringComparison.OrdinalIgnoreCase))
                            && name.EndsWith(".cur",StringComparison.OrdinalIgnoreCase)));
                }
            }
            catch(Exception) { return false; }
        }
    }
    public static int AppliedSize
    {
        get
        {
            try
            {
                using(RegistryKey key=Registry.CurrentUser.OpenSubKey(RegistryPath))
                {
                    string name=Path.GetFileName(key==null?"":(key.GetValue("Arrow") as string ?? ""));
                    int value;
                    if(name.EndsWith(".cur",StringComparison.OrdinalIgnoreCase) &&
                        (name.StartsWith("GlowPointer-v3-",StringComparison.OrdinalIgnoreCase)
                        || name.StartsWith("GlowPointer-v4-",StringComparison.OrdinalIgnoreCase)))
                    {
                        int dash=name.IndexOf('-',15);
                        string digits=dash>15 ? name.Substring(15,dash-15) : name.Substring(15,name.Length-19);
                        if(Int32.TryParse(digits,out value) && value>=50 && value<=150) return value;
                    }
                }
            }
            catch(Exception) { }
            return 100;
        }
    }
    [DllImport("user32.dll",SetLastError=true)]
    static extern bool SystemParametersInfo(uint action,uint param,IntPtr data,uint flags);
    static void Refresh()
    {
        if(!SystemParametersInfo(0x57,0,IntPtr.Zero,0))
            throw new IOException("Windows could not reload cursor settings.");
    }
    static void SaveBackup(RegistryKey key)
    {
        string[] existing=key.GetValueNames();
        CursorBackup backup=new CursorBackup();
        foreach(string name in new string[]{"Arrow","Hand",""})
        {
            SavedValue v=new SavedValue();
            v.Name=name;
            v.Exists=Array.Exists(existing,delegate(string n) {
                return String.Equals(n,name,StringComparison.OrdinalIgnoreCase);
            });
            if(v.Exists)
            {
                RegistryValueKind kind=key.GetValueKind(name);
                if(kind!=RegistryValueKind.String && kind!=RegistryValueKind.ExpandString)
                    throw new IOException("An existing cursor setting has an unexpected format.");
                v.Kind=(int)kind;
                v.Text=(string)key.GetValue(name,"",RegistryValueOptions.DoNotExpandEnvironmentNames);
            }
            backup.Values.Add(v);
        }
        string temporary=BackupPath+".tmp";
        using(FileStream file=new FileStream(temporary,FileMode.Create,FileAccess.Write))
            new XmlSerializer(typeof(CursorBackup)).Serialize(file,backup);
        File.Move(temporary,BackupPath);
    }
    static CursorBackup ReadBackup()
    {
        using(FileStream file=File.OpenRead(BackupPath))
            return (CursorBackup)new XmlSerializer(typeof(CursorBackup)).Deserialize(file);
    }
    static void RestoreValues(RegistryKey key)
    {
        foreach(SavedValue v in ReadBackup().Values)
        {
            if(v.Exists) key.SetValue(v.Name,v.Text,(RegistryValueKind)v.Kind);
            else key.DeleteValue(v.Name,false);
        }
        Refresh();
    }
    public static void Apply(bool links,int percent)
    {
        Apply(links,percent,CursorArt.DefaultCursorColor);
    }
    public static void Apply(bool links,int percent,Color cursorColor)
    {
        if(HasBackup && !IsApplied)
            throw new IOException("Restore the saved settings before enabling the cursor.");
        Directory.CreateDirectory(Folder);
        string cursorPath=Path.Combine(Folder,"GlowPointer-v4-"+percent+"-"
            +cursorColor.R.ToString("X2")+cursorColor.G.ToString("X2")+cursorColor.B.ToString("X2")+".cur");
        if(!File.Exists(cursorPath)) CursorArt.WriteCursor(cursorPath,percent, cursorColor);
        using(RegistryKey key=Registry.CurrentUser.OpenSubKey(RegistryPath,true))
        {
            if(key==null) throw new IOException("Could not open Windows cursor settings.");
            if(!HasBackup) SaveBackup(key);
            try
            {
                key.SetValue("Arrow",cursorPath,RegistryValueKind.String);
                if(links) key.SetValue("Hand",cursorPath,RegistryValueKind.String);
                else
                {
                    SavedValue hand=ReadBackup().Values.Find(delegate(SavedValue v){return v.Name=="Hand";});
                    if(hand.Exists) key.SetValue("Hand",hand.Text,(RegistryValueKind)hand.Kind);
                    else key.DeleteValue("Hand",false);
                }
                key.SetValue("","",RegistryValueKind.String);
                Refresh();
                foreach(string oldFile in Directory.GetFiles(Folder,"GlowPointer-*.cur"))
                {
                    if(String.Equals(oldFile,cursorPath,StringComparison.OrdinalIgnoreCase)) continue;
                    try { File.Delete(oldFile); }
                    catch(IOException) { }
                    catch(UnauthorizedAccessException) { }
                }
            }
            catch
            {
                RestoreValues(key);
                throw;
            }
        }
    }
    public static void Restore()
    {
        if(!HasBackup) throw new IOException("No saved cursor settings were found.");
        using(RegistryKey key=Registry.CurrentUser.OpenSubKey(RegistryPath,true))
        {
            if(key==null) throw new IOException("Could not open Windows cursor settings.");
            RestoreValues(key);
        }
        File.Delete(BackupPath);
    }
}

public static class Program
{
    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern IntPtr LoadCursorFromFile(string path);
    [DllImport("user32.dll")] static extern bool DestroyCursor(IntPtr cursor);
    [STAThread]
    public static void Main(string[] args)
    {
        if(args.Length==2 && args[0]=="--startup-test")
        {
            Directory.CreateDirectory(args[1]);
            try
            {
                StartupSettings.TestShortcut(Path.GetFullPath(Path.Combine(args[1],"Test.lnk")));
                File.WriteAllText(Path.Combine(args[1],"result.txt"),
                    "PASS: Startup shortcut created and verified in the test folder.");
            }
            catch(Exception ex)
            {
                File.WriteAllText(Path.Combine(args[1],"result.txt"),"FAIL: "+ex.ToString());
            }
            return;
        }
        if(args.Length==2 && args[0]=="--size-test")
        {
            Directory.CreateDirectory(args[1]);
            try
            {
                foreach(int percent in new int[]{50,100,150})
                {
                    string path=Path.Combine(args[1],"Cursor-"+percent+".cur");
                    CursorArt.WriteCursor(path,percent);
                    IntPtr cursor=LoadCursorFromFile(Path.GetFullPath(path));
                    if(cursor==IntPtr.Zero) throw new IOException("Windows could not load "+path);
                    DestroyCursor(cursor);
                    using(Bitmap sample=new Bitmap(300,260))
                    using(Graphics g=Graphics.FromImage(sample))
                    {
                        g.Clear(Color.White);
                        GlowOverlay.PaintSample(g,150,130,percent);
                        sample.Save(Path.Combine(args[1],"Size-"+percent+".png"),
                            System.Drawing.Imaging.ImageFormat.Png);
                    }
                }
                using(Icon icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                    if(icon==null) throw new IOException("The executable has no icon.");
                File.WriteAllText(Path.Combine(args[1],"result.txt"),"PASS: 50%, 100%, 150% and application icon.");
            }
            catch(Exception ex)
            {
                File.WriteAllText(Path.Combine(args[1],"result.txt"),"FAIL: "+ex.ToString());
            }
            return;
        }
        if(args.Length==2 && args[0]=="--validate")
        {
            try
            {
                string cursorPath=Path.GetFullPath(Path.Combine(args[1],"CursorGlow.cur"));
                IntPtr cursor=LoadCursorFromFile(cursorPath);
                if(cursor==IntPtr.Zero) throw new IOException("Windows could not load the cursor.");
                DestroyCursor(cursor);
                using(GlowOverlay overlay=new GlowOverlay(100)) overlay.Start(false);
                File.WriteAllText(Path.Combine(args[1],"validation.txt"),
                    "PASS: Windows loaded the cursor and initialized the hidden glow overlay.");
            }
            catch(Exception ex)
            {
                File.WriteAllText(Path.Combine(args[1],"validation.txt"),"FAIL: "+ex.ToString());
            }
            return;
        }
        if(args.Length==2 && args[0]=="--render-test")
        {
            Directory.CreateDirectory(args[1]);
            CursorArt.WriteCursor(Path.Combine(args[1],"CursorGlow.cur"),100);
            using(Bitmap sample=new Bitmap(264,217))
            using(Graphics g=Graphics.FromImage(sample))
            {
                g.Clear(Color.White);
                GlowOverlay.PaintSample(g,134,113,100);
                sample.Save(Path.Combine(args[1],"preview.png"),System.Drawing.Imaging.ImageFormat.Png);
            }
            return;
        }
        SetProcessDPIAware();
        bool startup=args.Length==1 && args[0]=="--startup";
        bool created;
        using(System.Threading.Mutex mutex=new System.Threading.Mutex(true,@"Local\CursorGlowUtility",out created))
        {
            if(!created)
            {
                if(!startup)
                {
                    try
                    {
                        using(System.Threading.EventWaitHandle signal=
                            System.Threading.EventWaitHandle.OpenExisting(@"Local\CursorGlowShowWindow"))
                            signal.Set();
                    }
                    catch(System.Threading.WaitHandleCannotBeOpenedException)
                    {
                        MessageBox.Show("Cursor Glow is already open.","Cursor Glow");
                    }
                }
                return;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using(System.Threading.EventWaitHandle signal=new System.Threading.EventWaitHandle(
                false,System.Threading.EventResetMode.AutoReset,@"Local\CursorGlowShowWindow"))
            using(GlowForm form=new GlowForm())
            using(ApplicationContext context=new ApplicationContext())
            using(System.Windows.Forms.Timer watcher=new System.Windows.Forms.Timer())
            {
                // Create the handle before a background launch so closing raises FormClosed.
                IntPtr handle=form.Handle;
                form.FormClosed+=delegate { context.ExitThread(); };
                watcher.Interval=250;
                watcher.Tick+=delegate { if(signal.WaitOne(0)) form.OpenWindow(); };
                watcher.Start();
                if(startup) form.StartFromStartup();
                else form.OpenWindow();
                Application.Run(context);
            }
        }
    }
}

using System;
using System.IO;
using System.Reflection;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Per-user Windows Startup shortcut. No administrator access is required.
public static class StartupSettings
{
    static string ShortcutPath
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"Cursor Glow.lnk"); }
    }
    static string PreferencePath
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CursorGlow","startup-preferences.txt"); }
    }
    static object Invoke(object target,string name,BindingFlags flags,params object[] args)
    {
        return target.GetType().InvokeMember(name,flags,null,target,args);
    }
    static void Release(object value)
    {
        if(value!=null && Marshal.IsComObject(value)) Marshal.FinalReleaseComObject(value);
    }
    static bool Matches(object shortcut)
    {
        string target=Convert.ToString(Invoke(shortcut,"TargetPath",BindingFlags.GetProperty));
        string args=Convert.ToString(Invoke(shortcut,"Arguments",BindingFlags.GetProperty));
        return !String.IsNullOrEmpty(target)
            && String.Equals(Path.GetFullPath(target),Path.GetFullPath(Application.ExecutablePath),
                StringComparison.OrdinalIgnoreCase)
            && args=="--startup";
    }
    static void ConfigureShortcut(object shortcut)
    {
        Invoke(shortcut,"TargetPath",BindingFlags.SetProperty,Application.ExecutablePath);
        Invoke(shortcut,"Arguments",BindingFlags.SetProperty,"--startup");
        Invoke(shortcut,"WorkingDirectory",BindingFlags.SetProperty,
            Path.GetDirectoryName(Application.ExecutablePath));
        Invoke(shortcut,"IconLocation",BindingFlags.SetProperty,Application.ExecutablePath+",0");
        Invoke(shortcut,"Description",BindingFlags.SetProperty,"Start CursorGlow in the background");
        Invoke(shortcut,"Save",BindingFlags.InvokeMethod);
    }
    public static bool Enabled
    {
        get
        {
            if(!File.Exists(ShortcutPath)) return false;
            object shell=null,shortcut=null;
            try
            {
                shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
                shortcut=Invoke(shell,"CreateShortcut",BindingFlags.InvokeMethod,ShortcutPath);
                return Matches(shortcut);
            }
            catch(Exception) { return false; }
            finally { Release(shortcut);Release(shell); }
        }
    }
    public static void SetEnabled(bool enabled)
    {
        object shell=null,shortcut=null;
        try
        {
            shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
            shortcut=Invoke(shell,"CreateShortcut",BindingFlags.InvokeMethod,ShortcutPath);
            if(enabled)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ShortcutPath));
                ConfigureShortcut(shortcut);
            }
            else if(File.Exists(ShortcutPath)) File.Delete(ShortcutPath);
        }
        finally { Release(shortcut);Release(shell); }
    }
    public static void TestShortcut(string path)
    {
        object shell=null,shortcut=null;
        try
        {
            shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
            shortcut=Invoke(shell,"CreateShortcut",BindingFlags.InvokeMethod,path);
            ConfigureShortcut(shortcut);
            Release(shortcut);shortcut=null;
            shortcut=Invoke(shell,"CreateShortcut",BindingFlags.InvokeMethod,path);
            if(!Matches(shortcut)) throw new IOException("Shortcut validation failed.");
        }
        finally { Release(shortcut);Release(shell); }
    }
    static string FormatColor(Color color)
    {
        return String.Format("#{0:X2}{1:X2}{2:X2}",color.R,color.G,color.B);
    }
    static Color ParseColor(string text,Color fallback)
    {
        if(String.IsNullOrEmpty(text) || text.Length!=7 || text[0]!='#') return fallback;
        try
        {
            return Color.FromArgb(Convert.ToInt32(text.Substring(1,2),16),
                Convert.ToInt32(text.Substring(3,2),16),Convert.ToInt32(text.Substring(5,2),16));
        }
        catch(FormatException) { return fallback; }
    }
    public static void SavePreferences(int size,bool links,Color cursorColor,Color glowColor,bool glowEnabled)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PreferencePath));
        File.WriteAllText(PreferencePath,"size="+size+Environment.NewLine+"links="+(links?"1":"0")
            +Environment.NewLine+"cursor="+FormatColor(cursorColor)
            +Environment.NewLine+"glow="+FormatColor(glowColor)
            +Environment.NewLine+"glowEnabled="+(glowEnabled?"1":"0"));
    }
    public static void LoadPreferences(out int size,out bool links,out Color cursorColor,out Color glowColor,out bool glowEnabled)
    {
        size=100;links=true;glowEnabled=true;
        cursorColor=CursorArt.DefaultCursorColor;glowColor=CursorArt.DefaultGlowColor;
        try
        {
            if(!File.Exists(PreferencePath)) return;
            foreach(string line in File.ReadAllLines(PreferencePath))
            {
                if(line.StartsWith("size="))
                {
                    int value;
                    if(Int32.TryParse(line.Substring(5),out value) && value>=50 && value<=150) size=value;
                }
                if(line=="links=0") links=false;
                if(line=="links=1") links=true;
                if(line=="glowEnabled=0") glowEnabled=false;
                if(line=="glowEnabled=1") glowEnabled=true;
                if(line.StartsWith("cursor=")) cursorColor=ParseColor(line.Substring(7),cursorColor);
                if(line.StartsWith("glow=")) glowColor=ParseColor(line.Substring(5),glowColor);
            }
        }
        catch(IOException) { }
        catch(UnauthorizedAccessException) { }
    }
}

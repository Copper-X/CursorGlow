using System;
using System.IO;
using System.Reflection;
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
            if(File.Exists(ShortcutPath) && !Matches(shortcut))
                throw new IOException("A different Cursor Glow shortcut already exists in the Startup folder.");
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
    public static void SavePreferences(int size,bool links)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PreferencePath));
        File.WriteAllText(PreferencePath,"size="+size+Environment.NewLine+"links="+(links?"1":"0"));
    }
    public static void LoadPreferences(out int size,out bool links)
    {
        size=100;links=true;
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
            }
        }
        catch(IOException) { }
        catch(UnauthorizedAccessException) { }
    }
}

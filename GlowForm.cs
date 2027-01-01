using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

public static class UiScale
{
    static readonly float Factor=GetFactor();
    static float GetFactor()
    {
        using(Graphics g=Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX/96f;
    }
    public static int Px(int value) { return (int)Math.Round(value*Factor); }
    public static Padding Pad(int left,int top,int right,int bottom)
    {
        return new Padding(Px(left),Px(top),Px(right),Px(bottom));
    }
}

public class PreviewPanel : Panel
{
    public int Percent=100;
    public Color CursorColor=CursorArt.DefaultCursorColor,GlowColor=CursorArt.DefaultGlowColor;
    public bool ShowGlow=true;
    public PreviewPanel() { DoubleBuffered=true; }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g=e.Graphics;
        g.Clear(Color.FromArgb(250,250,250));
        float scale=g.DpiX/96f;
        g.TranslateTransform(ClientSize.Width/2f,ClientSize.Height/2f);
        g.ScaleTransform(scale,scale);
        GlowOverlay.PaintSample(g,0,0,Percent,CursorColor,GlowColor,ShowGlow);
        g.ResetTransform();
        using(Pen border=new Pen(Color.FromArgb(222,227,235)))
            g.DrawRectangle(border,0,0,ClientSize.Width-1,ClientSize.Height-1);
    }
}

public class GlowForm : Form
{
    enum MessageState { Ready, Active, Backup, Restored }
    readonly Label title=new Label(), subtitle=new Label(), languageLabel=new Label(), status=new Label();
    readonly Label cursorColorLabel=new Label(), glowColorLabel=new Label();
    readonly ComboBox language=new ComboBox();
    readonly CheckBox links=new CheckBox();
    readonly CheckBox startup=new CheckBox(), glowEnabled=new CheckBox();
    readonly TrackBar size=new TrackBar();
    readonly Label sizeLabel=new Label();
    readonly PreviewPanel preview=new PreviewPanel();
    readonly Button enable=new Button(), restore=new Button();
    readonly Button cursorColorButton=new Button(), glowColorButton=new Button(), resetColors=new Button();
    Color cursorColor=CursorArt.DefaultCursorColor,glowColor=CursorArt.DefaultGlowColor;
    readonly NotifyIcon tray=new NotifyIcon();
    readonly ToolTip help=new ToolTip();
    readonly ToolStripMenuItem openMenu=new ToolStripMenuItem(), exitMenu=new ToolStripMenuItem();
    readonly Font enBody=new Font("Segoe UI",10), zhBody=new Font("Microsoft YaHei UI",10);
    readonly Font enSmall=new Font("Segoe UI",9), zhSmall=new Font("Microsoft YaHei UI",9);
    readonly Font enTitle=new Font("Segoe UI",23,FontStyle.Bold);
    readonly Font zhTitle=new Font("Microsoft YaHei UI",20,FontStyle.Bold);
    GlowOverlay overlay;
    bool active, chinese, exitRequested, initializing=true;
    MessageState message=MessageState.Ready;
    readonly Color ink=Color.FromArgb(31,40,57), muted=Color.FromArgb(83,97,120);

    static string PreferencePath
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CursorGlow","ui-language.txt"); }
    }
    static bool InitialChinese()
    {
        try
        {
            if(File.Exists(PreferencePath)) return File.ReadAllText(PreferencePath).Trim()=="zh";
        }
        catch(IOException) { }
        catch(UnauthorizedAccessException) { }
        return false;
    }
    static void SaveLanguage(bool zh)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PreferencePath));
            File.WriteAllText(PreferencePath,zh?"zh":"en");
        }
        catch(IOException) { }
        catch(UnauthorizedAccessException) { }
    }
    string T(string en,string zh) { return chinese?zh:en; }

    public GlowForm()
    {
        chinese=InitialChinese();
        using(Stream stream=typeof(GlowForm).Assembly.GetManifestResourceStream("CursorGlow.ico"))
        {
            if(stream!=null)
                using(Icon embedded=new Icon(stream)) Icon=(Icon)embedded.Clone();
            else Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        AutoScaleMode=AutoScaleMode.None;
        Font=enBody;
        ForeColor=ink;BackColor=Color.FromArgb(250,251,253);
        ClientSize=new Size(UiScale.Px(600),UiScale.Px(590));
        MinimumSize=new Size(UiScale.Px(530),UiScale.Px(550));
        StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.Sizable;
        ShowInTaskbar=true;

        TableLayoutPanel root=new TableLayoutPanel();
        root.Dock=DockStyle.Fill;root.ColumnCount=1;root.RowCount=9;
        root.Padding=UiScale.Pad(24,20,24,20);
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(root);

        TableLayoutPanel header=new TableLayoutPanel();
        header.Dock=DockStyle.Fill;header.AutoSize=true;header.ColumnCount=2;header.RowCount=1;
        header.Margin=Padding.Empty;
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        title.AutoSize=true;title.Anchor=AnchorStyles.Left;title.Margin=Padding.Empty;
        title.ForeColor=ink;
        header.Controls.Add(title,0,0);

        TableLayoutPanel languageBox=new TableLayoutPanel();
        languageBox.AutoSize=true;languageBox.Dock=DockStyle.Fill;
        languageBox.ColumnCount=1;languageBox.RowCount=2;languageBox.Margin=Padding.Empty;
        languageLabel.AutoSize=true;languageLabel.ForeColor=muted;
        languageLabel.Font=enSmall;
        languageLabel.Margin=Padding.Empty;
        language.Anchor=AnchorStyles.Right;language.DropDownStyle=ComboBoxStyle.DropDownList;
        language.Width=UiScale.Px(132);language.Margin=Padding.Empty;
        language.Items.Add("English");language.Items.Add("简体中文");
        language.SelectedIndex=chinese?1:0;
        language.SelectedIndexChanged+=delegate {
            if(initializing) return;
            chinese=language.SelectedIndex==1;
            SaveLanguage(chinese);Localize();
        };
        languageBox.Controls.Add(languageLabel,0,0);languageBox.Controls.Add(language,0,1);
        header.Controls.Add(languageBox,1,0);
        root.Controls.Add(header,0,0);

        subtitle.AutoSize=true;subtitle.Dock=DockStyle.Fill;subtitle.ForeColor=muted;
        subtitle.Margin=UiScale.Pad(0,8,0,16);
        root.Controls.Add(subtitle,0,1);

        preview.Dock=DockStyle.Fill;preview.MinimumSize=new Size(0,UiScale.Px(120));
        preview.Margin=UiScale.Pad(0,0,0,14);
        root.Controls.Add(preview,0,2);

        TableLayoutPanel sizeBox=new TableLayoutPanel();
        sizeBox.AutoSize=true;sizeBox.Dock=DockStyle.Fill;sizeBox.ColumnCount=1;sizeBox.RowCount=2;
        sizeBox.Margin=UiScale.Pad(0,0,0,10);
        sizeBox.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        sizeLabel.AutoSize=true;sizeLabel.Margin=Padding.Empty;sizeLabel.ForeColor=ink;
        size.Minimum=50;size.Maximum=150;size.SmallChange=1;size.LargeChange=10;
        int preferredSize;bool preferredLinks,glowOn;Color preferredCursorColor,preferredGlowColor;
        StartupSettings.LoadPreferences(out preferredSize,out preferredLinks,
            out preferredCursorColor,out preferredGlowColor,out glowOn);
        cursorColor=preferredCursorColor;glowColor=preferredGlowColor;
        size.Value=CursorSettings.IsApplied ? CursorSettings.AppliedSize : preferredSize;
        preview.Percent=size.Value;preview.CursorColor=cursorColor;preview.GlowColor=glowColor;
        size.TickStyle=TickStyle.None;size.AutoSize=false;size.Height=UiScale.Px(28);
        size.Dock=DockStyle.Fill;size.Margin=Padding.Empty;
        size.ValueChanged+=delegate { preview.Percent=size.Value;preview.Invalidate();UpdateSizeLabel(); };
        sizeBox.Controls.Add(sizeLabel,0,0);sizeBox.Controls.Add(size,0,1);
        root.Controls.Add(sizeBox,0,3);

        TableLayoutPanel colorBox=new TableLayoutPanel();
        colorBox.AutoSize=true;colorBox.Dock=DockStyle.Fill;colorBox.ColumnCount=6;colorBox.RowCount=1;
        colorBox.Margin=UiScale.Pad(0,0,0,10);
        colorBox.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        colorBox.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        colorBox.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        colorBox.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        colorBox.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        colorBox.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        foreach(Label label in new Label[]{cursorColorLabel,glowColorLabel})
        {
            label.AutoSize=true;label.Anchor=AnchorStyles.Left;label.ForeColor=ink;
            label.Margin=UiScale.Pad(0,0,8,0);
        }
        foreach(Button button in new Button[]{cursorColorButton,glowColorButton})
        {
            button.AutoSize=false;button.Size=new Size(UiScale.Px(48),UiScale.Px(28));
            button.Margin=UiScale.Pad(0,0,8,0);button.FlatStyle=FlatStyle.Flat;
            button.FlatAppearance.BorderColor=Color.FromArgb(170,180,196);
        }
        resetColors.AutoSize=false;resetColors.Size=new Size(UiScale.Px(68),UiScale.Px(28));
        resetColors.Margin=Padding.Empty;resetColors.FlatStyle=FlatStyle.Flat;
        resetColors.FlatAppearance.BorderColor=Color.FromArgb(193,204,221);
        resetColors.BackColor=Color.White;
        cursorColorButton.Click+=delegate { PickColor(true); };
        glowColorButton.Click+=delegate { PickColor(false); };
        resetColors.Click+=delegate {
            cursorColor=CursorArt.DefaultCursorColor;glowColor=CursorArt.DefaultGlowColor;
            UpdateColorControls(true);
        };
        UpdateColorControls(false);
        colorBox.Controls.Add(cursorColorLabel,0,0);colorBox.Controls.Add(cursorColorButton,1,0);
        colorBox.Controls.Add(glowColorLabel,3,0);colorBox.Controls.Add(glowColorButton,4,0);
        colorBox.Controls.Add(resetColors,5,0);
        root.Controls.Add(colorBox,0,4);

        TableLayoutPanel checkRow=new TableLayoutPanel();
        checkRow.AutoSize=true;checkRow.Dock=DockStyle.Fill;checkRow.ColumnCount=3;checkRow.RowCount=1;
        checkRow.Margin=Padding.Empty;
        checkRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        checkRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        checkRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        links.AutoSize=true;links.Anchor=AnchorStyles.Left;
        links.Margin=UiScale.Pad(0,0,0,5);
        glowEnabled.AutoSize=true;glowEnabled.Anchor=AnchorStyles.Left;
        glowEnabled.Checked=glowOn;glowEnabled.Margin=UiScale.Pad(20,0,0,5);
        glowEnabled.CheckedChanged+=delegate { UpdateGlowEnabled(); };
        checkRow.Controls.Add(links,0,0);checkRow.Controls.Add(glowEnabled,1,0);
        root.Controls.Add(checkRow,0,5);

        startup.AutoSize=true;startup.Anchor=AnchorStyles.Left;
        startup.Margin=UiScale.Pad(0,0,0,12);
        startup.Checked=StartupSettings.Enabled;
        startup.CheckedChanged+=delegate {
            if(initializing) return;
            try
            {
                StartupSettings.SavePreferences(size.Value,links.Checked,cursorColor,glowColor,glowEnabled.Checked);
                StartupSettings.SetEnabled(startup.Checked);
            }
            catch(Exception ex)
            {
                initializing=true;startup.Checked=StartupSettings.Enabled;initializing=false;
                MessageBox.Show(this,T("Could not update Windows startup.","无法更新开机启动设置。")+
                    Environment.NewLine+ex.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }
        };
        root.Controls.Add(startup,0,6);

        TableLayoutPanel buttons=new TableLayoutPanel();
        buttons.Dock=DockStyle.Fill;buttons.AutoSize=true;buttons.ColumnCount=2;buttons.RowCount=1;
        buttons.Margin=Padding.Empty;
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        foreach(Button b in new Button[]{enable,restore})
        {
            b.AutoSize=true;b.AutoSizeMode=AutoSizeMode.GrowAndShrink;
            b.MinimumSize=new Size(0,UiScale.Px(42));b.Dock=DockStyle.Fill;
            b.Padding=UiScale.Pad(8,4,8,4);
            b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderColor=Color.FromArgb(193,204,221);
        }
        enable.Margin=UiScale.Pad(0,0,6,0);restore.Margin=UiScale.Pad(6,0,0,0);
        enable.BackColor=Color.FromArgb(35,50,77);enable.ForeColor=Color.White;
        enable.FlatAppearance.BorderSize=0;
        enable.Click+=delegate { EnableGlow(); };
        restore.BackColor=Color.White;restore.ForeColor=ink;
        restore.Click+=delegate { StopGlow(); };
        buttons.Controls.Add(enable,0,0);buttons.Controls.Add(restore,1,0);
        root.Controls.Add(buttons,0,7);

        status.AutoSize=true;status.Anchor=AnchorStyles.Left;status.ForeColor=muted;
        status.Font=enSmall;status.Margin=UiScale.Pad(0,10,0,0);
        root.Controls.Add(status,0,8);

        tray.Icon=Icon ?? SystemIcons.Application;tray.Text="CursorGlow";
        ContextMenuStrip menu=new ContextMenuStrip();
        openMenu.Click+=delegate { OpenWindow(); };
        exitMenu.Click+=delegate { ExitUtility(); };
        menu.Items.Add(openMenu);menu.Items.Add(exitMenu);tray.ContextMenuStrip=menu;
        tray.MouseClick+=delegate(object sender,MouseEventArgs e) {
            if(e.Button==MouseButtons.Left) OpenWindow();
        };
        FormClosing+=delegate(object sender,FormClosingEventArgs e) {
            if(!exitRequested && e.CloseReason==CloseReason.UserClosing)
            {
                e.Cancel=true;
                HideToTray();
                return;
            }
            if(active && !StopGlow()) e.Cancel=true;
        };
        FormClosed+=delegate { tray.Dispose(); };
        links.Checked=preferredLinks;
        initializing=false;Localize();tray.Visible=true;
    }

    void Localize()
    {
        Text="CursorGlow";
        title.Text=Text;
        SuspendLayout();
        Font=chinese?zhBody:enBody;
        title.Font=chinese?zhTitle:enTitle;
        languageLabel.Font=chinese?zhSmall:enSmall;
        status.Font=chinese?zhSmall:enSmall;
        subtitle.Text=T("Custom cursor colors with a soft halo.","自定义光标颜色，搭配柔和的光晕。");
        languageLabel.Text=T("Language","语言");
        cursorColorLabel.Text=T("Cursor color","鼠标颜色");
        glowColorLabel.Text=T("Glow color","光晕颜色");
        resetColors.Text=T("Reset","重置");
        help.SetToolTip(resetColors,T("Restore the default cursor and glow colors.",
            "恢复默认的黑色光标和蓝色光晕。"));
        UpdateGlowEnabled();
        links.Text=T("Use glow arrow on links","在链接上使用光晕箭头");
        glowEnabled.Text=T("Enable glow","开启光晕");
        help.SetToolTip(glowEnabled,T(
            "Uncheck to change only the cursor without the halo. Click Apply settings to take effect.",
            "取消勾选则只更换鼠标样式、不显示光晕。点击“应用设置”后生效。"));
        help.SetToolTip(links,T(
            "Checked shows the glow arrow instead of the Windows hand on links.",
            "勾选后，悬停在链接上会显示光晕箭头，取消勾选则显示 Windows 手形指针。"));
        startup.Text=T("Start with Windows and enable cursor","开机自动启动并启用光标");
        help.SetToolTip(startup,T(
            "Start in the background and enable the cursor when you sign in to Windows.",
            "登录 Windows 时在后台启动，并按当前设置启用光标。"));
        enable.Text=CursorSettings.IsApplied ? T("Apply settings","应用设置") : T("Enable cursor","启用光标");
        UpdateSizeLabel();
        restore.Text=T("Restore previous","恢复原光标");
        openMenu.Text=T("Open CursorGlow","打开 CursorGlow");
        exitMenu.Text=T("Exit CursorGlow","退出 CursorGlow");
        tray.Text=Text;
        UpdateStatus();
        ResumeLayout(true);
        PerformLayout();
    }
    void UpdateSizeLabel()
    {
        sizeLabel.Text=T("Cursor and glow size  ·  ","光标和光晕大小  ·  ")+size.Value+"%  (50–150%)";
    }
    static string HexColor(Color c)
    {
        return String.Format("#{0:X2}{1:X2}{2:X2}",c.R,c.G,c.B);
    }
    void PickColor(bool cursor)
    {
        using(ColorDialog dialog=new ColorDialog())
        {
            dialog.FullOpen=true;dialog.AnyColor=true;
            dialog.Color=cursor?cursorColor:glowColor;
            if(dialog.ShowDialog(this)!=DialogResult.OK) return;
            if(cursor) cursorColor=dialog.Color; else glowColor=dialog.Color;
            UpdateColorControls(true);
        }
    }
    void UpdateGlowEnabled()
    {
        preview.ShowGlow=glowEnabled.Checked;preview.Invalidate();
        glowColorButton.Enabled=enable.Enabled && glowEnabled.Checked;
        UpdateStatus();
        if(!initializing)
        {
            try { StartupSettings.SavePreferences(size.Value,links.Checked,cursorColor,glowColor,glowEnabled.Checked); }
            catch(IOException) { }
            catch(UnauthorizedAccessException) { }
        }
    }
    void UpdateColorControls(bool save)
    {
        cursorColorButton.BackColor=cursorColor;glowColorButton.BackColor=glowColor;
        preview.CursorColor=cursorColor;preview.GlowColor=glowColor;preview.Invalidate();
        help.SetToolTip(cursorColorButton,HexColor(cursorColor));
        help.SetToolTip(glowColorButton,HexColor(glowColor));
        if(save)
        {
            try { StartupSettings.SavePreferences(size.Value,links.Checked,cursorColor,glowColor,glowEnabled.Checked); }
            catch(IOException) { }
            catch(UnauthorizedAccessException) { }
        }
    }
    void UpdateStatus()
    {
        enable.Enabled=!CursorSettings.HasBackup || CursorSettings.IsApplied;
        links.Enabled=enable.Enabled;
        size.Enabled=enable.Enabled;
        cursorColorButton.Enabled=enable.Enabled;glowColorButton.Enabled=enable.Enabled && glowEnabled.Checked;
        resetColors.Enabled=enable.Enabled;
        restore.Enabled=active || CursorSettings.HasBackup;
        enable.Text=CursorSettings.IsApplied ? T("Apply settings","应用设置") : T("Enable cursor","启用光标");
        if(message==MessageState.Restored && !active && !CursorSettings.HasBackup)
            status.Text=T("Previous cursor settings restored.","已恢复原来的光标设置。");
        else if(active)
            status.Text=T("Active. Cursor and halo run while this utility is open.","已启用。程序运行期间会显示光标和光晕。");
        else if(CursorSettings.IsApplied && CursorSettings.HasBackup)
        {
            if(!glowEnabled.Checked)
                status.Text=T("Glow is off. Custom cursor only.","光晕已关闭，仅应用自定义光标。");
            else
                status.Text=T("A cursor is set. Apply settings to start the halo.",
                    "已设置光标。点击“应用设置”可开启光晕。");
        }
        else if(CursorSettings.HasBackup)
            status.Text=T("A backup is available. Restore it before enabling again.","发现备份。请先恢复原设置，再次启用。");
        else
            status.Text=T("Nothing changes until you select Enable cursor.","选择“启用光标”后才会更改设置。");
    }
    void EnableGlow()
    {
        try
        {
            StartupSettings.SavePreferences(size.Value,links.Checked,cursorColor,glowColor,glowEnabled.Checked);
            CursorSettings.Apply(links.Checked,size.Value,cursorColor);
            if(overlay!=null) { overlay.Dispose();overlay=null; }
            active=false;message=MessageState.Active;
            if(glowEnabled.Checked)
            {
                try { overlay=new GlowOverlay(size.Value,glowColor);overlay.Start(true);active=true; }
                catch { StopGlow();throw; }
            }
            tray.Visible=true;UpdateStatus();HideToTray();
        }
        catch(Exception ex)
        {
            UpdateStatus();
            MessageBox.Show(this,T("Could not enable the cursor.","无法启用光标。")+
                Environment.NewLine+ex.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }
    }
    void HideToTray()
    {
        Hide();
        ShowInTaskbar=false;
    }
    public void OpenWindow()
    {
        ShowInTaskbar=true;
        WindowState=FormWindowState.Normal;
        Show();
        Activate();
    }
    public void StartFromStartup()
    {
        if(!StartupSettings.Enabled || (CursorSettings.HasBackup && !CursorSettings.IsApplied))
        {
            OpenWindow();
            return;
        }
        HideToTray();
        EnableGlow();
        if(!active) OpenWindow();
    }
    bool StopGlow()
    {
        try
        {
            if(overlay!=null) { overlay.Dispose();overlay=null; }
            if(CursorSettings.HasBackup) CursorSettings.Restore();
            active=false;message=MessageState.Restored;UpdateStatus();return true;
        }
        catch(Exception ex)
        {
            UpdateStatus();
            MessageBox.Show(this,T("Could not restore the saved settings.","无法恢复备份的设置。")+
                Environment.NewLine+ex.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return false;
        }
    }
    void ExitUtility()
    {
        if((active || (CursorSettings.HasBackup && CursorSettings.IsApplied)) && !StopGlow()) return;
        exitRequested=true;
        Close();
    }
}

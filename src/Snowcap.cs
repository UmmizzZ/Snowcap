using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Snowcap")]
[assembly: AssemblyDescription("Christmas decorations for the Windows Codex composer")]
[assembly: AssemblyCompany("Snowcap")]
[assembly: AssemblyProduct("Snowcap")]
[assembly: AssemblyVersion("1.0.1.0")]
[assembly: AssemblyFileVersion("1.0.1.0")]

namespace Snowcap
{
    internal sealed class SnowApp : ApplicationContext
    {
        const string Command = @"Local\Snowcap.87717be9.Quit";
        readonly Composer locator = new Composer();
        readonly Layer snow = new Layer("Snow",true);
        readonly Layer hat = new Layer("Hat",false);
        readonly Layer card = new Layer("Wish",false);
        readonly NotifyIcon tray;
        readonly ContextMenuStrip menu = new ContextMenuStrip();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly EventWaitHandle stop;
        readonly ToolStripMenuItem pause, onlyHat, smallHat, pass, motion;
        bool expanded, visibleCard, dark, dirty=true;
        Size last = Size.Empty;
        float factor;
        IntPtr host;
        long cardTime, cardUntil, lastFrame;
        string status;

        static string T(string cn, string en) { return Art.T(cn,en); }
        ToolStripMenuItem Option(string cn, string en, bool initial)
        {
            var item = new ToolStripMenuItem(T(cn,en)) { CheckOnClick=true, Checked=initial };
            menu.Items.Add(item);
            item.CheckedChanged += delegate {
                expanded=false;
                dirty=true;
                locator.Paused=pause.Checked;
                hat.SetPassthrough(pass.Checked);
                if(pause.Checked) HideAll();
            };
            return item;
        }

        void AddThemeMenu()
        {
            var parent = new ToolStripMenuItem(T("外观","Appearance"));
            string[] names = { T("跟随 Codex","Match Codex"),T("浅色","Light"),T("深色","Dark") };
            for (int i=0; i<names.Length; ++i)
            {
                var mode=(ThemeMode)i;
                var item=new ToolStripMenuItem(names[i]) { Checked=(mode==ThemeMode.Automatic) };
                item.Click += delegate {
                    foreach (ToolStripMenuItem choice in parent.DropDownItems)
                        choice.Checked=choice==item;
                    locator.Appearance.Mode=mode;
                    locator.Appearance.Refresh();
                    dirty=true;
                };
                parent.DropDownItems.Add(item);
            }
            menu.Items.Add(parent);
        }

        internal SnowApp(EventWaitHandle exit)
        {
            stop = exit;
            menu.Items.Add("Snowcap  1.0.1", null).Enabled=false;
            menu.Items.Add(new ToolStripSeparator());
            AddThemeMenu();
            pause = Option("暂停显示","Pause decorations", false);
            onlyHat = Option("只显示帽子","Hat only",false);
            smallHat = Option("小号帽子","Smaller hat",false);
            pass = Option("鼠标穿透帽子","Click through hat",false);
            motion = Option("祝福卡飘雪","Snowfall on greeting", SystemInformation.IsMenuAnimationEnabled);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(T("退出 Snowcap","Quit Snowcap"),null,delegate { ExitThread(); });
            tray = new NotifyIcon {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application,
                Text = T("Snowcap · 等待 Codex 输入框","Snowcap · Waiting for Codex"),
                ContextMenuStrip = menu, Visible=true
            };
            tray.DoubleClick += delegate { pause.Checked=!pause.Checked; };
            hat.Tapped = delegate {
                if(pass.Checked) return;
                expanded=!expanded;
                if (expanded) locator.Appearance.Refresh();
                cardTime=clock.ElapsedMilliseconds;
                cardUntil=cardTime+18000;
                lastFrame=-1000;
                dirty=true;
                Tick();
            };
            card.Tapped = delegate { expanded=false; dirty=true; Tick(); };
            locator.Start();
            timer.Interval=50;
            timer.Tick += delegate { Tick(); };
            timer.Start();
        }
        void Status(string text)
        {
            if (status==text) return;
            status=text;
            tray.Text="Snowcap · "+text;
        }
        void HideAll()
        {
            snow.Off(); card.Off(); hat.Off();
            expanded=false;
            visibleCard=false;
            host=IntPtr.Zero;
            dirty=true;
        }
        void Tick()
        {
            if (stop.WaitOne(0)) { ExitThread(); return; }
            try
            {
                var box = locator.Current;
                if (pause.Checked || box==null || !box.Recent || Composer.GetForegroundWindow()!=box.Window)
                {
                    HideAll();
                    Status(pause.Checked ? T("已暂停","Paused") : T("等待 Codex 输入框","Waiting for Codex"));
                    return;
                }
                Draw(box);
                Status(T("右键设置或退出","Right-click for options"));
            }
            catch (Win32Exception) { HideAll(); Status(T("等待可用桌面","Waiting for desktop")); }
            catch (ExternalException) { HideAll(); Status(T("暂时无法绘制","Drawing paused")); }
        }

        void Draw(Layout layout)
        {
            var rect=layout.Box;
            float z=layout.Zoom;
            int x=rect.Left, y=rect.Top;
            long now=clock.ElapsedMilliseconds;
            if (host!=layout.Window || now>=cardUntil) expanded=false;
            bool redraw=dirty || factor!=z || last!=rect.Size || host!=layout.Window || dark!=layout.Dark;
            dark=layout.Dark;
            factor=z; last=rect.Size; host=layout.Window;
            dirty=false;

            if (onlyHat.Checked) snow.Off();
            else
            {
                using(var image=redraw ? Art.Frost(rect.Width,rect.Height,z,!dark) : null)
                    snow.Present(new Point(x-Art.Px(2,z),y-Art.Px(Art.Top,z)),image);
            }
            var monitor = Screen.FromRectangle(rect).Bounds;
            int width = (smallHat.Checked || rect.Width/z<285) ? 52 : Art.HatWidth;
            int hatHeight=Art.Px(width*.75f,z);
            int cardY=y-Art.Px(Art.CardHeight+5,z);
            if (cardY-hatHeight+Art.Px(12,z)<monitor.Top || rect.Width/z<193) expanded=false;
            if (expanded)
            {
                bool refresh=redraw || !visibleCard || (motion.Checked && now-lastFrame>=78);
                if(refresh) lastFrame=now;
                using(var image=refresh ? Art.Card(rect.Width,z,motion.Checked ? (now-cardTime)/1000f : 0,!dark) : null)
                    card.Present(new Point(x,cardY),image);
            }
            else card.Off();

            int hx=Math.Max(monitor.Left,x-Art.Px(width*.36f,z));
            int hy=(expanded?cardY:y)-hatHeight+Art.Px(expanded?17:12,z);
            if(hy>=monitor.Top)
            {
                using(var image=redraw || expanded!=visibleCard ? Art.Hat(z,width) : null)
                    hat.Present(new Point(hx,hy),image);
            }
            else hat.Off();
            visibleCard=expanded;
        }
        protected override void ExitThreadCore()
        {
            locator.Stopping=true;
            timer.Stop();
            timer.Dispose();
            tray.Visible=false;
            tray.Dispose();
            menu.Dispose();
            snow.Dispose(); hat.Dispose(); card.Dispose();
            base.ExitThreadCore();
        }

        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr context);
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length==1 && args[0]=="--stop")
            {
                EventWaitHandle evt;
                if (EventWaitHandle.TryOpenExisting(Command,out evt)) using(evt) evt.Set();
                return 0;
            }
            if (args.Length!=0) return 2;
            bool created;
            using (var stop = new EventWaitHandle(false,EventResetMode.ManualReset,Command,out created))
            {
                if(!created) return 0;
                try { SetProcessDpiAwarenessContext(new IntPtr(-4)); }
                catch (EntryPointNotFoundException) { SetProcessDPIAware(); }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new SnowApp(stop));
            }
            return 0;
        }
    }
}

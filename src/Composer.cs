using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;

namespace Snowcap
{
    // The worker exclusively owns the UIA objects. The drawing thread only sees
    // immutable snapshots of geometry and theme. No chat content is queried.
    internal sealed class Layout
    {
        internal readonly IntPtr Window;
        internal readonly Rectangle Box;
        internal readonly float Zoom;
        internal readonly long At = Stopwatch.GetTimestamp();
        internal readonly bool Dark;
        internal Layout(IntPtr win, Rectangle box, float zoom, bool dark)
        {
            Window = win; Box = box; Zoom = zoom; Dark = dark;
        }
        internal bool Recent
        {
            get { return (Stopwatch.GetTimestamp() - At) < Stopwatch.Frequency * 1.35; }
        }
    }

    internal sealed class Composer
    {
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr handle, out uint id);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr handle);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr handle);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int size);

        internal volatile Layout Current;
        internal readonly Theme Appearance = new Theme();
        internal volatile bool Stopping, Paused;
        IntPtr window;
        AutomationElement root, editor, frame;
        DateTime retry;
        bool eligible;

        internal void Start()
        {
            var worker = new Thread(Run);
            worker.IsBackground = true;
            worker.SetApartmentState(ApartmentState.MTA);
            worker.Start();
        }

        static bool IsDesktopApp(IntPtr h)
        {
            uint pid;
            GetWindowThreadProcessId(h, out pid);
            if (pid == 0) return false;
            using (var p = Process.GetProcessById((int)pid))
            {
                if (!String.Equals(p.ProcessName, "Codex", StringComparison.OrdinalIgnoreCase) &&
                    !String.Equals(p.ProcessName, "ChatGPT", StringComparison.OrdinalIgnoreCase)) return false;
            }
            var cls = new StringBuilder(128);
            GetClassName(h, cls, cls.Capacity);
            return cls.ToString().StartsWith("Chrome_WidgetWin", StringComparison.Ordinal);
        }

        void Run()
        {
            while (!Stopping)
            {
                try
                {
                    var h = GetForegroundWindow();
                    Current = Paused || h == IntPtr.Zero || IsIconic(h) ? null : Inspect(h);
                }
                catch (Exception)
                {
                    // UIA providers disappear on tab changes and when the app exits.
                    window = IntPtr.Zero;
                    Current = null;
                }
                Thread.Sleep(Current != null ? 145 : 320);
            }
        }

        internal Layout Inspect(IntPtr h)
        {
            if (window != h)
            {
                Appearance.Refresh();
                window = h;
                editor = frame = root = null;
                retry = DateTime.MinValue;
                eligible = IsDesktopApp(h);
            }
            if (!eligible) return null;

            float dpi = Math.Max(1f, GetDpiForWindow(h) / 96f);
            if (editor != null)
            {
                Layout last = Measure(h, dpi, editor, frame);
                if (last != null) return last;
                editor = frame = null;
                retry = DateTime.MinValue;
            }
            if (DateTime.UtcNow < retry) return null;
            retry = DateTime.UtcNow.AddMilliseconds(1200);
            if (root == null) root = AutomationElement.FromHandle(h);
            if (root == null) return null;

            var condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit);
            AutomationElementCollection fields = root.FindAll(TreeScope.Descendants, condition);
            Layout best = null;
            foreach (AutomationElement field in fields)
            {
                if (field.Current.ClassName.IndexOf("ProseMirror", StringComparison.OrdinalIgnoreCase) < 0) continue;
                AutomationElement parent = field;
                for (int i = 0; i != 7; ++i)
                {
                    parent = TreeWalker.RawViewWalker.GetParent(parent);
                    if (parent == null) break;
                    string cls = parent.Current.ClassName ?? "";
                    if (cls.IndexOf("ComposerLayoutBody", StringComparison.OrdinalIgnoreCase) < 0 &&
                        cls.IndexOf("composer", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    Layout layout = Measure(h, dpi, field, parent);
                    if (layout == null) continue;
                    if (best == null || layout.Box.Bottom > best.Box.Bottom || field.Current.HasKeyboardFocus)
                    {
                        editor = field;
                        frame = parent;
                        best = layout;
                        if (field.Current.HasKeyboardFocus) return best;
                    }
                    break;
                }
            }
            return best;
        }

        Layout Measure(IntPtr h, float dpi, AutomationElement field, AutomationElement container)
        {
            if (field.Current.IsOffscreen || container.Current.IsOffscreen) return null;
            var box = container.Current.BoundingRectangle;
            var text = field.Current.BoundingRectangle;
            var app = root.Current.BoundingRectangle;
            if (box.IsEmpty || app.IsEmpty || text.IsEmpty || text.Width < 80 || text.Height < 4 ||
                box.Width < 145 * dpi || box.Height < 42 * dpi || box.Height > app.Height * .90 ||
                box.Width > 6400 || box.Height > 3600 || !app.Contains(box.Left + box.Width / 2, box.Top) ||
                box.Left < app.Left - 2 || box.Right > app.Right + 2 || box.Bottom > app.Bottom + 2 ||
                text.Left < box.Left - 2 || text.Right > box.Right + 2 || text.Top < box.Top - 3 ||
                text.Bottom > box.Bottom + 3 || box.Width - text.Width > 140 * dpi) return null;
            // The current desktop composer has ~12 logical pixels of inset on
            // each side. Limit how much atypical app padding can change scale.
            double inset = (box.Width - text.Width) / 24.0;
            float zoom = (float)Math.Max(dpi * .80, Math.Min(dpi * 1.25, inset));
            if (inset < .6) zoom = dpi;
            var rect = Rectangle.FromLTRB((int)Math.Round(box.Left), (int)Math.Round(box.Top),
                                          (int)Math.Round(box.Right), (int)Math.Round(box.Bottom));
            return new Layout(h, rect, zoom, Appearance.IsDark(h,rect,text.Top,zoom));
        }
    }
}

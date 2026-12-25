using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Snowcap
{
    // A layered, non-activating tool window. Fully transparent pixels do not
    // take mouse input. WS_EX_TRANSPARENT passes even painted pixels through.
    internal sealed class Layer : Form
    {
        const int Transparent = 0x20;
        const int NoActivate = 0x08000000;
        const int Layered = 0x80000;
        const int ToolWindow = 0x80;
        static readonly IntPtr TopMostHandle = new IntPtr(-1);
        bool pass;
        bool shown;
        Point at;
        internal Action Tapped;

        [StructLayout(LayoutKind.Sequential, Pack=1)]
        struct Blend { public byte Operation, Flags, Opacity, Format; }
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr window);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr window, IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
        [DllImport("user32.dll", SetLastError=true)] static extern bool UpdateLayeredWindow(
            IntPtr h, IntPtr screen, ref Point position, ref Size size, IntPtr src,
            ref Point origin, uint key, ref Blend blend, uint flags);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll",SetLastError=true)] static extern bool SetWindowPos(
            IntPtr h, IntPtr after, int x, int y, int width, int height, uint flags);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int offset);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int offset, int value);

        internal Layer(string name, bool transparent)
        {
            pass = transparent;
            Text = "Snowcap " + name;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            Cursor = Cursors.Hand;
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                var p = base.CreateParams;
                p.ExStyle |= NoActivate | Layered | ToolWindow | (pass ? Transparent : 0);
                return p;
            }
        }
        internal void SetPassthrough(bool value)
        {
            pass = value;
            if (!IsHandleCreated) return;
            int ex = GetWindowLong(Handle,-20);
            SetWindowLong(Handle,-20,pass ? ex | Transparent : ex & ~Transparent);
        }
        protected override void WndProc(ref Message m)
        {
            if(m.Msg==0x21) { m.Result=new IntPtr(3); return; } // MA_NOACTIVATE
            if(m.Msg==0x202 && !pass && Tapped!=null) { Tapped(); return; }
            base.WndProc(ref m);
        }
        internal void Off()
        {
            if (!shown) return;
            ShowWindow(Handle,0);
            shown=false;
        }
        internal void Present(Point position, Bitmap image)
        {
            if (image!=null)
            {
                IntPtr screen=GetDC(IntPtr.Zero), source=CreateCompatibleDC(screen);
                IntPtr hb=IntPtr.Zero, old=IntPtr.Zero;
                try
                {
                    hb=image.GetHbitmap(Color.FromArgb(0));
                    old=SelectObject(source,hb);
                    var zero=Point.Empty;
                    var size=image.Size;
                    var blend=new Blend { Opacity=255, Format=1 };
                    if (!UpdateLayeredWindow(Handle,screen,ref position,ref size,source,ref zero,0,ref blend,2))
                        throw new Win32Exception(Marshal.GetLastWin32Error());
                }
                finally
                {
                    if(old!=IntPtr.Zero) SelectObject(source,old);
                    if(hb!=IntPtr.Zero) DeleteObject(hb);
                    DeleteDC(source);
                    ReleaseDC(IntPtr.Zero,screen);
                }
            }
            if (!shown || at!=position)
            {
                if (!SetWindowPos(Handle,TopMostHandle,position.X,position.Y,0,0,0x51)) // NoSize | NoActivate | Show
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                shown=true;
                at=position;
            }
        }
    }
}

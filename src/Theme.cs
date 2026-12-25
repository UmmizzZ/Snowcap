using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;

namespace Snowcap
{
    internal enum ThemeMode { Automatic, Light, Dark }

    // Only the locator worker samples colors. Never request an image or read
    // the editor. Candidate points must be in the space ABOVE its text bounds.
    internal sealed class Theme
    {
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
        [DllImport("gdi32.dll")] static extern uint GetPixel(IntPtr dc,int x,int y);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hwnd,uint flags);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd,int attribute,out int val,int size);

        internal volatile ThemeMode Mode;
        IntPtr lastWindow;
        bool dark;
        long next;
        int refresh;
        internal void Refresh() { Interlocked.Exchange(ref refresh,1); }

        internal bool IsDark(IntPtr window, Rectangle box, double textTop, float zoom)
        {
            var mode=Mode;
            if (mode!=ThemeMode.Automatic) return mode==ThemeMode.Dark;
            long now=Stopwatch.GetTimestamp();
            if (window!=lastWindow)
            {
                lastWindow=window;
                int hint;
                dark=DwmGetWindowAttribute(window,20,out hint,sizeof(int))==0 && hint!=0;
                next=0;
            }
            if (Interlocked.Exchange(ref refresh,0)==0 && now<next) return dark;
            bool? choice=FromPadding(window,box,textTop,zoom);
            if (choice.HasValue) dark=choice.Value;
            next=now+Stopwatch.Frequency*(choice.HasValue ? 2:1);
            return dark;
        }

        internal static bool? Classify(uint first, uint second, uint third)
        {
            int bright=0,dim=0;
            foreach (uint color in new[]{first,second,third})
            {
                if (color==0xffffffff) continue; // CLR_INVALID
                // Windows COLORREF is 0x00BBGGRR.
                uint value=299*(color&255)+587*((color>>8)&255)+114*((color>>16)&255);
                if (value>=150000) ++bright;
                if (value<=115000) ++dim;
            }
            if (bright>=2) return false;
            if (dim>=2) return true;
            return null;
        }

        static bool? FromPadding(IntPtr window,Rectangle box,double textTop,float zoom)
        {
            int y=box.Top+(int)Math.Round(7*zoom);
            if (y+2*zoom>=textTop || Composer.GetForegroundWindow()!=window) return null;
            IntPtr dc=GetDC(IntPtr.Zero);
            if (dc==IntPtr.Zero) return null;
            try
            {
                uint[] swatches=new uint[3];
                for (int i=0;i<3;i++)
                {
                    int x=box.Left+box.Width*(38+12*i)/100;
                    if (GetAncestor(WindowFromPoint(new Point(x,y)),2)!=window ||
                        Composer.GetForegroundWindow()!=window) return null;
                    swatches[i]=GetPixel(dc,x,y);
                }
                return Classify(swatches[0],swatches[1],swatches[2]);
            }
            finally { ReleaseDC(IntPtr.Zero,dc); }
        }
    }
}

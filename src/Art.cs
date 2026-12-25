using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Reflection;

namespace Snowcap
{
    internal static class Art
    {
        internal const int Top = 19;
        internal const int CardHeight = 111;
        internal const int HatWidth = 72;
        internal static readonly bool Zh = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";
        internal static string T(string cn, string en) { return Zh ? cn : en; }

        static readonly Bitmap hat = ReadHat();
        static Bitmap ReadHat()
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("hat.png"))
            using (var source = new Bitmap(stream)) return new Bitmap(source);
        }

        internal static Bitmap Canvas(int w, int h)
        {
            return new Bitmap(Math.Max(1, w), Math.Max(1, h), PixelFormat.Format32bppPArgb);
        }
        internal static Graphics GraphicsFor(Bitmap bitmap, float zoom)
        {
            Graphics g = Graphics.FromImage(bitmap);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.ScaleTransform(zoom, zoom);
            return g;
        }
        internal static int Px(float px, float zoom)
        {
            return (int)Math.Round(px * zoom);
        }
        internal static GraphicsPath Round(float x, float y, float w, float h, float r)
        {
            GraphicsPath p = new GraphicsPath();
            float d = 2 * Math.Min(r, Math.Min(w, h) / 2);
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
        static void PointOfLight(Graphics g, SolidBrush brush, float x, float y, float size, int alpha, bool light)
        {
            brush.Color = light ? Color.FromArgb(alpha, 103, 158, 210) : Color.FromArgb(alpha, 231, 244, 255);
            g.FillEllipse(brush, x - size / 2, y - size / 2, size, size);
        }
        static float R(Random random) { return (float)random.NextDouble(); }

        // Reuse one silhouette across sizes, preserving transparent fur edges.
        internal static Bitmap Hat(float zoom, int width)
        {
            int w = Px(width, zoom), h = Px(width * .75f, zoom);
            var bmp = Canvas(w, h);
            using (var g = GraphicsFor(bmp, 1))
                g.DrawImage(hat, new Rectangle(0, 0, w, h), 0, 0, hat.Width, hat.Height, GraphicsUnit.Pixel);
            return bmp;
        }

        internal static Bitmap Frost(int width, int height, float zoom, bool light)
        {
            var bmp = Canvas(width + Px(4, zoom), height + Px(Top + 2, zoom));
            float w = width / zoom, h = height / zoom;
            var rng = new Random(1225);
            using (var g = GraphicsFor(bmp, zoom))
            using (var brush = new SolidBrush(Color.White))
            using (var clip = Round(.5f, .5f, w-1, h-1, 21))
            {
                g.TranslateTransform(2, Top);
                // Tufts of snow build up unevenly with a slight overhang.
                using (var shelf = new GraphicsPath())
                {
                    float end = w - 12;
                    shelf.AddBezier(9, 3, 13, .3f, 16, -1.8f, 23, -2.2f);
                    float x = 23, y = -2.2f;
                    while (x < end - 15)
                    {
                        float nx = Math.Min(end - 15, x + 3 + R(rng)*9);
                        float ny = -1.8f - R(rng)*1.4f - .33f*(float)Math.Sin(nx/17);
                        shelf.AddBezier(x,y,x+(nx-x)*.4f,y,nx-(nx-x)*.4f,ny,nx,ny);
                        x=nx; y=ny;
                    }
                    shelf.AddBezier(x,y,end-6,-2,end+2,1,end+4,4);
                    shelf.AddBezier(end+4,4,end,2,end-5,1,end-12,1.1f);
                    shelf.AddLine(end-12,1.1f,23,1.1f);
                    shelf.AddBezier(23,1.1f,16,1.1f,12,2,9,3);
                    shelf.CloseFigure();
                    using (var snow = new LinearGradientBrush(new RectangleF(0,-4,1,9),
                            Color.FromArgb(255,253,254,255),light ? Color.FromArgb(239,140,186,227) : Color.FromArgb(221,160,190,218),90))
                        g.FillPath(snow, shelf);
                    using (var rim = new Pen(Color.FromArgb(105,139,172,206),.55f)) g.DrawPath(rim,shelf);
                }
                // A few suspended grains just above the ridge.
                for (int j=0; j<w/22; j++)
                    PointOfLight(g,brush,20+R(rng)*(w-40),-4-9*R(rng),.5f+R(rng)*1.25f,40+rng.Next(100),light);
                g.SetClip(clip);
                var state = g.Save();
                g.TranslateTransform(w,0);
                g.ScaleTransform(-1,1);
                Corner(g, rng, brush, Math.Min(w*.31f,144), Math.Min(82,h*.84f), 1f,light);
                g.Restore(state);
                state = g.Save();
                g.TranslateTransform(0,h);
                g.ScaleTransform(1,-1);
                Corner(g, rng, brush, Math.Min(w*.18f,78), Math.Min(51,h*.56f), .56f,light);
                g.Restore(state);
                using(var edge = new Pen(Color.FromArgb(66,173,205,236),1.6f)) g.DrawPath(edge,clip);
            }
            return bmp;
        }

        // Local coordinates run inward from a corner. Keep the core transparent
        // so fine text and the toolbar remain legible on either background.
        static void Corner(Graphics g, Random rng, SolidBrush brush, float width, float height, float strength, bool light)
        {
            using(var mist = new GraphicsPath())
            {
                mist.AddEllipse(-width, -height, 2*width, 2*height);
                using(var fog = new PathGradientBrush(mist))
                {
                    fog.CenterColor=Color.FromArgb((int)((light?94:62)*strength),168,209,245);
                    fog.SurroundColors=new[]{Color.FromArgb(0,160,204,235)};
                    g.FillPath(fog,mist);
                }
            }
            using (var ink = new Pen(Color.AliceBlue,.52f))
            {
                for(int i=0; i<44; i++)
                {
                    float x = R(rng)*width*.55f, y = 0;
                    bool side = i%3==0;
                    if (side) { y=R(rng)*height*.67f; x=0; }
                    float length = 4 + (float)Math.Pow(R(rng),2)*(side?18:23);
                    double angle = (side ? 0 : Math.PI/2) + R(rng)*1.48-.74;
                    int a=(int)((14+R(rng)*63)*strength);
                    ink.Color = light ? Color.FromArgb(a,90,152,207) : Color.FromArgb(a,209,232,255);
                    Crystal(g, ink, x, y, length, angle);
                }
            }
            for (int j=0; j<(int)(1450*strength); ++j)
            {
                float x = R(rng), y = R(rng);
                x *= x; y *= y;
                float weight = (float)Math.Pow(1-Math.Min(1, x*.8f+y*.78f),1.65);
                if(weight < .06f) continue;
                float size = .38f+(float)Math.Pow(R(rng),3)*1.5f;
                PointOfLight(g,brush,x*width,y*height,size,(int)((50+R(rng)*160)*weight*strength),light);
            }
        }
        static void Crystal(Graphics g, Pen pen, float x, float y, float length, double angle)
        {
            float dx=(float)Math.Cos(angle), dy=(float)Math.Sin(angle);
            g.DrawLine(pen,x,y,x+dx*length,y+dy*length);
            for(int i=1;i<=5;i++)
            {
                float b=length*(.23f-.027f*i);
                float px=x+dx*i*length/6, py=y+dy*i*length/6;
                g.DrawLine(pen,px,py,px+(dx-dy*.82f)*b,py+(dy+dx*.82f)*b);
                g.DrawLine(pen,px,py,px+(dx+dy*.82f)*b,py+(dy-dx*.82f)*b);
            }
        }

        internal static void Label(Graphics g, string text, float x, float cy, float size, bool bold, Color color, bool center)
        {
            using(var font = new Font(Zh ? "Microsoft YaHei UI" : "Segoe UI", size,
                                      bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
            using(var brush = new SolidBrush(color))
            using(var format = new StringFormat(StringFormat.GenericTypographic))
            {
                format.Alignment = center ? StringAlignment.Center : StringAlignment.Near;
                format.LineAlignment = StringAlignment.Center;
                format.FormatFlags |= StringFormatFlags.NoWrap;
                g.DrawString(text, font, brush, x, cy, format);
            }
        }
        internal static void Snowflake(Graphics g,float x,float y,float r,bool light)
        {
            using (var pen = new Pen(light ? Color.FromArgb(48,106,167) : Color.FromArgb(224,235,248,255),1.24f))
            {
                pen.StartCap=pen.EndCap=LineCap.Round;
                var save = g.Save();
                g.TranslateTransform(x,y);
                for(int i=0; i<6; ++i)
                {
                    g.RotateTransform(60);
                    g.DrawLine(pen,0,0,r,0);
                    g.DrawLine(pen,r*.55f,0,r*.81f,-r*.23f);
                    g.DrawLine(pen,r*.55f,0,r*.81f,r*.23f);
                }
                g.Restore(save);
            }
        }

        internal static Bitmap Card(int width, float zoom, float seconds, bool light)
        {
            float w=width/zoom, h=CardHeight;
            var bmp=Canvas(width,Px(h,zoom));
            var rng=new Random(2412);
            using(var g = GraphicsFor(bmp,zoom))
            using(var body = Round(.5f,.5f,w-1,h-1,17))
            using(var brush = new SolidBrush(Color.FromArgb(255,25,26,31)))
            using(var pen = new Pen(light ? Color.FromArgb(207,221,236) : Color.FromArgb(255,49,51,58),1))
            {
                if (light)
                {
                    using (var paper = new LinearGradientBrush(new RectangleF(0,0,w,h),
                        Color.FromArgb(254,255,255), Color.FromArgb(238,246,255), 14))
                        g.FillPath(paper, body);
                }
                else g.FillPath(brush,body);
                g.DrawPath(pen,body);
                g.SetClip(body);
                bool small=w<345;
                float tx = small?18:61;
                for(int i=0;i<w*.052f;i++)
                {
                    float speed = 6 + R(rng)*15;
                    float x = (w*R(rng)+4*(float)Math.Sin(seconds*.6+i));
                    float y = (R(rng)*(h+4)+seconds*speed)%(h+4)-2;
                    int alpha = x<tx+246 ? 36 : 72+rng.Next(99);
                    PointOfLight(g,brush,x,y,1.1f+R(rng)*1.8f,alpha,light);
                }
                if (!small)
                {
                    brush.Color=light ? Color.FromArgb(228,240,254) : Color.FromArgb(255,42,44,52);
                    using(var tile=Round(16,17,33,33,10))g.FillPath(brush,tile);
                    Snowflake(g,32.5f,33.5f,9,light);
                }
                Label(g,T("圣诞快乐！","Merry Christmas!"),tx,23,14,true,light ? Color.FromArgb(24,36,51) : Color.White,false);
                string line=small?T("愿你今天一切顺利。","Have a lovely day."):T("愿你写的代码一次就跑通。","May your tests pass on the first try.");
                Label(g,line,tx,45,12.5f,false,light ? Color.FromArgb(66,86,108) : Color.FromArgb(185,193,206),false);
                float bw=Zh?82:92;
                brush.Color=Color.FromArgb(47,105,224);
                using(var button=Round(tx,65,bw,29,14.5f))g.FillPath(brush,button);
                Label(g,T("收下祝福","Thank you"),tx+bw/2,79,12,true,Color.White,true);
                pen.Color=light ? Color.FromArgb(92,110,132) : Color.FromArgb(172,177,187); pen.Width=1.25f;
                g.DrawLine(pen,w-27,18,w-19,26);
                g.DrawLine(pen,w-27,26,w-19,18);
            }
            return bmp;
        }
    }
}

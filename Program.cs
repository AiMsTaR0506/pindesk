using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PinDesk
{
    static class Native
    {
        public const int GWL_STYLE = -16;
        public const int GWL_EXSTYLE = -20;
        public const int WS_CHILD = 0x40000000;
        public const int WS_POPUP = unchecked((int)0x80000000);
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const int WS_EX_APPWINDOW = 0x00040000;
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_FRAMECHANGED = 0x0020;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const int SW_RESTORE = 9;
        public const int SW_SHOWNOACTIVATE = 4;
        public const int WH_MOUSE_LL = 14;
        public const int WM_LBUTTONUP = 0x0202;

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X; public int Y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public int mouseData;
            public int flags;
            public int time;
            public IntPtr dwExtraInfo;
        }

        public delegate bool EnumProc(IntPtr hWnd, IntPtr lParam);
        public delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string win);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, IntPtr l,
                                                       uint flags, uint timeout, out IntPtr result);
        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumProc cb, IntPtr l);
        [DllImport("user32.dll")]
        public static extern bool EnumChildWindows(IntPtr parent, EnumProc cb, IntPtr l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr h, StringBuilder sb, int max);
        [DllImport("user32.dll")]
        public static extern IntPtr SetParent(IntPtr child, IntPtr parent);
        [DllImport("user32.dll")]
        public static extern IntPtr GetParent(IntPtr h);
        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr h, int idx);
        [DllImport("user32.dll")]
        public static extern int SetWindowLong(IntPtr h, int idx, int val);
        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")]
        public static extern bool ScreenToClient(IntPtr h, ref POINT p);
        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")]
        public static extern IntPtr SetWindowsHookEx(int idHook, HookProc fn, IntPtr hMod, uint tid);
        [DllImport("user32.dll")]
        public static extern bool UnhookWindowsHookEx(IntPtr hk);
        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hk, int nCode, IntPtr wp, IntPtr lp);
        [DllImport("user32.dll")]
        public static extern uint GetDoubleClickTime();
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        public static extern IShellItemImageFactory SHCreateItemFromParsingName(
            string path, IntPtr pbc, ref Guid riid);
        [DllImport("gdi32.dll")]
        public static extern bool DeleteObject(IntPtr hObject);
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct SIZE { public int cx; public int cy; public SIZE(int w, int h) { cx = w; cy = h; } }

    [Flags]
    public enum SIIGBF
    {
        RESIZETOFIT = 0x00,
        BIGGERSIZEOK = 0x01,
        MEMORYONLY = 0x02,
        ICONONLY = 0x04,
        THUMBNAILONLY = 0x08,
        INCACHEONLY = 0x20
    }

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IShellItemImageFactory
    {
        int GetImage(SIZE size, SIIGBF flags, out IntPtr phbm);
    }

    class Item
    {
        public string Id = "";
        public string Type = "note";     // note / image / doc
        public string Path = "";         // 文档原始路径
        public string Label = "";
        public int X = 200, Y = 200, Width = 320;
        public bool Locked = true;
        public string FontName = "Microsoft YaHei UI";
        public float FontSize = 14f;
        public bool Transparent = false;   // 便签透明底：底色取自壁纸，文字直接浮在桌面上
        public int TextColor = 0;          // 0=自动（按底色亮度选黑/白），否则 ARGB
        public int BgColor = 0;            // 非透明便签的底色，0=默认白；否则 ARGB

        public Form Win;
        public Bitmap Rendered;
        public PictureBox Pic;

        public string Dir { get { return System.IO.Path.Combine(Store.Root, Id); } }
        public string MetaFile { get { return System.IO.Path.Combine(Dir, "meta.ini"); } }
        public string TextFile { get { return System.IO.Path.Combine(Dir, "content.txt"); } }
        public string InkFile { get { return System.IO.Path.Combine(Dir, "ink.png"); } }
        public string SrcFile { get { return System.IO.Path.Combine(Dir, "source.png"); } }
        public string PreviewFile { get { return System.IO.Path.Combine(Dir, "preview.png"); } }

        public void Save()
        {
            try
            {
                if (!Directory.Exists(Dir)) Directory.CreateDirectory(Dir);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("type=" + Type);
                sb.AppendLine("x=" + X);
                sb.AppendLine("y=" + Y);
                sb.AppendLine("width=" + Width);
                sb.AppendLine("locked=" + (Locked ? "1" : "0"));
                sb.AppendLine("path=" + Path);
                sb.AppendLine("label=" + Label);
                sb.AppendLine("font=" + FontName);
                sb.AppendLine("fontsize=" + FontSize.ToString(System.Globalization.CultureInfo.InvariantCulture));
                sb.AppendLine("transparent=" + (Transparent ? "1" : "0"));
                sb.AppendLine("textcolor=" + TextColor);
                sb.AppendLine("bgcolor=" + BgColor);
                File.WriteAllText(MetaFile, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        public static Item Load(string dir)
        {
            Item it = new Item();
            it.Id = System.IO.Path.GetFileName(dir);
            try
            {
                foreach (string line in File.ReadAllLines(System.IO.Path.Combine(dir, "meta.ini"), Encoding.UTF8))
                {
                    int i = line.IndexOf('=');
                    if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim();
                    string v = line.Substring(i + 1).Trim();
                    switch (k)
                    {
                        case "type": it.Type = v; break;
                        case "x": it.X = int.Parse(v); break;
                        case "y": it.Y = int.Parse(v); break;
                        case "width": it.Width = int.Parse(v); break;
                        case "locked": it.Locked = v == "1"; break;
                        case "path": it.Path = v; break;
                        case "label": it.Label = v; break;
                        case "font": it.FontName = v; break;
                        case "fontsize": it.FontSize = float.Parse(v, System.Globalization.CultureInfo.InvariantCulture); break;
                        case "transparent": it.Transparent = v == "1"; break;
                        case "textcolor": it.TextColor = int.Parse(v); break;
                        case "bgcolor": it.BgColor = int.Parse(v); break;
                    }
                }
            }
            catch { }
            return it;
        }
    }

    static class Store
    {
        public static string Root
        {
            get
            {
                string d = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "PinDesktop", "items");
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
                return d;
            }
        }

        public static List<Item> LoadAll()
        {
            List<Item> list = new List<Item>();
            try
            {
                foreach (string d in Directory.GetDirectories(Root))
                {
                    if (File.Exists(System.IO.Path.Combine(d, "meta.ini")))
                        list.Add(Item.Load(d));
                }
            }
            catch { }
            list.Sort(delegate(Item a, Item b) { return string.CompareOrdinal(a.Id, b.Id); });
            return list;
        }

        public static Item Create(string type)
        {
            Item it = new Item();
            it.Type = type;
            it.Id = DateTime.Now.ToString("yyyyMMddHHmmssfff");
            Directory.CreateDirectory(it.Dir);
            return it;
        }
    }

    /// <summary>
    /// 壁纸采样：用来做"假透明"。桌面层的窗口不能真半透明（系统不给 DWM 合成），
    /// 所以把便签位置背后的壁纸像素取出来当便签底色，画出来跟没底一样。
    /// </summary>
    static class Wall
    {
        static Bitmap cached;
        static DateTime stamp = DateTime.MinValue;

        public static DateTime Stamp { get { return stamp; } }

        static string Find()
        {
            try
            {
                string p = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    @"Microsoft\Windows\Themes\TranscodedWallpaper");
                if (File.Exists(p)) return p;
            }
            catch { }
            try
            {
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop"))
                {
                    if (k != null)
                    {
                        string w = k.GetValue("Wallpaper") as string;
                        if (!string.IsNullOrEmpty(w) && File.Exists(w)) return w;
                    }
                }
            }
            catch { }
            return null;
        }

        /// <summary>整个虚拟桌面（多屏合并）的壁纸。只有壁纸文件变了才重新读。</summary>
        public static Bitmap ScreenBitmap()
        {
            string p = Find();
            if (p == null) return cached;
            DateTime t;
            try { t = File.GetLastWriteTime(p); } catch { return cached; }
            if (cached != null && t == stamp) return cached;
            try
            {
                Rectangle vs = SystemInformation.VirtualScreen;
                if (vs.Width <= 0 || vs.Height <= 0) vs = Screen.PrimaryScreen.Bounds;
                Bitmap src = Draw.LoadCopy(p);
                if (src == null) return cached;

                int style = 10;          // 默认按"铺满"处理
                bool tile = false;
                try
                {
                    using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop"))
                    {
                        if (k != null)
                        {
                            object o = k.GetValue("WallpaperStyle");
                            if (o != null) int.TryParse(o.ToString(), out style);
                            object o2 = k.GetValue("TileWallpaper");
                            tile = o2 != null && o2.ToString() == "1";
                        }
                    }
                }
                catch { }

                Bitmap dst = new Bitmap(vs.Width, vs.Height, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(dst))
                {
                    g.Clear(Color.Black);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    if (src.Width == vs.Width && src.Height == vs.Height)
                    {
                        g.DrawImageUnscaled(src, 0, 0);
                    }
                    else if (tile && src.Width <= vs.Width && src.Height <= vs.Height)
                    {
                        for (int y = 0; y < vs.Height; y += src.Height)
                            for (int x = 0; x < vs.Width; x += src.Width)
                                g.DrawImageUnscaled(src, x, y);
                    }
                    else
                    {
                        g.DrawImage(src, LayoutRect(vs, src.Size, style));
                    }
                }
                src.Dispose();
                if (cached != null) cached.Dispose();
                cached = dst;
                stamp = t;
                return cached;
            }
            catch { return cached; }
        }

        /// <summary>按壁纸样式算图片落在虚拟桌面上的位置。</summary>
        static Rectangle LayoutRect(Rectangle vs, Size img, int style)
        {
            double cover = Math.Max((double)vs.Width / img.Width, (double)vs.Height / img.Height);
            double fit = Math.Min((double)vs.Width / img.Width, (double)vs.Height / img.Height);
            double s;
            switch (style)
            {
                case 2:   // 拉伸
                    return new Rectangle(0, 0, vs.Width, vs.Height);
                case 22:  // 跨屏：多显示器时铺满整个虚拟桌面；单显示器实测是"原尺寸居中"
                    if (Screen.AllScreens.Length > 1)
                        return new Rectangle(0, 0, vs.Width, vs.Height);
                    return CenterNative(vs, img);
                case 0:   // 居中（原始尺寸）
                    return CenterNative(vs, img);
                case 6:   // 适应（留边）
                    s = fit; break;
                default:  // 10 铺满
                    s = cover; break;
            }
            int w = Math.Max(1, (int)Math.Round(img.Width * s));
            int h = Math.Max(1, (int)Math.Round(img.Height * s));
            return new Rectangle((vs.Width - w) / 2, (vs.Height - h) / 2, w, h);
        }

        static Rectangle CenterNative(Rectangle vs, Size img)
        {
            return new Rectangle((vs.Width - img.Width) / 2, (vs.Height - img.Height) / 2, img.Width, img.Height);
        }

        /// <summary>取屏幕坐标 want 这一块壁纸，返回 want 尺寸的位图（不够的部分用平均色补）。</summary>
        public static Bitmap Slice(Rectangle want)
        {
            Bitmap s = ScreenBitmap();
            if (s == null) return null;
            if (want.Width <= 0 || want.Height <= 0) return null;
            Rectangle vs = SystemInformation.VirtualScreen;
            if (vs.Width <= 0 || vs.Height <= 0) vs = new Rectangle(0, 0, s.Width, s.Height);
            // 位图坐标 → 屏幕坐标
            Rectangle bmp = new Rectangle(0, 0, s.Width, s.Height);
            Rectangle src = new Rectangle(want.X - vs.X, want.Y - vs.Y, want.Width, want.Height);
            Rectangle r = Rectangle.Intersect(src, bmp);
            if (r.Width <= 0 || r.Height <= 0) return null;
            try
            {
                Bitmap dst = new Bitmap(want.Width, want.Height, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(dst))
                {
                    g.Clear(Average(s, r));
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(s, new Rectangle(r.X - src.X, r.Y - src.Y, r.Width, r.Height),
                        r, GraphicsUnit.Pixel);
                }
                return dst;
            }
            catch { return null; }
        }

        static Color Average(Bitmap s, Rectangle r)
        {
            try
            {
                long rr = 0, gg = 0, bb = 0, n = 0;
                int stepX = Math.Max(1, r.Width / 12), stepY = Math.Max(1, r.Height / 12);
                for (int y = r.Top; y < r.Bottom; y += stepY)
                    for (int x = r.Left; x < r.Right; x += stepX)
                    {
                        Color c = s.GetPixel(x, y);
                        rr += c.R; gg += c.G; bb += c.B; n++;
                    }
                if (n == 0) return Color.FromArgb(240, 240, 240);
                return Color.FromArgb((int)(rr / n), (int)(gg / n), (int)(bb / n));
            }
            catch { return Color.FromArgb(240, 240, 240); }
        }

        /// <summary>一块图的平均亮度（0-255），用来决定文字用黑还是白。</summary>
        public static double Lum(Bitmap b)
        {
            if (b == null) return 255;
            try
            {
                long sum = 0, n = 0;
                int stepX = Math.Max(1, b.Width / 24), stepY = Math.Max(1, b.Height / 24);
                for (int y = 0; y < b.Height; y += stepY)
                    for (int x = 0; x < b.Width; x += stepX)
                    {
                        Color c = b.GetPixel(x, y);
                        sum += (long)(c.R * 0.299 + c.G * 0.587 + c.B * 0.114); n++;
                    }
                return n == 0 ? 255 : (double)sum / n;
            }
            catch { return 255; }
        }

        public static double Lum(Color c)
        {
            return c.R * 0.299 + c.G * 0.587 + c.B * 0.114;
        }
    }

    static class Draw
    {
        public static Bitmap LoadCopy(string path)
        {
            try
            {
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read))
                using (Bitmap tmp = new Bitmap(fs))
                {
                    return new Bitmap(tmp);
                }
            }
            catch { return null; }
        }

        public static Bitmap Scale(Bitmap src, int w)
        {
            if (src == null) return null;
            int h = Math.Max(20, (int)Math.Round(w * (double)src.Height / src.Width));
            Bitmap dst = new Bitmap(w, h);
            using (Graphics g = Graphics.FromImage(dst))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(src, new Rectangle(0, 0, w, h));
            }
            return dst;
        }

        static GraphicsPath Round(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static Bitmap Render(Item it)
        {
            try
            {
                if (it.Type == "image")
                {
                    Bitmap s = LoadCopy(it.SrcFile);
                    if (s == null) return Card(it, "图片文件丢失");
                    Bitmap r = Scale(s, Math.Max(80, it.Width));
                    s.Dispose();
                    return r;
                }
                if (it.Type == "doc")
                {
                    Bitmap p = File.Exists(it.PreviewFile) ? LoadCopy(it.PreviewFile) : null;
                    if (p != null)
                    {
                        Bitmap r = Scale(p, Math.Max(120, it.Width));
                        p.Dispose();
                        return r;
                    }
                    return Card(it, it.Label);
                }
                return RenderNote(it);
            }
            catch
            {
                return Card(it, "渲染失败");
            }
        }

        static Bitmap RenderNote(Item it)
        {
            string text = "";
            try { if (File.Exists(it.TextFile)) text = File.ReadAllText(it.TextFile, Encoding.UTF8); } catch { }
            Bitmap ink = File.Exists(it.InkFile) ? LoadCopy(it.InkFile) : null;

            int w = Math.Max(160, it.Width);
            int pad = 16;
            Font f;
            float fs = it.FontSize > 0 ? it.FontSize : 14f;
            try
            {
                string fn = string.IsNullOrEmpty(it.FontName) ? "Microsoft YaHei UI" : it.FontName;
                f = new Font(fn, fs);
            }
            catch { f = new Font("Microsoft YaHei UI", fs); }
            int textW = w - pad * 2;

            float textH = 0;
            if (text.Trim().Length > 0)
            {
                using (Bitmap m = new Bitmap(1, 1))
                using (Graphics gm = Graphics.FromImage(m))
                {
                    SizeF sz = gm.MeasureString(text, f, new SizeF(textW, 10000));
                    textH = sz.Height;
                }
            }

            int inkH = 0;
            int inkW = textW;
            if (ink != null) inkH = (int)Math.Round(inkW * (double)ink.Height / ink.Width);

            int h = (int)Math.Ceiling(pad + textH + (inkH > 0 ? 8 + inkH : 0) + pad);
            h = Math.Max(h, 96);

            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                bool tp = it.Transparent;
                Bitmap bg = null;
                Color bgCol = it.BgColor != 0 ? Color.FromArgb(it.BgColor) : Color.White;
                Color textCol = Color.FromArgb(34, 34, 34);
                Color shadowCol = Color.FromArgb(70, 255, 255, 255);

                if (tp)
                {
                    // 取这块便签背后的壁纸像素当底色 → 视觉上等于透明
                    bg = Wall.Slice(new Rectangle(it.X, it.Y, w, h));
                    if (bg == null) tp = false;
                }

                if (tp)
                {
                    g.DrawImageUnscaled(bg, 0, 0);
                    double lum = Wall.Lum(bg);
                    textCol = it.TextColor != 0
                        ? Color.FromArgb(it.TextColor)
                        : (lum < 132 ? Color.FromArgb(250, 250, 250) : Color.FromArgb(20, 20, 20));
                    shadowCol = lum < 132 ? Color.FromArgb(90, 0, 0, 0) : Color.FromArgb(80, 255, 255, 255);
                }
                else
                {
                    g.Clear(bgCol);
                    double bgLum = Wall.Lum(bgCol);
                    using (GraphicsPath path = Round(new Rectangle(0, 0, w - 1, h - 1), 10))
                    {
                        using (SolidBrush b = new SolidBrush(bgCol)) g.FillPath(b, path);
                        Color border = bgLum < 128 ? Color.FromArgb(70, 255, 255, 255) : Color.FromArgb(214, 214, 214);
                        using (Pen p = new Pen(border)) g.DrawPath(p, path);
                    }
                    if (it.TextColor != 0) textCol = Color.FromArgb(it.TextColor);
                    else textCol = bgLum < 132 ? Color.FromArgb(245, 245, 245) : Color.FromArgb(34, 34, 34);
                }

                if (textH > 0)
                {
                    RectangleF box = new RectangleF(pad, pad, textW, textH + 4);
                    if (tp)
                    {
                        // 透明底上给文字描一圈淡淡的光晕，壁纸再花也看得清
                        using (SolidBrush sb = new SolidBrush(shadowCol))
                        {
                            g.DrawString(text, f, sb, new RectangleF(box.X - 1, box.Y, box.Width, box.Height));
                            g.DrawString(text, f, sb, new RectangleF(box.X + 1, box.Y, box.Width, box.Height));
                            g.DrawString(text, f, sb, new RectangleF(box.X, box.Y - 1, box.Width, box.Height));
                            g.DrawString(text, f, sb, new RectangleF(box.X, box.Y + 1, box.Width, box.Height));
                        }
                    }
                    using (SolidBrush b = new SolidBrush(textCol))
                        g.DrawString(text, f, b, box);
                }
                if (inkH > 0)
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(ink, new Rectangle(pad, pad + (int)textH + 8, inkW, inkH));
                }
                if (tp && textH <= 0 && inkH <= 0)
                {
                    // 空便签：透明底会完全看不见，画一圈虚线好找
                    using (Pen p = new Pen(Color.FromArgb(150, 90, 90, 90), 1))
                    {
                        p.DashStyle = DashStyle.Dash;
                        g.DrawRectangle(p, 1, 1, w - 3, h - 3);
                    }
                }
                if (bg != null) bg.Dispose();
            }
            f.Dispose();
            if (ink != null) ink.Dispose();
            return bmp;
        }

        static Bitmap Card(Item it, string caption)
        {
            int w = Math.Max(160, it.Width);
            int h = (int)(w * 0.62);
            Bitmap bmp = new Bitmap(w, h);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                g.Clear(Color.FromArgb(250, 250, 250));
                using (GraphicsPath path = Round(new Rectangle(0, 0, w - 1, h - 1), 10))
                {
                    using (SolidBrush b = new SolidBrush(Color.White)) g.FillPath(b, path);
                    using (Pen p = new Pen(Color.FromArgb(210, 210, 210))) g.DrawPath(p, path);
                }
                string ext = "";
                try { if (it.Path.Length > 0) ext = System.IO.Path.GetExtension(it.Path).TrimStart('.').ToUpper(); } catch { }
                if (ext.Length == 0) ext = "FILE";
                using (Font fe = new Font("Segoe UI", Math.Max(18, w / 10f), FontStyle.Bold))
                using (SolidBrush be = new SolidBrush(Color.FromArgb(90, 140, 220)))
                {
                    SizeF s1 = g.MeasureString(ext, fe);
                    g.DrawString(ext, fe, be, (w - s1.Width) / 2, h * 0.26f);
                }
                using (Font fn = new Font("Microsoft YaHei UI", 9.5f))
                using (SolidBrush bn = new SolidBrush(Color.FromArgb(80, 80, 80)))
                {
                    string name = (caption == null || caption.Length == 0) ? "文档" : caption;
                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Near;
                    g.DrawString(name, fn, bn, new RectangleF(10, h * 0.60f, w - 20, h * 0.26f), sf);
                }
                using (Font fs = new Font("Microsoft YaHei UI", 8f))
                using (SolidBrush bs = new SolidBrush(Color.FromArgb(160, 160, 160)))
                {
                    StringFormat sf2 = new StringFormat();
                    sf2.Alignment = StringAlignment.Center;
                    g.DrawString("双击打开", fs, bs, new RectangleF(0, h - 26, w, 20), sf2);
                }
            }
            return bmp;
        }

        /// <summary>取系统缩略图（Word/Excel/PDF 装了对应组件或缩略图提供程序即可）。</summary>
        public static bool SaveShellThumb(string src, string dst)
        {
            IntPtr hbmp = IntPtr.Zero;
            try
            {
                Guid iid = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b");
                IShellItemImageFactory fac = Native.SHCreateItemFromParsingName(src, IntPtr.Zero, ref iid);
                int hr = fac.GetImage(new SIZE(520, 700), SIIGBF.THUMBNAILONLY | SIIGBF.BIGGERSIZEOK, out hbmp);
                if (hr != 0 || hbmp == IntPtr.Zero) return false;
                using (Bitmap b = Image.FromHbitmap(hbmp))
                {
                    using (Bitmap copy = new Bitmap(b)) copy.Save(dst, ImageFormat.Png);
                }
                Native.DeleteObject(hbmp);
                return true;
            }
            catch { return false; }
        }
    }

    class PinForm : Form
    {
        public Item It;
        public PictureBox Pic;
        bool dragging;
        Point startPos;
        Point origin;
        public event EventHandler EditRequested;

        public PinForm(Item it)
        {
            It = it;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.Black;
            Padding = new Padding(0);
            Pic = new PictureBox();
            Pic.Dock = DockStyle.Fill;
            Pic.SizeMode = PictureBoxSizeMode.StretchImage;
            Pic.BackColor = Color.Black;
            Controls.Add(Pic);
            It.Pic = Pic;

            Pic.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (It.Locked) return;
                if (e.Button != MouseButtons.Left) return;
                dragging = true;
                startPos = Cursor.Position;
                origin = Location;
            };
            Pic.MouseMove += delegate(object s, MouseEventArgs e)
            {
                if (!dragging) return;
                Point now = Cursor.Position;
                Location = new Point(origin.X + (now.X - startPos.X), origin.Y + (now.Y - startPos.Y));
            };
            Pic.MouseUp += delegate { dragging = false; };
            Pic.DoubleClick += delegate { if (EditRequested != null) EditRequested(this, EventArgs.Empty); };
        }

        public void SetBitmap(Bitmap b)
        {
            if (It.Rendered != null && !ReferenceEquals(It.Rendered, b))
            {
                try { It.Rendered.Dispose(); } catch { }
            }
            It.Rendered = b;
            Pic.Image = b;
            if (b != null) Bounds = new Rectangle(It.X, It.Y, b.Width, b.Height);
        }

        public void SetEditLook(bool editing)
        {
            try { TopMost = editing; } catch { }
            Padding = editing ? new Padding(2) : new Padding(0);
            BackColor = editing ? Color.FromArgb(255, 90, 90) : Color.Black;
            Pic.Cursor = editing ? Cursors.SizeAll : Cursors.Default;
        }
    }

    static class TextStyle
    {
        public static readonly string[] Names = new string[] { "字色·自动", "字色·黑", "字色·白", "字色·红", "自定义颜色…" };

        public static int FromIndex(int idx)
        {
            switch (idx)
            {
                case 1: return unchecked((int)0xFF1A1A1A);
                case 2: return unchecked((int)0xFFFFFFFF);
                case 3: return unchecked((int)0xFFD32F2F);
                default: return 0; // 0=自动；4=自定义（具体颜色由调用方保存）
            }
        }

        public static int ToIndex(int argb)
        {
            if (argb == 0) return 0;
            if (argb == unchecked((int)0xFF1A1A1A)) return 1;
            if (argb == unchecked((int)0xFFFFFFFF)) return 2;
            if (argb == unchecked((int)0xFFD32F2F)) return 3;
            return 4;
        }

        static string[] fontCache;
        public static string[] FontNames()
        {
            if (fontCache != null) return fontCache;
            List<string> list = new List<string>();
            try
            {
                foreach (FontFamily ff in FontFamily.Families)
                {
                    string n = ff.Name;
                    if (!string.IsNullOrEmpty(n) && !list.Contains(n)) list.Add(n);
                }
            }
            catch { }
            if (list.Count == 0)
                list.AddRange(new string[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimSun", "SimHei", "KaiTi", "FangSong" });
            list.Sort(StringComparer.OrdinalIgnoreCase);
            fontCache = list.ToArray();
            return fontCache;
        }
    }

    class NoteEditor : Form
    {
        public string ResultText = "";
        public Bitmap ResultInk;
        public bool ResultTransparent;
        public int ResultTextColor;
        public string ResultFontName = "Microsoft YaHei UI";
        public int ResultBgColor;
        public int ResultFontSize = 14;
        TextBox txt;
        CheckBox cbTrans;
        ComboBox cbTxt;
        ComboBox cbSize;
        ComboBox cbFont;
        Button btnBg;
        Button btnBgReset;
        Panel pad;
        Bitmap ink;
        Color penColor = Color.FromArgb(40, 40, 40);
        int penWidth = 4;
        int bgColor;
        int customTextColor;
        bool drawing;
        Point last;
        bool saved;

        public bool TransparentChecked { get { return cbTrans.Checked; } }
        public int TextColorIndex { get { return cbTxt.SelectedIndex; } }
        public string FontNameValue { get { return cbFont.SelectedItem as string; } }
        public int BgColorValue { get { return bgColor; } }

        public NoteEditor(Item it, string text, string inkPath)
        {
            Text = "编辑便签";
            ClientSize = new Size(520, 710);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            TopMost = true;
            ShowInTaskbar = true;
            Font = new Font("Microsoft YaHei UI", 9f);

            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 110;
            Controls.Add(bar);

            cbSize = new ComboBox();
            cbSize.DropDownStyle = ComboBoxStyle.DropDownList;
            cbSize.Items.AddRange(new object[] { "12", "14", "16", "20", "24" });
            cbSize.SetBounds(8, 11, 60, 24);
            cbSize.SelectedItem = ((int)it.FontSize).ToString();
            if (cbSize.SelectedIndex < 0) cbSize.SelectedIndex = 1;
            bar.Controls.Add(cbSize);

            ComboBox cbPen = new ComboBox();
            cbPen.DropDownStyle = ComboBoxStyle.DropDownList;
            cbPen.Items.AddRange(new object[] { "细", "中", "粗" });
            cbPen.SetBounds(72, 11, 56, 24);
            cbPen.SelectedIndex = 1;
            bar.Controls.Add(cbPen);

            Button btnColor = new Button();
            btnColor.Text = "笔色";
            btnColor.SetBounds(132, 10, 56, 24);
            btnColor.Click += delegate
            {
                using (ColorDialog cd = new ColorDialog())
                {
                    cd.Color = penColor;
                    if (cd.ShowDialog() == DialogResult.OK) penColor = cd.Color;
                }
            };
            bar.Controls.Add(btnColor);

            Button btnClear = new Button();
            btnClear.Text = "清除手写";
            btnClear.SetBounds(192, 10, 76, 24);
            btnClear.Click += delegate
            {
                if (ink != null)
                {
                    using (Graphics g = Graphics.FromImage(ink)) g.Clear(Color.Transparent);
                }
                pad.Invalidate();
            };
            bar.Controls.Add(btnClear);

            Button btnOk = new Button();
            btnOk.Text = "完成";
            btnOk.SetBounds(352, 8, 74, 28);
            btnOk.Click += delegate { Save2(); };
            bar.Controls.Add(btnOk);

            Button btnCancel = new Button();
            btnCancel.Text = "取消";
            btnCancel.SetBounds(432, 8, 74, 28);
            btnCancel.Click += delegate { saved = true; DialogResult = DialogResult.Cancel; Close(); };
            bar.Controls.Add(btnCancel);

            cbTrans = new CheckBox();
            cbTrans.Text = "透明底（透出壁纸）";
            cbTrans.SetBounds(8, 48, 150, 22);
            cbTrans.Checked = it.Transparent;
            bar.Controls.Add(cbTrans);

            Label lc = new Label();
            lc.Text = "字色";
            lc.SetBounds(162, 50, 34, 20);
            bar.Controls.Add(lc);

            cbTxt = new ComboBox();
            cbTxt.DropDownStyle = ComboBoxStyle.DropDownList;
            cbTxt.Items.AddRange(TextStyle.Names);
            cbTxt.SetBounds(198, 46, 118, 24);
            customTextColor = TextStyle.ToIndex(it.TextColor) == 4 ? it.TextColor : 0;
            cbTxt.SelectedIndex = TextStyle.ToIndex(it.TextColor);
            bar.Controls.Add(cbTxt);

            Label lf = new Label();
            lf.Text = "字体";
            lf.SetBounds(8, 80, 34, 20);
            bar.Controls.Add(lf);

            cbFont = new ComboBox();
            cbFont.DropDownStyle = ComboBoxStyle.DropDownList;
            cbFont.Items.AddRange(TextStyle.FontNames());
            cbFont.SetBounds(44, 76, 150, 24);
            string fn0 = it.FontName;
            if (!cbFont.Items.Contains(fn0)) cbFont.Items.Add(fn0);
            cbFont.SelectedItem = fn0;
            bar.Controls.Add(cbFont);

            bgColor = it.BgColor;
            btnBg = new Button();
            btnBg.Text = "底色";
            btnBg.SetBounds(202, 75, 62, 24);
            btnBg.Click += delegate
            {
                using (ColorDialog cd = new ColorDialog())
                {
                    cd.Color = bgColor != 0 ? Color.FromArgb(bgColor) : Color.White;
                    if (cd.ShowDialog() == DialogResult.OK)
                    {
                        bgColor = cd.Color.ToArgb();
                        UpdateBgBtn();
                    }
                }
            };
            bar.Controls.Add(btnBg);

            btnBgReset = new Button();
            btnBgReset.Text = "默认底";
            btnBgReset.SetBounds(270, 75, 58, 24);
            btnBgReset.Click += delegate { bgColor = 0; UpdateBgBtn(); };
            bar.Controls.Add(btnBgReset);
            UpdateBgBtn();

            cbTxt.SelectedIndexChanged += delegate
            {
                if (cbTxt.SelectedIndex == 4)
                {
                    using (ColorDialog cd = new ColorDialog())
                    {
                        cd.Color = customTextColor != 0 ? Color.FromArgb(customTextColor) : Color.Black;
                        if (cd.ShowDialog() == DialogResult.OK)
                        {
                            customTextColor = cd.Color.ToArgb();
                        }
                        else
                        {
                            cbTxt.SelectedIndex = TextStyle.ToIndex(it.TextColor);
                        }
                    }
                }
            };

            txt = new TextBox();
            txt.Multiline = true;
            txt.ScrollBars = ScrollBars.Vertical;
            txt.BorderStyle = BorderStyle.FixedSingle;
            try { txt.Font = new Font(it.FontName, it.FontSize > 0 ? it.FontSize : 14f); }
            catch { txt.Font = new Font("Microsoft YaHei UI", 14f); }
            txt.Text = text;
            txt.SetBounds(8, 116, 500, 194);
            Controls.Add(txt);

            Label tip = new Label();
            tip.Text = "上面打字，下面这块用鼠标手写，两部分都会出现在桌面便签上。";
            tip.ForeColor = Color.Gray;
            tip.SetBounds(8, 314, 500, 18);
            Controls.Add(tip);

            pad = new Panel();
            pad.BackColor = Color.White;
            pad.BorderStyle = BorderStyle.FixedSingle;
            pad.SetBounds(8, 336, 500, 330);
            pad.Paint += PadPaint;
            pad.MouseDown += PadDown;
            pad.MouseMove += PadMove;
            pad.MouseUp += delegate { drawing = false; };
            Controls.Add(pad);

            ink = new Bitmap(Math.Max(10, pad.Width), Math.Max(10, pad.Height), PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(ink)) g.Clear(Color.Transparent);
            if (inkPath != null && File.Exists(inkPath))
            {
                Bitmap old = Draw.LoadCopy(inkPath);
                if (old != null)
                {
                    using (Graphics g = Graphics.FromImage(ink))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(old, new Rectangle(0, 0, ink.Width, ink.Height));
                    }
                    old.Dispose();
                }
            }

            cbSize.SelectedIndexChanged += delegate { UpdateTextFont(); };
            cbFont.SelectedIndexChanged += delegate { UpdateTextFont(); };
            cbPen.SelectedIndexChanged += delegate
            {
                penWidth = cbPen.SelectedIndex == 0 ? 2 : (cbPen.SelectedIndex == 1 ? 4 : 7);
            };
            FormClosing += delegate(object s, FormClosingEventArgs e)
            {
                if (!saved)
                {
                    saved = true;
                    DialogResult = DialogResult.Cancel;
                }
            };
        }

        void PadPaint(object s, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (ink != null) e.Graphics.DrawImage(ink, 0, 0);
        }

        void PadDown(object s, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            drawing = true;
            last = e.Location;
        }

        void PadMove(object s, MouseEventArgs e)
        {
            if (!drawing) return;
            using (Graphics g = Graphics.FromImage(ink))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen p = new Pen(penColor, penWidth))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    g.DrawLine(p, last, e.Location);
                }
            }
            last = e.Location;
            pad.Invalidate();
        }

        void UpdateTextFont()
        {
            float fs = 14f;
            float.TryParse(cbSize.SelectedItem == null ? "" : cbSize.SelectedItem.ToString(), out fs);
            string fn = cbFont.SelectedItem as string;
            if (string.IsNullOrEmpty(fn)) fn = "Microsoft YaHei UI";
            try { txt.Font = new Font(fn, fs); } catch { }
        }

        void UpdateBgBtn()
        {
            if (btnBg == null) return;
            Color c = bgColor != 0 ? Color.FromArgb(bgColor) : Color.White;
            btnBg.BackColor = c;
            btnBg.ForeColor = Wall.Lum(c) < 128 ? Color.White : Color.Black;
        }

        void Save2()
        {
            ResultText = txt.Text;
            ResultInk = (Bitmap)ink.Clone();
            ResultTransparent = cbTrans.Checked;
            int ti = cbTxt.SelectedIndex;
            ResultTextColor = ti == 4 ? customTextColor : TextStyle.FromIndex(ti);
            ResultFontName = cbFont.SelectedItem as string;
            if (string.IsNullOrEmpty(ResultFontName)) ResultFontName = "Microsoft YaHei UI";
            ResultBgColor = bgColor;
            int fs;
            if (int.TryParse(cbSize.SelectedItem == null ? "" : cbSize.SelectedItem.ToString(), out fs) && fs > 0)
                ResultFontSize = fs;
            saved = true;
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    class PanelForm : Form
    {
        public ListBox Lst;
        public TextBox TxtW;
        public CheckBox CbTrans;
        public ComboBox CbColor;
        public ComboBox CbFont;
        public Button BtnBg;
        public Button BtnBgReset;
        public event EventHandler AddNote, AddImage, AddDoc, EditSel, LockSel, DelSel, ExitApp, WidthChanged, NoteStyleChanged;
        bool syncing;
        List<Item> bound;
        int bgColor;
        int customTextColor;
        NotifyIcon tray;
        ContextMenuStrip trayMenu;
        bool reallyExit;
        bool balloonShown;

        public PanelForm()
        {
            Text = "桌面钉板";
            ClientSize = new Size(424, 548);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.Manual;
            Font = new Font("Microsoft YaHei UI", 9f);
            TopMost = true;

            Label t = new Label();
            t.Text = "桌面钉板";
            t.Font = new Font("Microsoft YaHei UI", 14f, FontStyle.Bold);
            t.SetBounds(14, 12, 260, 30);
            Controls.Add(t);

            Label s = new Label();
            s.Text = "双击桌面上的钉窗即可编辑；可以钉很多个，各自独立";
            s.ForeColor = Color.Gray;
            s.SetBounds(14, 42, 390, 18);
            Controls.Add(s);

            Lst = new ListBox();
            Lst.SetBounds(14, 66, 394, 198);
            Lst.IntegralHeight = false;
            Lst.DoubleClick += delegate { if (EditSel != null) EditSel(this, EventArgs.Empty); };
            Lst.SelectedIndexChanged += delegate { SyncWidthBox(); };
            Controls.Add(Lst);

            Button b1 = new Button();
            b1.Text = "新建便签（可写可画）";
            b1.SetBounds(14, 274, 194, 34);
            b1.Click += delegate { if (AddNote != null) AddNote(this, EventArgs.Empty); };
            Controls.Add(b1);

            Button b2 = new Button();
            b2.Text = "钉图片";
            b2.SetBounds(214, 274, 194, 34);
            b2.Click += delegate { if (AddImage != null) AddImage(this, EventArgs.Empty); };
            Controls.Add(b2);

            Button b3 = new Button();
            b3.Text = "钉 Word / Excel / PDF";
            b3.SetBounds(14, 314, 394, 34);
            b3.Click += delegate { if (AddDoc != null) AddDoc(this, EventArgs.Empty); };
            Controls.Add(b3);

            Button b4 = new Button();
            b4.Text = "编辑选中";
            b4.SetBounds(14, 358, 124, 32);
            b4.Click += delegate { if (EditSel != null) EditSel(this, EventArgs.Empty); };
            Controls.Add(b4);

            Button b5 = new Button();
            b5.Text = "移动/锁定";
            b5.SetBounds(146, 358, 124, 32);
            b5.Click += delegate { if (LockSel != null) LockSel(this, EventArgs.Empty); };
            Controls.Add(b5);

            Button b6 = new Button();
            b6.Text = "删除";
            b6.ForeColor = Color.Firebrick;
            b6.SetBounds(278, 358, 130, 32);
            b6.Click += delegate { if (DelSel != null) DelSel(this, EventArgs.Empty); };
            Controls.Add(b6);

            Label lw = new Label();
            lw.Text = "宽度";
            lw.SetBounds(14, 402, 40, 22);
            Controls.Add(lw);

            TxtW = new TextBox();
            TxtW.SetBounds(56, 400, 66, 24);
            Controls.Add(TxtW);

            Button b7 = new Button();
            b7.Text = "应用到选中";
            b7.SetBounds(130, 398, 110, 28);
            b7.Click += delegate { if (WidthChanged != null) WidthChanged(this, EventArgs.Empty); };
            Controls.Add(b7);

            Button b8 = new Button();
            b8.Text = "退出程序";
            b8.SetBounds(250, 398, 158, 28);
            b8.Click += delegate { if (ExitApp != null) ExitApp(this, EventArgs.Empty); };
            Controls.Add(b8);

            CbTrans = new CheckBox();
            CbTrans.Text = "透明底（透出壁纸）";
            CbTrans.SetBounds(14, 438, 160, 22);
            CbTrans.CheckedChanged += delegate { if (!syncing && NoteStyleChanged != null) NoteStyleChanged(this, EventArgs.Empty); };
            Controls.Add(CbTrans);

            CbColor = new ComboBox();
            CbColor.DropDownStyle = ComboBoxStyle.DropDownList;
            CbColor.Items.AddRange(TextStyle.Names);
            CbColor.SetBounds(182, 436, 112, 24);
            CbColor.SelectedIndex = 0;
            CbColor.SelectedIndexChanged += delegate
            {
                if (syncing) return;
                if (CbColor.SelectedIndex == 4)
                {
                    using (ColorDialog cd = new ColorDialog())
                    {
                        cd.Color = customTextColor != 0 ? Color.FromArgb(customTextColor) : Color.Black;
                        if (cd.ShowDialog() == DialogResult.OK)
                        {
                            customTextColor = cd.Color.ToArgb();
                        }
                        else
                        {
                            SyncStyle();
                            return;
                        }
                    }
                }
                if (NoteStyleChanged != null) NoteStyleChanged(this, EventArgs.Empty);
            };
            Controls.Add(CbColor);

            Label lf = new Label();
            lf.Text = "字体";
            lf.SetBounds(14, 472, 34, 20);
            Controls.Add(lf);

            CbFont = new ComboBox();
            CbFont.DropDownStyle = ComboBoxStyle.DropDownList;
            CbFont.Items.AddRange(TextStyle.FontNames());
            CbFont.SetBounds(50, 470, 132, 24);
            CbFont.SelectedIndexChanged += delegate { if (!syncing && NoteStyleChanged != null) NoteStyleChanged(this, EventArgs.Empty); };
            Controls.Add(CbFont);

            BtnBg = new Button();
            BtnBg.Text = "底色";
            BtnBg.SetBounds(188, 468, 56, 24);
            BtnBg.Click += delegate
            {
                using (ColorDialog cd = new ColorDialog())
                {
                    cd.Color = bgColor != 0 ? Color.FromArgb(bgColor) : Color.White;
                    if (cd.ShowDialog() == DialogResult.OK)
                    {
                        bgColor = cd.Color.ToArgb();
                        UpdateBgBtn();
                        if (NoteStyleChanged != null) NoteStyleChanged(this, EventArgs.Empty);
                    }
                }
            };
            Controls.Add(BtnBg);

            BtnBgReset = new Button();
            BtnBgReset.Text = "默认底";
            BtnBgReset.SetBounds(248, 468, 52, 24);
            BtnBgReset.Click += delegate
            {
                bgColor = 0;
                UpdateBgBtn();
                if (NoteStyleChanged != null) NoteStyleChanged(this, EventArgs.Empty);
            };
            Controls.Add(BtnBgReset);

            Label tip = new Label();
            tip.Text = "点关闭或最小化会缩到右下角托盘；双击托盘图标恢复，右键可退出。";
            tip.ForeColor = Color.Silver;
            tip.SetBounds(14, 504, 400, 34);
            Controls.Add(tip);

            tray = new NotifyIcon();
            tray.Icon = SystemIcons.Application;
            tray.Text = "桌面钉板";
            tray.Visible = true;
            trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("显示面板", null, delegate { ShowFromTray(); });
            trayMenu.Items.Add("退出程序", null, delegate
            {
                reallyExit = true;
                try { tray.Visible = false; } catch { }
                if (ExitApp != null) ExitApp(this, EventArgs.Empty);
            });
            tray.ContextMenuStrip = trayMenu;
            tray.DoubleClick += delegate { ShowFromTray(); };
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!reallyExit)
            {
                e.Cancel = true;
                HideToTray();
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized) HideToTray();
        }

        void HideToTray()
        {
            if (!Visible) return;
            ShowInTaskbar = false;
            Hide();
            if (!balloonShown)
            {
                balloonShown = true;
                try { tray.ShowBalloonTip(1600, "桌面钉板", "已缩到右下角托盘，双击图标恢复；右键可退出。", ToolTipIcon.Info); }
                catch { }
            }
        }

        public void ShowFromTray()
        {
            ShowInTaskbar = true;
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        void UpdateBgBtn()
        {
            if (BtnBg == null) return;
            Color c = bgColor != 0 ? Color.FromArgb(bgColor) : Color.White;
            BtnBg.BackColor = c;
            BtnBg.ForeColor = Wall.Lum(c) < 128 ? Color.White : Color.Black;
        }

        public string FontValue { get { return CbFont.SelectedItem as string; } }
        public int BgColorValue { get { return bgColor; } }
        public int GetTextColor()
        {
            int ti = CbColor.SelectedIndex;
            return ti == 4 ? customTextColor : TextStyle.FromIndex(ti);
        }

        public void HideTray()
        {
            try { if (tray != null) tray.Visible = false; } catch { }
        }

        public void Bind(List<Item> items) { bound = items; }

        void SyncWidthBox()
        {
            if (bound == null) return;
            int i = Lst.SelectedIndex;
            if (i >= 0 && i < bound.Count)
            {
                TxtW.Text = bound[i].Width.ToString();
                SyncStyle();
            }
        }

        public void SyncStyle()
        {
            if (bound == null) return;
            int i = Lst.SelectedIndex;
            syncing = true;
            try
            {
                bool isNote = i >= 0 && i < bound.Count && bound[i].Type == "note";
                CbTrans.Enabled = isNote;
                CbColor.Enabled = isNote;
                CbFont.Enabled = isNote;
                BtnBg.Enabled = isNote;
                BtnBgReset.Enabled = isNote;
                CbTrans.Checked = isNote && bound[i].Transparent;
                int ti = isNote ? TextStyle.ToIndex(bound[i].TextColor) : 0;
                customTextColor = (isNote && ti == 4) ? bound[i].TextColor : 0;
                CbColor.SelectedIndex = ti;
                if (isNote)
                {
                    if (!CbFont.Items.Contains(bound[i].FontName)) CbFont.Items.Add(bound[i].FontName);
                    CbFont.SelectedItem = bound[i].FontName;
                    bgColor = bound[i].BgColor;
                    UpdateBgBtn();
                }
            }
            catch { }
            syncing = false;
        }

        public void Refill()
        {
            if (bound == null) return;
            int keep = Lst.SelectedIndex;
            Lst.Items.Clear();
            foreach (Item it in bound)
            {
                string tag = it.Type == "note" ? "便签" : (it.Type == "image" ? "图片" : "文档");
                string name = it.Label;
                if (it.Type == "note")
                {
                    try { name = File.ReadAllText(it.TextFile, Encoding.UTF8).Replace("\r", " ").Replace("\n", " ").Trim(); }
                    catch { name = ""; }
                    if (name.Length > 16) name = name.Substring(0, 16) + "…";
                    if (name.Length == 0) name = "（空白便签）";
                }
                Lst.Items.Add(tag + " · " + name);
            }
            if (keep >= 0 && keep < Lst.Items.Count) Lst.SelectedIndex = keep;
            else if (Lst.Items.Count > 0) Lst.SelectedIndex = 0;
            SyncWidthBox();
        }
    }

    class AppCtx
    {
        public List<Item> Items = new List<Item>();
        public PanelForm Panel;
        System.Windows.Forms.Timer keep;
        IntPtr hook = IntPtr.Zero;
        Native.HookProc hookProc;
        int lastTick;
        int lastX, lastY;
        int wallTick;
        DateTime lastWall = DateTime.MinValue;

        public AppCtx()
        {
            Panel = new PanelForm();
            keep = new System.Windows.Forms.Timer();
            keep.Interval = 500;
            keep.Tick += KeepAlive;

            Panel.AddNote += delegate { AddNote(); };
            Panel.AddImage += delegate { AddImage(); };
            Panel.AddDoc += delegate { AddDoc(); };
            Panel.EditSel += delegate { EditSelected(); };
            Panel.LockSel += delegate { ToggleLockSelected(); };
            Panel.DelSel += delegate { DeleteSelected(); };
            Panel.WidthChanged += delegate { ApplyWidth(); };
            Panel.NoteStyleChanged += delegate { ApplyStyle(); };
            Panel.ExitApp += delegate { ExitApp(); };
            Panel.Resize += delegate
            {
                if (Panel.WindowState == FormWindowState.Normal)
                {
                    System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
                    t.Interval = 400;
                    t.Tick += delegate(object s2, EventArgs e2)
                    {
                        t.Stop(); t.Dispose();
                        Restack();
                    };
                    t.Start();
                }
            };

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Panel.Location = new Point(wa.Right - Panel.Width - 60, wa.Top + 60);

            LoadItems();
            Panel.Bind(Items);
            Panel.Show();
            Panel.Refill();
            keep.Enabled = true;
            StartHook();
        }

        void LoadItems()
        {
            Items = Store.LoadAll();
            Migrate();
            foreach (Item it in Items) BuildWindow(it);
            foreach (Item it in Items) if (it.Locked) Pin(it);
        }

        void Migrate()
        {
            try
            {
                if (Items.Count > 0) return;
                string old = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "PinDesktop", "images", "sample.png");
                if (!File.Exists(old)) return;
                Item it = Store.Create("image");
                File.Copy(old, it.SrcFile, true);
                it.Label = "示例图片";
                it.X = 280; it.Y = 200; it.Width = 420;
                it.Save();
                Items.Add(it);
            }
            catch { }
        }

        void BuildWindow(Item it)
        {
            PinForm f = new PinForm(it);
            f.EditRequested += delegate { OpenEditor(it); };
            it.Win = f;
            f.SetBitmap(Draw.Render(it));
            f.Show();
        }

        void ReRender(Item it)
        {
            ((PinForm)it.Win).SetBitmap(Draw.Render(it));
        }

        IntPtr cachedHost = IntPtr.Zero;
        bool sentSpawn = false;

        /// <summary>
        /// 找壁纸层宿主：优先复用上次成功的；否则找"可见、全屏、不含 SHELLDLL_DefView"的 WorkerW；
        /// 找不到才发 0x052C 让系统生成，并且只发一次，避免生成一堆垃圾 WorkerW。
        /// </summary>
        IntPtr DesktopHost()
        {
            if (cachedHost != IntPtr.Zero && Native.IsWindow(cachedHost))
                return cachedHost;

            // 首选：桌面图标层 SHELLDLL_DefView 本身。它是"桌面"，不管显示桌面与否都在，
            // 把钉窗作为它的子窗口放到最底层 —— 壁纸之上、桌面图标之下，图标照常可点。
            IntPtr defview = IntPtr.Zero;
            Native.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                IntPtr dv = Native.FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (dv != IntPtr.Zero) { defview = dv; return false; }
                return true;
            }, IntPtr.Zero);
            if (defview != IntPtr.Zero)
            {
                cachedHost = defview;
                return defview;
            }

            IntPtr found = FindHost();
            if (found == IntPtr.Zero && !sentSpawn)
            {
                IntPtr progman = Native.FindWindow("Progman", null);
                if (progman != IntPtr.Zero)
                {
                    IntPtr unused;
                    Native.SendMessageTimeout(progman, 0x052C, IntPtr.Zero, IntPtr.Zero, 0, 1000, out unused);
                    sentSpawn = true;
                    System.Threading.Thread.Sleep(200);
                    found = FindHost();
                }
            }
            cachedHost = found;
            return found;
        }

        static bool IsDefView(IntPtr h)
        {
            StringBuilder sb = new StringBuilder(64);
            Native.GetClassName(h, sb, 64);
            return sb.ToString() == "SHELLDLL_DefView";
        }

        IntPtr FindHost()
        {
            Rectangle wa = Screen.PrimaryScreen.Bounds;
            int minW = (int)(wa.Width * 0.8), minH = (int)(wa.Height * 0.8);

            // canonical：含 SHELLDLL_DefView 的窗口后面那层 WorkerW 就是壁纸层
            IntPtr defOwner = IntPtr.Zero;
            Native.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (Native.FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
                {
                    defOwner = h;
                    return false;
                }
                return true;
            }, IntPtr.Zero);
            if (defOwner != IntPtr.Zero)
            {
                IntPtr cand = Native.FindWindowEx(IntPtr.Zero, defOwner, "WorkerW", null);
                int cw, chh;
                if (cand != IntPtr.Zero && GetWinSize(cand, out cw, out chh) && cw >= minW && chh >= minH)
                    return cand;
            }

            IntPtr result = IntPtr.Zero;
            Native.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                StringBuilder sb = new StringBuilder(64);
                Native.GetClassName(h, sb, 64);
                if (sb.ToString() != "WorkerW") return true;
                if (Native.FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) return true;
                int cx, cy;
                if (!GetWinSize(h, out cx, out cy)) return true;
                // 只接受覆盖主屏的宿主，跳过系统里那些 136x39 的小 WorkerW
                if (cx < minW || cy < minH) return true;
                result = h;
                return false;
            }, IntPtr.Zero);
            if (result != IntPtr.Zero) return result;

            // 实在没有就用 Progman 兜底
            return Native.FindWindow("Progman", null);
        }

        static bool GetWinSize(IntPtr h, out int cx, out int cy)
        {
            cx = 0; cy = 0;
            Native.RECT r;
            if (!Native.GetWindowRect(h, out r)) return false;
            cx = r.Right - r.Left;
            cy = r.Bottom - r.Top;
            return true;
        }

        void Pin(Item it)
        {
            if (it.Win == null) return;
            // 透明底便签的底色是"这个位置的壁纸"，位置一变必须重新取一次
            if (it.Type == "note" && it.Transparent) ReRender(it);
            IntPtr host = DesktopHost();
            if (host == IntPtr.Zero) return;
            IntPtr h = it.Win.Handle;
            int st = Native.GetWindowLong(h, Native.GWL_STYLE);
            Native.SetWindowLong(h, Native.GWL_STYLE, (st & ~Native.WS_POPUP) | Native.WS_CHILD);
            int ex = Native.GetWindowLong(h, Native.GWL_EXSTYLE);
            ex = (ex | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE)
                 & ~(Native.WS_EX_APPWINDOW | Native.WS_EX_TRANSPARENT);
            Native.SetWindowLong(h, Native.GWL_EXSTYLE, ex);
            Native.SetParent(h, host);
            // 系统有时会把壁纸层藏起来（显示桌面/换壁纸），这里显式放出来
            if (!Native.IsWindowVisible(host)) Native.ShowWindow(host, Native.SW_SHOWNOACTIVATE);
            Native.POINT pt = new Native.POINT();
            pt.X = it.X; pt.Y = it.Y;
            Native.ScreenToClient(host, ref pt);
            // 必须放在图标列表之上，否则会被 SysListView32 整个盖住（桌面图标那层是不透明的）
            Native.SetWindowPos(h, IntPtr.Zero, pt.X, pt.Y, it.Win.Width, it.Win.Height,
                Native.SWP_NOACTIVATE | Native.SWP_FRAMECHANGED | Native.SWP_SHOWWINDOW);
            ((PinForm)it.Win).SetEditLook(false);
            it.Locked = true;
            it.Save();
            Restack();
        }

        /// <summary>按创建顺序重排层级：老的在下，新的在上，避免互相遮挡。</summary>
        void Restack()
        {
            try
            {
                foreach (Item it in Items)
                {
                    if (!it.Locked || it.Win == null) continue;
                    Native.SetWindowPos(it.Win.Handle, IntPtr.Zero, 0, 0, 0, 0,
                        Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
                }
            }
            catch { }
        }

        void Unpin(Item it)
        {
            if (it.Win == null) return;
            IntPtr h = it.Win.Handle;
            int st = Native.GetWindowLong(h, Native.GWL_STYLE);
            Native.SetWindowLong(h, Native.GWL_STYLE, (st & ~Native.WS_CHILD) | Native.WS_POPUP);
            int ex = Native.GetWindowLong(h, Native.GWL_EXSTYLE);
            Native.SetWindowLong(h, Native.GWL_EXSTYLE, ex & ~(Native.WS_EX_TRANSPARENT | Native.WS_EX_NOACTIVATE));
            Native.SetParent(h, IntPtr.Zero);
            it.Win.Bounds = new Rectangle(it.X, it.Y, it.Win.Width, it.Win.Height);
            it.Win.Show();
            it.Win.BringToFront();
            ((PinForm)it.Win).SetEditLook(true);
            it.Locked = false;
            it.Save();
        }

        void KeepAlive(object s, EventArgs e)
        {
            try
            {
                foreach (Item it in Items)
                {
                    if (!it.Locked || it.Win == null) continue;
                    IntPtr h = it.Win.Handle;
                    IntPtr parent = Native.GetParent(h);
                    if (parent == IntPtr.Zero || !Native.IsWindow(parent)) { Pin(it); continue; }
                    if (!Native.IsWindowVisible(parent))
                    {
                        Native.ShowWindow(parent, Native.SW_SHOWNOACTIVATE);
                        Native.SetWindowPos(parent, IntPtr.Zero, 0, 0, 0, 0,
                            Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE
                            | Native.SWP_SHOWWINDOW);
                    }
                    if (!Native.IsWindowVisible(h)) Native.ShowWindow(h, Native.SW_SHOWNOACTIVATE);
                }

                // 换壁纸后，透明底便签要重新采一次底色
                wallTick++;
                if (wallTick >= 6)
                {
                    wallTick = 0;
                    Wall.ScreenBitmap();
                    DateTime st = Wall.Stamp;
                    if (lastWall == DateTime.MinValue) lastWall = st;
                    else if (st != lastWall) { lastWall = st; RefreshTransparent(); }
                }
            }
            catch { }
        }

        void RefreshTransparent()
        {
            foreach (Item it in Items)
            {
                if (it.Type != "note" || !it.Transparent || it.Win == null) continue;
                ReRender(it);
                if (it.Locked) Pin(it);
            }
        }

        Item NewItemAt(string type)
        {
            Item it = Store.Create(type);
            int idx = Items.Count;
            it.X = 240 + (idx % 6) * 46;
            it.Y = 170 + (idx % 6) * 46;
            return it;
        }

        void AddNote()
        {
            Item it = NewItemAt("note");
            it.Width = 320;
            it.Label = "便签";
            File.WriteAllText(it.TextFile, "", Encoding.UTF8);
            it.Save();
            Items.Add(it);
            BuildWindow(it);
            Panel.Refill();
            OpenEditor(it);
        }

        void AddImage()
        {
            string path = null;
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "选择要钉在桌面的图片";
                d.Filter = "图片|*.png;*.jpg;*.jpeg;*.bmp;*.gif|所有文件|*.*";
                if (d.ShowDialog() != DialogResult.OK) return;
                path = d.FileName;
            }
            Item it = NewItemAt("image");
            it.Width = 420;
            it.Label = System.IO.Path.GetFileName(path);
            try
            {
                Bitmap src = Draw.LoadCopy(path);
                if (src == null) throw new Exception("无法读取图片");
                src.Save(it.SrcFile, ImageFormat.Png);
                src.Dispose();
            }
            catch
            {
                MessageBox.Show("读取图片失败。", "桌面钉板");
                return;
            }
            it.Save();
            Items.Add(it);
            BuildWindow(it);
            Pin(it);
            Panel.Refill();
        }

        void AddDoc()
        {
            string path = null;
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "选择要钉在桌面的文档（Word / Excel / PDF 等）";
                d.Filter = "文档|*.doc;*.docx;*.xls;*.xlsx;*.pdf;*.ppt;*.pptx;*.txt|所有文件|*.*";
                if (d.ShowDialog() != DialogResult.OK) return;
                path = d.FileName;
            }
            Item it = NewItemAt("doc");
            it.Width = 240;
            it.Path = path;
            it.Label = System.IO.Path.GetFileName(path);
            string thumb = System.IO.Path.Combine(it.Dir, "thumb.png");
            if (Draw.SaveShellThumb(path, thumb))
            {
                try { File.Copy(thumb, it.PreviewFile, true); } catch { }
            }
            it.Save();
            Items.Add(it);
            BuildWindow(it);
            Pin(it);
            Panel.Refill();
        }

        int Sel
        {
            get
            {
                int i = Panel.Lst.SelectedIndex;
                return (i >= 0 && i < Items.Count) ? i : -1;
            }
        }

        Item SelItem { get { int i = Sel; return i < 0 ? null : Items[i]; } }

        void EditSelected()
        {
            Item it = SelItem;
            if (it == null) { MessageBox.Show("先在列表里选一项。", "桌面钉板"); return; }
            OpenEditor(it);
        }

        void OpenEditor(Item it)
        {
            if (it.Type == "note")
            {
                string text = "";
                try { if (File.Exists(it.TextFile)) text = File.ReadAllText(it.TextFile, Encoding.UTF8); } catch { }
                text = text.Replace("\r\n", "\n").Replace("\n", "\r\n");
                using (NoteEditor ed = new NoteEditor(it, text, it.InkFile))
                {
                    DialogResult r = ed.ShowDialog();
                    if (r == DialogResult.OK)
                    {
                        File.WriteAllText(it.TextFile, ed.ResultText, Encoding.UTF8);
                        if (ed.ResultInk != null) ed.ResultInk.Save(it.InkFile, ImageFormat.Png);
                        it.Transparent = ed.ResultTransparent;
                        it.TextColor = ed.ResultTextColor;
                        it.FontName = ed.ResultFontName;
                        it.FontSize = ed.ResultFontSize;
                        it.BgColor = ed.ResultBgColor;
                        it.Save();
                        ReRender(it);
                        if (it.Locked) Pin(it);
                        Panel.Refill();
                    }
                    if (ed.ResultInk != null) ed.ResultInk.Dispose();
                }
                return;
            }
            string target = (it.Type == "image") ? it.SrcFile : it.Path;
            try
            {
                if (!File.Exists(target)) { MessageBox.Show("原文件已移动或删除。", "桌面钉板"); return; }
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(target) { UseShellExecute = true });
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "桌面钉板"); }
        }

        void ToggleLockSelected()
        {
            Item it = SelItem;
            if (it == null) { MessageBox.Show("先在列表里选一项。", "桌面钉板"); return; }
            if (it.Locked)
            {
                Unpin(it);
                MessageBox.Show("已解锁：拖动它调整位置，调好后点“移动/锁定”再锁回桌面。", "桌面钉板");
            }
            else
            {
                it.X = it.Win.Left;
                it.Y = it.Win.Top;
                Pin(it);
            }
        }

        void ApplyWidth()
        {
            Item it = SelItem;
            if (it == null) return;
            int w;
            if (!int.TryParse(Panel.TxtW.Text.Trim(), out w)) return;
            w = Math.Max(80, Math.Min(3000, w));
            it.Width = w;
            it.Save();
            ReRender(it);
            if (it.Locked) Pin(it);
        }

        void ApplyStyle()
        {
            Item it = SelItem;
            if (it == null || it.Type != "note") return;
            it.Transparent = Panel.CbTrans.Checked;
            it.TextColor = Panel.GetTextColor();
            string fn = Panel.FontValue;
            if (!string.IsNullOrEmpty(fn)) it.FontName = fn;
            it.BgColor = Panel.BgColorValue;
            it.Save();
            ReRender(it);
            if (it.Locked) Pin(it);
            Panel.Refill();
        }

        void DeleteSelected()
        {
            Item it = SelItem;
            if (it == null) return;
            if (MessageBox.Show("删除这条钉窗？", "桌面钉板", MessageBoxButtons.OKCancel) != DialogResult.OK) return;
            try { if (it.Win != null) it.Win.Close(); } catch { }
            Items.Remove(it);
            try { if (Directory.Exists(it.Dir)) Directory.Delete(it.Dir, true); } catch { }
            Panel.Refill();
        }

        void ExitApp()
        {
            try { Panel.HideTray(); } catch { }
            try { if (hook != IntPtr.Zero) Native.UnhookWindowsHookEx(hook); } catch { }
            Environment.Exit(0);
        }

        void StartHook()
        {
            hookProc = HookCallback;
            hook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, hookProc, IntPtr.Zero, 0);
        }

        IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (nCode >= 0 && wParam == (IntPtr)Native.WM_LBUTTONUP)
                {
                    Native.MSLLHOOKSTRUCT info =
                        (Native.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.MSLLHOOKSTRUCT));
                    int now = Environment.TickCount;
                    bool dbl = lastTick != 0
                               && (now - lastTick) <= (int)Native.GetDoubleClickTime()
                               && Math.Abs(info.pt.X - lastX) <= 5
                               && Math.Abs(info.pt.Y - lastY) <= 5;
                    if (dbl)
                    {
                        lastTick = 0;
                        int px = info.pt.X, py = info.pt.Y;
                        try { Panel.BeginInvoke((MethodInvoker)delegate { HitTest(px, py); }); }
                        catch { }
                    }
                    else
                    {
                        lastTick = now;
                        lastX = info.pt.X;
                        lastY = info.pt.Y;
                    }
                }
            }
            catch { }
            return Native.CallNextHookEx(hook, nCode, wParam, lParam);
        }

        void HitTest(int x, int y)
        {
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                Item it = Items[i];
                if (it.Win == null) continue;
                Rectangle r = new Rectangle(it.Win.Left, it.Win.Top, it.Win.Width, it.Win.Height);
                if (r.Contains(x, y))
                {
                    Panel.Lst.SelectedIndex = i;
                    OpenEditor(it);
                    return;
                }
            }
        }
    }

    static class Program
    {
        /// <summary>调试用：把每条钉窗实际渲染出来的位图导成 PNG，方便核对透明底效果。</summary>
        static void Dump()
        {
            string outDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pindesk_dump");
            Directory.CreateDirectory(outDir);
            StringBuilder log = new StringBuilder();
            foreach (Item it in Store.LoadAll())
            {
                Bitmap b = Draw.Render(it);
                if (b == null) continue;
                string f = System.IO.Path.Combine(outDir, it.Type + "_" + it.Id + ".png");
                b.Save(f, ImageFormat.Png);
                log.AppendLine(f + "  " + b.Width + "x" + b.Height +
                    "  transparent=" + it.Transparent + "  textcolor=" + it.TextColor +
                    "  at " + it.X + "," + it.Y);
                b.Dispose();
            }
            File.WriteAllText(System.IO.Path.Combine(outDir, "log.txt"), log.ToString(), Encoding.UTF8);
            try
            {
                Bitmap w = Wall.ScreenBitmap();
                if (w != null) w.Save(System.IO.Path.Combine(outDir, "wallpaper.png"), ImageFormat.Png);
            }
            catch { }
        }

        [STAThread]
        static void Main(string[] args)
        {
            try { Native.SetProcessDPIAware(); } catch { }

            if (args.Length > 0 && args[0] == "--dump") { Dump(); return; }

            bool created;
            Mutex mtx = new Mutex(true, "Local\\PinDeskMutex_9a2f", out created);
            if (!created)
            {
                try
                {
                    using (EventWaitHandle ev = EventWaitHandle.OpenExisting("Local\\PinDeskWake_9a2f"))
                        ev.Set();
                }
                catch { }
                return;
            }
            GC.KeepAlive(mtx);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            AppCtx ctx = new AppCtx();
            EventWaitHandle wake;
            try { wake = EventWaitHandle.OpenExisting("Local\\PinDeskWake_9a2f"); }
            catch
            {
                bool c2;
                wake = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\PinDeskWake_9a2f", out c2);
            }

            Thread th = new Thread(delegate()
            {
                while (true)
                {
                    wake.WaitOne();
                    try
                    {
                        ctx.Panel.BeginInvoke((MethodInvoker)delegate
                        {
                            ctx.Panel.ShowFromTray();
                        });
                    }
                    catch { }
                }
            });
            th.IsBackground = true;
            th.Start();

            Application.Run(ctx.Panel);
        }
    }
}

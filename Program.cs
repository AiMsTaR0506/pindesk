using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("桌面钉板")]
[assembly: System.Reflection.AssemblyProduct("桌面钉板")]
[assembly: System.Reflection.AssemblyVersion("4.8.0")]
[assembly: System.Reflection.AssemblyFileVersion("4.8.0")]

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
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_RBUTTONDOWN = 0x0204;
        public const int WM_MOUSEMOVE = 0x0200;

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
        [DllImport("user32.dll")]
        public static extern IntPtr SetCursor(IntPtr hCursor);
        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vk);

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
        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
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
        public int Height = 0;           // 0=按内容自动算高度；>0=手动拖出来的固定高度（便签）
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
                sb.AppendLine("height=" + Height);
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
                        case "height": it.Height = int.Parse(v); break;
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
            // 高度跟着内容走：一行就一行高，两行就两行高；空便签留一条能抓住的窄条
            if (textH <= 0 && inkH <= 0) h = 42;
            h = Math.Max(h, 42);
            // 手动拖过高度就按用户的来，内容超出的部分裁掉（便签本来就是"贴一张纸"）
            if (it.Height > 0) h = Math.Max(60, it.Height);
            if (inkH > 0)
            {
                int avail = h - pad * 2 - (int)textH - 8;
                if (avail < 24) avail = 0;
                if (inkH > avail) inkH = avail;
            }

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
                    using (GraphicsPath path = Round(new Rectangle(0, 0, w - 1, h - 1), 14))
                    {
                        using (SolidBrush b = new SolidBrush(bgCol)) g.FillPath(b, path);
                        Color border = bgLum < 128 ? Color.FromArgb(70, 255, 255, 255) : Color.FromArgb(229, 229, 231);
                        using (Pen p = new Pen(border)) g.DrawPath(p, path);
                    }
                    if (it.TextColor != 0) textCol = Color.FromArgb(it.TextColor);
                    else textCol = bgLum < 132 ? Color.FromArgb(245, 245, 247) : Color.FromArgb(29, 29, 31);
                }

                if (textH > 0)
                {
                    // 固定高度（手动拖出来的）时把文字裁在内容框里，不让它溢出到便签外面
                    if (it.Height > 0) g.SetClip(new Rectangle(pad, pad, textW, Math.Max(1, h - pad * 2)));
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
                g.ResetClip();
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
        public bool NoDrag;          // 拖边角改大小时置真，避免同时触发整窗拖动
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
                if (It.Locked || NoDrag) return;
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
            if (b != null)
            {
                Bounds = new Rectangle(It.X, It.Y, b.Width, b.Height);
                ApplyRegion(It.Type == "note" ? 14 : 10);
            }
        }

        /// <summary>把钉窗裁成圆角：区域比位图更容易做出苹果那种大圆角卡片。</summary>
        public void ApplyRegion(int radius)
        {
            try
            {
                if (Width <= 0 || Height <= 0) { Region = null; return; }
                if (radius <= 0) { Region = null; return; }
                using (GraphicsPath p = UI.Round(new Rectangle(0, 0, Width, Height), radius))
                    Region = new Region(p);
            }
            catch { }
        }

        public void SetEditLook(bool editing)
        {
            try { TopMost = editing; } catch { }
            Padding = editing ? new Padding(2) : new Padding(0);
            BackColor = editing ? Color.FromArgb(255, 90, 90) : Color.Black;
            Pic.Cursor = editing ? Cursors.SizeAll : Cursors.Default;
            ApplyRegion(editing ? 0 : (It != null && It.Type == "note" ? 14 : 10));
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
        static readonly string[] CjkPrefix =
        {
            "microsoft yahei", "microsoft jhenghei", "simsun", "nsimsun", "simhei", "kaiti",
            "fangsong", "dengxian", "mingliu", "pmingliu", "fz", "dfkai", "lisu", "youyuan",
            "hanyi", "source han", "noto sans cjk", "noto serif cjk", "st"
        };

        /// <summary>只留能显示中文的字体：名字是中文的，或者名字属于常见中文字体的英文名。</summary>
        static bool IsChineseFont(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string low = name.ToLowerInvariant();
            if (low.Contains("-ext")) return false;                             // 扩展区字体（ExtB/ExtG…），日常中文会缺字
            if (HasWeightSuffix(low)) return false;                             // 只留常规字重，菜单才不至于一长串
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (c >= 0x3400 && c <= 0x9FFF) return true;   // 中文名（微软雅黑 / 宋体 / 方正准圆…）
            }
            for (int i = 0; i < CjkPrefix.Length; i++)
            {
                string p = CjkPrefix[i];
                if (p.Length <= 2) continue;                   // 两字母前缀太容易误伤，单独判断
                if (low.StartsWith(p)) return true;
            }
            // 两字母前缀（方正 FZ、华文 ST、造字工房…）按“前缀+大写字母”判断
            if (low.StartsWith("fz") || low.StartsWith("st") || low.StartsWith("df")) return true;
            return false;
        }

        static readonly string[] WeightWords =
        {
            " light", " bold", " heavy", " semibold", " semilight", " medium", " black",
            " thin", " extralight", " ultralight", " extrabold", " ultrablack", " book", " demibold", " regular"
        };

        static bool HasWeightSuffix(string low)
        {
            for (int i = 0; i < WeightWords.Length; i++)
                if (low.EndsWith(WeightWords[i])) return true;
            return false;
        }

        public static string[] FontNames()
        {
            if (fontCache != null) return fontCache;
            List<string> list = new List<string>();
            try
            {
                foreach (FontFamily ff in FontFamily.Families)
                {
                    string n = ff.Name;
                    if (string.IsNullOrEmpty(n) || list.Contains(n)) continue;
                    if (!IsChineseFont(n)) continue;
                    list.Add(n);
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
        Chk cbTrans;
        ComboBox cbTxt;
        ComboBox cbSize;
        ComboBox cbFont;
        ComboBox cbPen;
        Nob btnBg;
        Nob btnBgReset;
        Nob btnPen;
        Nob btnClear;
        Nob PickColor;
        Nob PickFont;
        Nob PickSize;
        Nob PickPen;
        Panel pad;
        Panel card;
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
            ClientSize = new Size(528, 744);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;      // 不要系统标题栏，改成苹果风的圆角白窗
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = UI.Bg;
            DoubleBuffered = true;
            KeyPreview = true;
            Font = new Font("Microsoft YaHei UI", 9f);

            // ---- 顶部：三个圆点 + 标题（按住可拖动窗口）----
            Panel bar = new Panel();
            bar.SetBounds(0, 0, 528, 52);
            bar.BackColor = UI.Bg;
            bar.MouseDown += DragWindow;
            Controls.Add(bar);

            Dot dRed = new Dot();
            dRed.FillColor = Color.FromArgb(255, 95, 87);
            dRed.SetBounds(10, 15, 22, 22);
            dRed.Click += delegate { Cancel2(); };
            bar.Controls.Add(dRed);

            Dot dYellow = new Dot();
            dYellow.FillColor = Color.FromArgb(254, 188, 46);
            dYellow.SetBounds(34, 15, 22, 22);
            dYellow.Click += delegate { Cancel2(); };
            bar.Controls.Add(dYellow);

            Dot dGreen = new Dot();
            dGreen.FillColor = Color.FromArgb(40, 200, 64);
            dGreen.SetBounds(58, 15, 22, 22);
            dGreen.Click += delegate { Save2(); };
            bar.Controls.Add(dGreen);

            Label ttl = new Label();
            ttl.Text = "编辑便签";
            ttl.Font = new Font("Microsoft YaHei UI", 12.5f, FontStyle.Bold);
            ttl.ForeColor = UI.Text;
            ttl.BackColor = Color.Transparent;
            ttl.SetBounds(92, 7, 200, 24);
            ttl.MouseDown += DragWindow;
            bar.Controls.Add(ttl);

            Label tip = new Label();
            tip.Text = "上面打字，下面手写，两块都会出现在桌面便签上（顿号按 \\ 键）";
            tip.ForeColor = UI.Dim;
            tip.BackColor = Color.Transparent;
            tip.Font = new Font("Microsoft YaHei UI", 8f);
            tip.SetBounds(92, 31, 420, 15);
            tip.MouseDown += DragWindow;
            bar.Controls.Add(tip);

            // ---- 第一行：字号 / 笔画 / 笔色 / 清除手写 ----
            cbSize = DataCombo(new object[] { "12", "14", "16", "20", "24" });
            cbSize.SelectedItem = ((int)it.FontSize).ToString();
            if (cbSize.SelectedIndex < 0) cbSize.SelectedIndex = 1;
            PickSize = Pick.Button(cbSize, 14, 58, 86, 28);
            PickSize.Text = "字号 " + cbSize.Text;
            cbSize.SelectedIndexChanged += delegate { PickSize.Text = "字号 " + cbSize.Text; };
            Controls.Add(PickSize);

            cbPen = DataCombo(new object[] { "细", "中", "粗" });
            cbPen.SelectedIndex = 1;
            PickPen = Pick.Button(cbPen, 106, 58, 86, 28);
            PickPen.Text = "笔画 " + cbPen.Text;
            cbPen.SelectedIndexChanged += delegate { PickPen.Text = "笔画 " + cbPen.Text; };
            Controls.Add(PickPen);

            btnPen = new Nob();
            btnPen.Text = "笔色";
            btnPen.SetBounds(198, 58, 58, 28);
            btnPen.Click += delegate
            {
                using (ColorDialog cd = new ColorDialog())
                {
                    cd.Color = penColor;
                    if (cd.ShowDialog() == DialogResult.OK)
                    {
                        penColor = cd.Color;
                        UpdatePenBtn();
                    }
                }
            };
            Controls.Add(btnPen);

            btnClear = new Nob();
            btnClear.Text = "清除手写";
            btnClear.SetBounds(262, 58, 92, 28);
            btnClear.Click += delegate
            {
                if (ink != null)
                {
                    using (Graphics g = Graphics.FromImage(ink)) g.Clear(Color.Transparent);
                }
                pad.Invalidate();
            };
            Controls.Add(btnClear);

            // ---- 第二行：透明底 / 字色 ----
            cbTrans = new Chk();
            cbTrans.Text = "透明底（透出壁纸）";
            cbTrans.SetBounds(14, 94, 178, 26);
            cbTrans.Checked = it.Transparent;
            Controls.Add(cbTrans);

            cbTxt = DataCombo(TextStyle.Names);
            customTextColor = TextStyle.ToIndex(it.TextColor) == 4 ? it.TextColor : 0;
            cbTxt.SelectedIndex = TextStyle.ToIndex(it.TextColor);
            PickColor = Pick.Button(cbTxt, 200, 94, 150, 26);
            Controls.Add(PickColor);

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

            // ---- 第三行：字体 / 底色 / 默认底 ----
            Label lf = new Label();
            lf.Text = "字体";
            lf.ForeColor = UI.Dim;
            lf.BackColor = Color.Transparent;
            lf.SetBounds(14, 132, 34, 20);
            Controls.Add(lf);

            cbFont = DataCombo(TextStyle.FontNames());
            string fn0 = it.FontName;
            if (!cbFont.Items.Contains(fn0)) cbFont.Items.Add(fn0);
            cbFont.SelectedItem = fn0;
            PickFont = Pick.Button(cbFont, 50, 128, 190, 26);
            Controls.Add(PickFont);

            bgColor = it.BgColor;
            btnBg = new Nob();
            btnBg.Text = "底色";
            btnBg.SetBounds(246, 128, 58, 26);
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
            Controls.Add(btnBg);

            btnBgReset = new Nob();
            btnBgReset.Text = "默认底";
            btnBgReset.SetBounds(310, 128, 66, 26);
            btnBgReset.Click += delegate { bgColor = 0; UpdateBgBtn(); };
            Controls.Add(btnBgReset);

            UpdateBgBtn();
            UpdatePenBtn();

            // ---- 打字区：无边框输入框套在圆角白卡里 ----
            card = new Panel();
            card.SetBounds(14, 162, 500, 196);
            card.BackColor = Color.White;
            card.Paint += delegate(object s3, PaintEventArgs e3)
            {
                e3.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath p = UI.Round(new Rectangle(0, 0, card.Width - 1, card.Height - 1), 12))
                using (Pen pen = new Pen(UI.Line)) e3.Graphics.DrawPath(pen, p);
            };
            card.Resize += delegate
            {
                try { card.Region = new Region(UI.Round(new Rectangle(0, 0, card.Width, card.Height), 12)); }
                catch { }
            };
            Controls.Add(card);
            try { card.Region = new Region(UI.Round(new Rectangle(0, 0, 500, 196), 12)); }
            catch { }

            txt = new TextBox();
            txt.Multiline = true;
            txt.ScrollBars = ScrollBars.Vertical;
            txt.BorderStyle = BorderStyle.None;
            txt.BackColor = Color.White;
            txt.ForeColor = UI.Text;
            try { txt.Font = new Font(it.FontName, it.FontSize > 0 ? it.FontSize : 14f); }
            catch { txt.Font = new Font("Microsoft YaHei UI", 14f); }
            txt.Text = text;
            txt.SetBounds(16, 12, 466, 172);
            // 输入法在“英文标点/半角”状态下按 \ 出来的是反斜杠，中文句子里直接当顿号用
            txt.KeyPress += delegate(object s3, KeyPressEventArgs e3)
            {
                if (e3.KeyChar != '\\') return;
                int p3 = Math.Min(txt.SelectionStart, txt.Text.Length);
                char prev = ' ';
                for (int i3 = p3 - 1; i3 >= 0; i3--)
                {
                    if (!char.IsWhiteSpace(txt.Text[i3])) { prev = txt.Text[i3]; break; }
                }
                if (prev >= 0x3400 && prev <= 0x9FFF)
                {
                    e3.Handled = true;
                    txt.SelectedText = "、";
                }
            };
            card.Controls.Add(txt);

            // ---- 手写区：圆角白板 ----
            pad = new Panel();
            pad.SetBounds(14, 368, 500, 300);
            pad.BackColor = Color.White;
            pad.Paint += PadPaint;
            pad.MouseDown += PadDown;
            pad.MouseMove += PadMove;
            pad.MouseUp += delegate { drawing = false; };
            pad.Resize += delegate
            {
                try { pad.Region = new Region(UI.Round(new Rectangle(0, 0, pad.Width, pad.Height), 12)); }
                catch { }
            };
            Controls.Add(pad);
            try { pad.Region = new Region(UI.Round(new Rectangle(0, 0, 500, 300), 12)); }
            catch { }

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

            // ---- 底部：完成 / 取消 ----
            Nob btnOk = new Nob();
            btnOk.Text = "完成";
            btnOk.Radius = 10;
            btnOk.Fill = UI.Blue;
            btnOk.FillHot = Color.FromArgb(20, 135, 255);
            btnOk.FillDown = Color.FromArgb(0, 98, 214);
            btnOk.ForeColor = Color.White;
            btnOk.SetBounds(300, 688, 104, 40);
            btnOk.Click += delegate { Save2(); };
            Controls.Add(btnOk);

            Nob btnCancel = new Nob();
            btnCancel.Text = "取消";
            btnCancel.Radius = 10;
            btnCancel.SetBounds(412, 688, 104, 40);
            btnCancel.Click += delegate { Cancel2(); };
            Controls.Add(btnCancel);

            cbSize.SelectedIndexChanged += delegate { UpdateTextFont(); };
            cbFont.SelectedIndexChanged += delegate { UpdateTextFont(); };
            cbPen.SelectedIndexChanged += delegate
            {
                penWidth = cbPen.SelectedIndex == 0 ? 2 : (cbPen.SelectedIndex == 1 ? 4 : 7);
            };

            KeyDown += delegate(object s6, KeyEventArgs e6)
            {
                if (e6.KeyCode == Keys.Escape) Cancel2();
            };

            Paint += delegate(object s7, PaintEventArgs e7)
            {
                e7.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath p = UI.Round(new Rectangle(0, 0, ClientSize.Width - 1, ClientSize.Height - 1), 14))
                using (Pen pen = new Pen(UI.Line)) e7.Graphics.DrawPath(pen, p);
            };
            try { Region = new Region(UI.Round(new Rectangle(0, 0, ClientSize.Width, ClientSize.Height), 14)); }
            catch { }

            FormClosing += delegate(object s, FormClosingEventArgs e)
            {
                if (!saved)
                {
                    saved = true;
                    DialogResult = DialogResult.Cancel;
                }
            };
        }

        /// <summary>藏起来的真下拉框，只当数据源；界面上看到的是自绘按钮 + 苹果风菜单。</summary>
        ComboBox DataCombo(object[] items)
        {
            ComboBox cb = new ComboBox();
            cb.DropDownStyle = ComboBoxStyle.DropDownList;
            cb.FlatStyle = FlatStyle.Flat;
            cb.Visible = false;
            cb.Items.AddRange(items);
            cb.SetBounds(-300, -300, 40, 20);
            Controls.Add(cb);
            return cb;
        }

        void DragWindow(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            Native.ReleaseCapture();
            Native.SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
        }

        void Cancel2()
        {
            saved = true;
            DialogResult = DialogResult.Cancel;
            Close();
        }

        void PadPaint(object s, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillRectangle(b, pad.ClientRectangle);
            if (ink != null) g.DrawImage(ink, 0, 0);
            using (GraphicsPath p = UI.Round(new Rectangle(0, 0, pad.Width - 1, pad.Height - 1), 12))
            using (Pen pen = new Pen(UI.Line)) g.DrawPath(pen, p);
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

        void UpdatePenBtn()
        {
            if (btnPen == null) return;
            btnPen.Swatch = penColor;      // 白底按钮 + 右侧色点，不把整个按钮涂黑
            btnPen.Invalidate();
        }

        void UpdateBgBtn()
        {
            if (btnBg == null) return;
            Color c = bgColor != 0 ? Color.FromArgb(bgColor) : Color.White;
            btnBg.Swatch = c;
            btnBg.Invalidate();
        }

        void Save2()
        {
            ResultText = txt.Text;
            ResultInk = (Bitmap)ink.Clone();
            ResultTransparent = cbTrans.Checked;
            int ti = cbTxt.SelectedIndex;
            ResultTextColor = ti == 4 ? customTextColor : TextStyle.FromIndex(ti);
            ResultFontName = (cbFont.SelectedItem as string);
            if (string.IsNullOrEmpty(ResultFontName)) ResultFontName = "Microsoft YaHei UI";
            ResultBgColor = bgColor;
            int fs2;
            if (int.TryParse(cbSize.SelectedItem == null ? "" : cbSize.SelectedItem.ToString(), out fs2) && fs2 > 0)
                ResultFontSize = fs2;
            saved = true;
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    /// <summary>自绘下拉按钮 + 苹果风菜单的通用工厂，编辑器与面板共用一套菜单长相。</summary>
    static class Pick
    {
        public static ContextMenuStrip Menu()
        {
            ContextMenuStrip m = new ContextMenuStrip();
            m.Font = new Font("Microsoft YaHei UI", 9.5f);
            m.Renderer = new AppleMenuRenderer();
            m.ShowImageMargin = false;
            m.ShowCheckMargin = true;
            m.BackColor = Color.White;
            m.Padding = new Padding(0, 5, 0, 5);
            m.DropShadowEnabled = true;
            m.Opened += delegate
            {
                try { m.Region = new Region(UI.Round(new Rectangle(0, 0, m.Width, m.Height), 10)); }
                catch { }
            };
            return m;
        }

        public static Nob Button(ComboBox cb, int x, int y, int w, int h)
        {
            Nob b = new Nob();
            b.SelectStyle = true;
            b.Radius = 8;
            b.Font = new Font("Microsoft YaHei UI", 9f);
            b.SetBounds(x, y, w, h);
            b.Text = cb.SelectedIndex >= 0 ? cb.Text : "";
            b.Click += delegate
            {
                if (!b.Enabled) return;
                ContextMenuStrip m = Menu();
                for (int i = 0; i < cb.Items.Count; i++)
                {
                    int idx = i;
                    object o = cb.Items[i];
                    ToolStripMenuItem mi = new ToolStripMenuItem(o == null ? "" : o.ToString());
                    mi.Checked = (cb.SelectedIndex == idx);
                    mi.Click += delegate { cb.SelectedIndex = idx; };
                    m.Items.Add(mi);
                }
                m.Show(b, new Point(0, b.Height - 4));
            };
            cb.SelectedIndexChanged += delegate { b.Text = cb.SelectedIndex >= 0 ? cb.Text : ""; };
            return b;
        }
    }

    /// <summary>界面基础：苹果风格的配色、圆角路径与控件。</summary>
    static class UI
    {
        public static readonly Color Bg = Color.FromArgb(245, 245, 247);
        public static readonly Color Card = Color.White;
        public static readonly Color Line = Color.FromArgb(226, 226, 230);
        public static readonly Color Text = Color.FromArgb(29, 29, 31);
        public static readonly Color Dim = Color.FromArgb(134, 134, 139);
        public static readonly Color Blue = Color.FromArgb(0, 122, 255);
        public static readonly Color Red = Color.FromArgb(255, 59, 48);

        public static GraphicsPath Round(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (radius <= 0) { p.AddRectangle(r); return p; }
            int d = radius * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    /// <summary>圆角扁平按钮，带悬停与按下反馈。</summary>
    class Nob : Button
    {
        public int Radius = 9;
        public Color Fill = Color.White;
        public Color FillHot = Color.FromArgb(243, 243, 246);
        public Color FillDown = Color.FromArgb(231, 231, 236);
        public Color Edge = Color.FromArgb(0, 0, 0, 0);   // 默认不描边，描边在浅底上会显成一圈黑线
        public bool SelectStyle;                          // 下拉选择用的样式：文字靠左 + 右侧小箭头
        public Color Swatch = Color.Empty;                // 非空时在右侧画一个色点（笔色 / 底色按钮）
        bool hot, down;

        public Nob()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Color.Transparent;
            Font = new Font("Microsoft YaHei UI", 9f);
            ForeColor = UI.Text;
            Cursor = Cursors.Hand;
            UseVisualStyleBackColor = false;
        }

        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color fill = down ? FillDown : (hot ? FillHot : Fill);
            if (!Enabled) fill = Color.FromArgb(240, 240, 243);
            Rectangle rc = new Rectangle(0, 0, Width - 1, Height - 1);
            // 圆角以外的地方先铺上父控件的底色，否则会露出黑色直角
            if (Parent != null)
            {
                using (SolidBrush bg = new SolidBrush(Parent.BackColor)) g.FillRectangle(bg, ClientRectangle);
            }
            using (GraphicsPath p = UI.Round(rc, Radius))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
                if (Edge.A > 0)
                {
                    using (Pen pen = new Pen(Edge)) g.DrawPath(pen, p);
                }
            }
            Color tc = Enabled ? ForeColor : Color.FromArgb(160, 160, 165);
            if (SelectStyle)
            {
                TextRenderer.DrawText(g, Text, Font,
                    new Rectangle(10, 0, Math.Max(1, rc.Width - 32), rc.Height), tc,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                TextRenderer.DrawText(g, "⌄", Font,
                    new Rectangle(rc.Width - 24, 1, 16, rc.Height), Color.FromArgb(150, 150, 155),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            else
            {
                int tw = rc.Width - (Swatch != Color.Empty ? 24 : 0);
                TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Math.Max(1, tw), rc.Height), tc,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
            if (Swatch != Color.Empty)
            {
                int cx = rc.Right - 16, cy = rc.Height / 2;
                Rectangle dot = new Rectangle(cx - 7, cy - 7, 14, 14);
                using (SolidBrush b = new SolidBrush(Swatch)) g.FillEllipse(b, dot);
                using (Pen pen = new Pen(Color.FromArgb(70, 0, 0, 0))) g.DrawEllipse(pen, dot);
            }
        }
    }

    /// <summary>自绘复选框：圆角小方块 + 对勾，默认不带系统黑框。</summary>
    class Chk : CheckBox
    {
        public Chk()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = new Font("Microsoft YaHei UI", 9f);
            ForeColor = UI.Text;
            Cursor = Cursors.Hand;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Parent != null)
                using (SolidBrush bg = new SolidBrush(Parent.BackColor)) g.FillRectangle(bg, ClientRectangle);

            Rectangle box = new Rectangle(1, (Height - 16) / 2, 16, 16);
            using (GraphicsPath p = UI.Round(box, 4))
            {
                using (SolidBrush b = new SolidBrush(Checked ? UI.Blue : Color.White)) g.FillPath(b, p);
                if (!Checked)
                {
                    using (Pen pen = new Pen(Color.FromArgb(196, 196, 202), 1.4f)) g.DrawPath(pen, p);
                }
            }
            if (Checked)
            {
                using (Pen pen = new Pen(Color.White, 2f))
                {
                    pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                    pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                    g.DrawLines(pen, new Point[]
                    {
                        new Point(box.Left + 4, box.Top + 8),
                        new Point(box.Left + 7, box.Top + 11),
                        new Point(box.Left + 12, box.Top + 5)
                    });
                }
            }
            Color tc = Enabled ? ForeColor : Color.FromArgb(160, 160, 165);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(box.Right + 7, 0, Math.Max(1, Width - box.Right - 7), Height),
                tc, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>窗口标题栏上的红黄绿小圆点。</summary>
    class Dot : Control
    {
        public Color FillColor = Color.Gray;
        bool hot;

        public Dot()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(24, 24);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int d = 12;
            Rectangle r = new Rectangle((Width - d) / 2, (Height - d) / 2, d, d);
            using (SolidBrush b = new SolidBrush(FillColor)) g.FillEllipse(b, r);
            if (hot)
            {
                using (Pen p = new Pen(Color.FromArgb(90, 0, 0, 0), 1))
                    g.DrawEllipse(p, r.X, r.Y, r.Width - 1, r.Height - 1);
            }
        }
    }

    /// <summary>
    /// 自动升级：照「知鸟学习助手」那套做的。
    /// 1) 版本号取自程序集 AssemblyVersion，不再手写在常量里；
    /// 2) 按 Release 附件的固定资产名精确匹配，并拿 size 校验，防止下到半截或下到源码包；
    /// 3) 下载走「curl 直连 → 国内镜像 → HttpClient」多通道，速度低于阈值自动换道（GitHub 资产会 302 到 Azure，国内直连基本断流）；
    /// 4) 先写 .part，校验字节数合格才改名；
    /// 5) 替换用「自身改名成 .exe.old → 复制新文件 → 启动新进程」，失败回滚，bat 只作为改名失败时的兜底。
    /// </summary>
    static class Updater
    {
        const string Owner = "AiMsTaR0506";
        const string Repo = "pindesk";
        // Release 附件的名字必须是 ASCII：GitHub 会把中文附件名压成 default.exe，
        // 这样「按固定资产名匹配」就失效了，镜像 URL 里也容易出问题。
        public const string AssetName = "pindesk.exe";

        /// <summary>本地程序文件名（可以和附件名不同）。</summary>
        public const string ExeName = "桌面钉板.exe";

        /// <summary>国内可用加速镜像，按顺序回退。</summary>
        static readonly string[] Mirrors = new string[]
        {
            "https://ghproxy.net/",
            "https://gh-proxy.com/",
            "https://ghfast.top/"
        };

        public static Version Current
        {
            get
            {
                try
                {
                    Version v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                    if (v != null && v.Major > 0)
                        return new Version(v.Major, v.Minor, v.Build < 0 ? 0 : v.Build);
                }
                catch { }
                return new Version(4, 1, 0);
            }
        }

        /// <summary>界面上显示的版本号。</summary>
        public static string Ver
        {
            get
            {
                Version v = Current;
                return v.Build > 0 ? v.Major + "." + v.Minor + "." + v.Build : v.Major + "." + v.Minor;
            }
        }

        public static string LatestTag = "";
        public static string LatestExeUrl = "";
        public static string LatestPage = "";
        public static long LatestSize = 0;
        public static string LatestNotes = "";
        public static bool NoRelease = false;
        public static bool NoAsset = false;

        public static string ReleasesUrl
        {
            get { return "https://github.com/" + Owner + "/" + Repo + "/releases"; }
        }

        static string ApiUrl
        {
            get { return "https://api.github.com/repos/" + Owner + "/" + Repo + "/releases/latest"; }
        }

        static void Prep()
        {
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; } catch { }
        }

        public static bool Check(out string err)
        {
            err = "";
            NoRelease = false;
            NoAsset = false;
            LatestTag = "";
            LatestExeUrl = "";
            LatestPage = "";
            LatestSize = 0;
            LatestNotes = "";
            try
            {
                Prep();
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(ApiUrl);
                req.UserAgent = "pindesk-updater";
                req.Accept = "application/vnd.github+json";
                req.Timeout = 15000;
                req.ReadWriteTimeout = 15000;
                string json;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream st = resp.GetResponseStream())
                using (StreamReader rd = new StreamReader(st, Encoding.UTF8))
                    json = rd.ReadToEnd();

                LatestTag = StrValue(json, "tag_name");
                LatestPage = StrValue(json, "html_url");
                LatestNotes = StrValue(json, "body");
                ParseAsset(json, out LatestExeUrl, out LatestSize);
                if (LatestExeUrl.Length == 0) NoAsset = true;
                return true;
            }
            catch (WebException wex)
            {
                HttpWebResponse wr = wex.Response as HttpWebResponse;
                if (wr != null && (int)wr.StatusCode == 404)
                {
                    NoRelease = true;   // 仓库刚建，还没发过 Release
                    return true;
                }
                err = wex.Message;
                return false;
            }
            catch (Exception ex) { err = ex.Message; return false; }
        }

        /// <summary>在 assets 数组里找名字正好等于 AssetName 的那个附件（找不到再退而求其次取第一个 .exe）。
        /// 注意：GitHub 返回的附件对象里 name / size 排在 browser_download_url 之前，
        /// 所以必须按「附件对象」切块解析，不能只取 url 后面的内容。</summary>
        static void ParseAsset(string json, out string url, out long size)
        {
            url = "";
            size = 0;
            string firstExe = "";
            long firstExeSize = 0;
            string sep = "/releases/assets/";   // 每个附件对象的 url 都长这样，用它当分隔
            int i = 0;
            while (true)
            {
                i = json.IndexOf(sep, i, StringComparison.Ordinal);
                if (i < 0) break;
                int next = json.IndexOf(sep, i + sep.Length, StringComparison.Ordinal);
                string chunk = next < 0 ? json.Substring(i) : json.Substring(i, next - i);

                string u = StrValue(chunk, "browser_download_url");
                if (u.Length > 0)
                {
                    int ue = chunk.IndexOf(u, StringComparison.Ordinal) + u.Length;
                    if (ue > 0 && ue <= chunk.Length) chunk = chunk.Substring(0, ue);
                }
                string nm = StrValue(chunk, "name");
                long sz = LongValue(chunk, "size");

                if (string.Equals(nm, AssetName, StringComparison.OrdinalIgnoreCase))
                {
                    url = u;
                    size = sz;
                    return;
                }
                if (firstExe.Length == 0 && u.ToLower().EndsWith(".exe"))
                {
                    firstExe = u;
                    firstExeSize = sz;
                }
                if (next < 0) break;
                i = next;
            }
            url = firstExe;
            size = firstExeSize;
        }

        static string StrValue(string json, string key)
        {
            int i = json.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
            if (i < 0) return "";
            int c = json.IndexOf(':', i);
            if (c < 0) return "";
            int q1 = json.IndexOf('"', c + 1);
            if (q1 < 0) return "";
            int q2 = json.IndexOf('"', q1 + 1);
            if (q2 < 0) return "";
            return json.Substring(q1 + 1, q2 - q1 - 1);
        }

        static long LongValue(string json, string key)
        {
            int i = json.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
            if (i < 0) return 0;
            int c = json.IndexOf(':', i);
            if (c < 0) return 0;
            int p = c + 1;
            while (p < json.Length && (json[p] == ' ' || json[p] == '\t')) p++;
            int s = p;
            while (p < json.Length && json[p] >= '0' && json[p] <= '9') p++;
            long v;
            if (p > s && long.TryParse(json.Substring(s, p - s), out v)) return v;
            return 0;
        }

        public static bool IsNewer(string tag, string cur)
        {
            Version a = ParseVer(tag);
            Version b = ParseVer(cur);
            if (a == null || b == null) return false;
            return a > b;
        }

        static Version ParseVer(string s)
        {
            if (s == null) return null;
            s = s.Trim().TrimStart('v', 'V');
            Version v;
            if (Version.TryParse(s, out v)) return v;
            return null;
        }

        public static string TempExe
        {
            get
            {
                string name = "pindesk_" + (LatestTag == "" ? "new" : LatestTag.TrimStart('v', 'V')) + ".exe";
                return System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pindesk_update", name);
            }
        }

        /// <summary>多通道下载到 dest，返回是否成功（字节数要和 Release 里记的一致）。</summary>
        public static bool Download(string url, string dest)
        {
            string part = dest + ".part";
            try
            {
                string dir = System.IO.Path.GetDirectoryName(dest);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            }
            catch { }
            try { if (File.Exists(part)) File.Delete(part); } catch { }

            // 通道顺序：先镜像、直连放最后。
            // 实测国内直连 GitHub 资产经常直接 TLS 超时（不是慢，是连不上），
            // 放第一条每次都要白等十几秒，所以降级成兜底。
            List<string[]> tries = new List<string[]>();
            foreach (string m in Mirrors)
            {
                string host = m.Replace("https://", "").TrimEnd('/');
                tries.Add(new string[] { host, m + url, "6" });
            }
            tries.Add(new string[] { "GitHub直连", url, "6" });

            foreach (string[] t in tries)
            {
                try { if (File.Exists(part)) File.Delete(part); } catch { }
                int minKb = 6;
                int.TryParse(t[2], out minKb);
                WriteLog("下载尝试 " + t[0]);
                if (TryCurl(t[1], part, minKb))
                {
                    try
                    {
                        if (File.Exists(dest)) File.Delete(dest);
                        File.Move(part, dest);
                        WriteLog("下载成功，通道 " + t[0] + "，字节 " + new FileInfo(dest).Length);
                        return true;
                    }
                    catch (Exception ex) { WriteLog("改名失败：" + ex.Message); }
                }
                else WriteLog("通道 " + t[0] + " 失败");
            }

            try { if (File.Exists(part)) File.Delete(part); } catch { }
            if (TryHttp(url, part))
            {
                try
                {
                    if (File.Exists(dest)) File.Delete(dest);
                    File.Move(part, dest);
                    return true;
                }
                catch { }
            }
            try { if (File.Exists(part)) File.Delete(part); } catch { }
            return false;
        }

        static bool SizeOk(string part)
        {
            try
            {
                long len = new FileInfo(part).Length;
                if (LatestSize > 0) return len == LatestSize;
                return len > 1024;
            }
            catch { return false; }
        }

        static bool TryCurl(string url, string part, int minKb)
        {
            try
            {
                string args = "-L --retry 1 --retry-delay 2 --connect-timeout 8 --max-time 1800 "
                    + "--speed-limit " + (minKb * 1024) + " --speed-time 20 -sS -o \"" + part + "\" \"" + url + "\"";
                ProcessStartInfo psi = new ProcessStartInfo("curl.exe", args);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                using (Process p = Process.Start(psi))
                {
                    if (p == null) { WriteLog("  curl 起不来"); return false; }
                    if (!p.WaitForExit(1800000)) { try { p.Kill(); } catch { } WriteLog("  curl 超时被杀"); return false; }
                    if (p.ExitCode != 0) { WriteLog("  curl 退出码 " + p.ExitCode); return false; }
                }
                if (!SizeOk(part))
                {
                    long len = 0;
                    try { len = new FileInfo(part).Length; } catch { }
                    WriteLog("  字节数不符：拿到 " + len + "，应为 " + LatestSize);
                    return false;
                }
                return true;
            }
            catch (Exception ex) { WriteLog("  curl 异常：" + ex.Message); return false; }
        }

        static bool TryHttp(string url, string part)
        {
            try
            {
                Prep();
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.UserAgent = "pindesk-updater";
                req.Timeout = 60000;
                req.ReadWriteTimeout = 60000;
                req.AllowAutoRedirect = true;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream st = resp.GetResponseStream())
                using (FileStream fs = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None, 81920))
                {
                    byte[] buf = new byte[81920];
                    int n;
                    while ((n = st.Read(buf, 0, buf.Length)) > 0) fs.Write(buf, 0, n);
                }
                return SizeOk(part);
            }
            catch { return false; }
        }

        /// <summary>升级日志固定写这里，界面报错和 --update 都往同一个文件记。</summary>
        public static string LogPath
        {
            get { return System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pindesk_update", "update.log"); }
        }

        public static void WriteLog(string msg)
        {
            try
            {
                string f = LogPath;
                string d = System.IO.Path.GetDirectoryName(f);
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
                File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + msg + "\r\n", new UTF8Encoding(false));
            }
            catch { }
        }

        /// <summary>无界面升级（--update）：查 → 下 → 换 → 重启，过程写日志。返回是否真的换了。</summary>
        public static bool RunHeadless()
        {
            WriteLog("==== 无界面升级开始 当前 v" + Ver + " ====");

            string err = "";
            if (!Check(out err)) { WriteLog("检查失败：" + err); return false; }
            if (NoRelease) { WriteLog("仓库还没有 Release"); return false; }
            if (!IsNewer(LatestTag, Ver)) { WriteLog("已是最新，远端 " + LatestTag); return false; }
            if (LatestExeUrl.Length == 0) { WriteLog("Release " + LatestTag + " 没挂 " + AssetName); return false; }

            WriteLog("发现新版本 " + LatestTag + "（" + (LatestSize > 0 ? LatestSize + " 字节" : "字节数未知") + "），开始下载");
            string dest = TempExe;
            if (!Download(LatestExeUrl, dest)) { WriteLog("下载失败：所有通道都没成功"); return false; }
            long got = 0;
            try { got = new FileInfo(dest).Length; } catch { }
            WriteLog("下载完成 " + got + " 字节");

            if (!InstallAndRestart(dest, out err)) { WriteLog("替换失败：" + err); return false; }
            WriteLog("已替换并启动新版本 " + LatestTag);
            return true;
        }

        /// <summary>自身改名备份 → 新文件放回原路径 → 启动新版本。中途失败回滚；改名失败才用 bat 兜底。</summary>
        public static bool InstallAndRestart(string newExe, out string err)
        {
            err = "";
            string self = Application.ExecutablePath;
            string bak = self + ".old";
            string dir = System.IO.Path.GetDirectoryName(self);

            try { if (File.Exists(bak)) File.Delete(bak); } catch { }

            bool renamed = false;
            try { File.Move(self, bak); renamed = true; }
            catch { }

            if (renamed)
            {
                try { File.Copy(newExe, self, true); }
                catch (Exception ex)
                {
                    try { if (File.Exists(self)) File.Delete(self); } catch { }
                    try { File.Move(bak, self); } catch { }
                    err = "写入新版本失败：" + ex.Message;
                    return false;
                }
                try
                {
                    // 带 --resume：新进程会等旧进程放掉单实例锁再接管，不会被当成重复实例退掉
                    ProcessStartInfo psi = new ProcessStartInfo(self, "--resume");
                    psi.WorkingDirectory = dir;
                    Process.Start(psi);
                }
                catch (Exception ex)
                {
                    err = "新版本已就位但启动失败，手动双击程序即可：" + ex.Message;
                }
                return true;
            }

            // 兜底：改名被占（极少见），交给 bat 等我退出后再换
            try
            {
                string staged = System.IO.Path.Combine(dir, "update.new.exe");
                File.Copy(newExe, staged, true);
                string bat = System.IO.Path.Combine(dir, "apply-update.bat");
                string[] lines = new string[]
                {
                    "@echo off",
                    "chcp 65001 >nul",
                    "cd /d \"%~dp0\"",
                    ":wait",
                    "tasklist /fi \"imagename eq " + ExeName + "\" 2>nul | find /i \"" + ExeName + "\" >nul",
                    "if not errorlevel 1 (timeout /t 1 /nobreak >nul & goto wait)",
                    "if exist \"" + ExeName + "\" copy /y \"" + ExeName + "\" \"" + ExeName + ".old\" >nul 2>nul",
                    "move /y \"update.new.exe\" \"" + ExeName + "\" >nul 2>nul",
                    "start \"\" \"" + ExeName + "\" --resume",
                    "del \"%~f0\" >nul 2>nul"
                };
                File.WriteAllText(bat, string.Join("\r\n", lines) + "\r\n", new UTF8Encoding(false));
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c \"" + bat + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WorkingDirectory = dir;
                Process.Start(psi);
                return true;
            }
            catch (Exception ex)
            {
                err = "替换失败：" + ex.Message;
                return false;
            }
        }
    }

    /// <summary>苹果风格的弹出菜单：白底圆角、悬停蓝底白字、左侧细对勾。</summary>
    class AppleMenuRenderer : ToolStripRenderer
    {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(Color.White)) e.Graphics.FillRectangle(b, e.AffectedBounds);
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            using (GraphicsPath p = UI.Round(r, 10))
            using (Pen pen = new Pen(Color.FromArgb(224, 224, 228))) e.Graphics.DrawPath(pen, p);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected && !e.Item.Pressed) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rc = new Rectangle(3, 1, e.Item.Width - 7, e.Item.Height - 3);
            using (GraphicsPath p = UI.Round(rc, 5))
            using (SolidBrush b = new SolidBrush(e.Item.Pressed ? Color.FromArgb(0, 98, 214) : UI.Blue))
                g.FillPath(b, p);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Selected ? Color.White : (e.Item.Enabled ? UI.Text : UI.Dim);
            base.OnRenderItemText(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rc = e.ImageRectangle;
            Color col = e.Item.Selected ? Color.White : UI.Blue;
            using (Pen pen = new Pen(col, 1.8f))
            {
                pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                g.DrawLines(pen, new Point[]
                {
                    new Point(rc.Left + 4, rc.Top + rc.Height / 2),
                    new Point(rc.Left + 7, rc.Bottom - 4),
                    new Point(rc.Right - 3, rc.Top + 4)
                });
            }
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            using (Pen pen = new Pen(Color.FromArgb(232, 232, 236)))
                e.Graphics.DrawLine(pen, 8, e.Item.Height / 2, e.Item.Width - 8, e.Item.Height / 2);
        }
    }

    /// <summary>圆角白底输入框底托：不描边，避免出现一圈黑线。</summary>
    class Field : Control
    {
        public Field()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.White;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Parent != null)
                using (SolidBrush bg = new SolidBrush(Parent.BackColor)) g.FillRectangle(bg, ClientRectangle);
            using (GraphicsPath p = UI.Round(new Rectangle(0, 0, Width - 1, Height - 1), 8))
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillPath(b, p);
        }
    }

    /// <summary>自绘轻确认框：无系统标题栏、无提示音，只有两个圆角按钮。</summary>
    class Ask : Form
    {
        bool ok;

        Ask(string title, string body, string okText)
        {
            Text = "桌面钉板";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(372, 176);
            BackColor = UI.Bg;
            Font = new Font("Microsoft YaHei UI", 9.5f);
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            KeyPreview = true;

            Label t = new Label();
            t.Text = title;
            t.Font = new Font("Microsoft YaHei UI", 12f, FontStyle.Bold);
            t.ForeColor = UI.Text;
            t.BackColor = Color.Transparent;
            t.SetBounds(24, 22, 324, 26);
            Controls.Add(t);

            Label b = new Label();
            b.Text = body;
            b.ForeColor = UI.Dim;
            b.BackColor = Color.Transparent;
            b.SetBounds(24, 54, 324, 44);
            Controls.Add(b);

            Nob no = new Nob();
            no.Text = "取消";
            no.SetBounds(24, 112, 150, 40);
            no.Click += delegate { Close(); };
            Controls.Add(no);

            Nob yes = new Nob();
            yes.Text = okText;
            yes.Fill = UI.Red;
            yes.FillHot = Color.FromArgb(255, 79, 68);
            yes.FillDown = Color.FromArgb(214, 40, 30);
            yes.Edge = Color.FromArgb(0, 0, 0, 0);
            yes.ForeColor = Color.White;
            yes.SetBounds(198, 112, 150, 40);
            yes.Click += delegate { ok = true; Close(); };
            Controls.Add(yes);

            Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath p = UI.Round(new Rectangle(0, 0, Width - 1, Height - 1), 14))
                using (Pen pen = new Pen(UI.Line)) e.Graphics.DrawPath(pen, p);
            };
            try { Region = new Region(UI.Round(new Rectangle(0, 0, ClientSize.Width, ClientSize.Height), 14)); }
            catch { }

            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape) Close();
                if (e.KeyCode == Keys.Enter) { ok = true; Close(); }
            };
        }

        public static bool Confirm(string title, string body)
        {
            using (Ask a = new Ask(title, body, "确定"))
            {
                a.ShowDialog();
                return a.ok;
            }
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
        public event EventHandler AddNote, AddImage, AddDoc, EditSel, LockSel, DelSel, ExitApp, WidthChanged, NoteStyleChanged, CheckUpdate;
        bool syncing;
        List<Item> bound;
        int bgColor;
        int customTextColor;
        NotifyIcon tray;
        ContextMenuStrip trayMenu;
        bool reallyExit;
        bool balloonShown;
        Label sub;                        // 标题下面那行小字，兼作提示条
        Nob PickColor, PickFont;          // 代理字色 / 字体两个下拉框的自绘按钮
        System.Windows.Forms.Timer toast;
        string subDefault = "";

        public PanelForm()
        {
            Text = "桌面钉板";
            ClientSize = new Size(428, 582);
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.Manual;
            Font = new Font("Microsoft YaHei UI", 9f);
            BackColor = UI.Bg;
            TopMost = true;
            DoubleBuffered = true;

            Panel bar = new Panel();
            bar.SetBounds(0, 0, 428, 58);
            bar.BackColor = UI.Bg;
            bar.MouseDown += DragWindow;
            Controls.Add(bar);

            Dot dRed = new Dot();
            dRed.FillColor = Color.FromArgb(255, 95, 87);
            dRed.SetBounds(10, 16, 24, 24);
            dRed.Click += delegate { HideToTray(); };
            bar.Controls.Add(dRed);

            Dot dYellow = new Dot();
            dYellow.FillColor = Color.FromArgb(254, 188, 46);
            dYellow.SetBounds(34, 16, 24, 24);
            dYellow.Click += delegate { HideToTray(); };
            bar.Controls.Add(dYellow);

            Dot dGreen = new Dot();
            dGreen.FillColor = Color.FromArgb(40, 200, 64);
            dGreen.SetBounds(58, 16, 24, 24);
            dGreen.Click += delegate
            {
                TopMost = !TopMost;
                tray.ShowBalloonTip(1200, "桌面钉板", TopMost ? "面板已置顶" : "面板已取消置顶", ToolTipIcon.None);
            };
            bar.Controls.Add(dGreen);

            Label t = new Label();
            t.Text = "桌面钉板";
            t.Font = new Font("Microsoft YaHei UI", 13f, FontStyle.Bold);
            t.ForeColor = UI.Text;
            t.BackColor = Color.Transparent;
            t.SetBounds(86, 6, 240, 26);
            t.MouseDown += DragWindow;
            bar.Controls.Add(t);

            sub = new Label();
            sub.Text = "双击桌面钉窗即可编辑 · v" + Updater.Ver;
            subDefault = sub.Text;
            sub.ForeColor = UI.Dim;
            sub.BackColor = Color.Transparent;
            sub.Font = new Font("Microsoft YaHei UI", 8f);
            sub.SetBounds(86, 32, 330, 18);
            sub.MouseDown += DragWindow;
            bar.Controls.Add(sub);

            Panel card = new Panel();
            card.SetBounds(14, 64, 400, 200);
            card.BackColor = UI.Card;
            card.Paint += delegate(object s3, PaintEventArgs e3)
            {
                e3.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath p = UI.Round(new Rectangle(0, 0, card.Width - 1, card.Height - 1), 12))
                using (Pen pen = new Pen(UI.Line)) e3.Graphics.DrawPath(pen, p);
            };
            card.Resize += delegate
            {
                try { card.Region = new Region(UI.Round(new Rectangle(0, 0, card.Width, card.Height), 12)); }
                catch { }
            };
            Controls.Add(card);

            Lst = new ListBox();
            Lst.BorderStyle = BorderStyle.None;
            Lst.BackColor = UI.Card;
            Lst.ForeColor = UI.Text;
            Lst.Font = new Font("Microsoft YaHei UI", 9.5f);
            Lst.ItemHeight = 28;
            Lst.IntegralHeight = false;
            Lst.DrawMode = DrawMode.OwnerDrawFixed;
            Lst.SetBounds(8, 6, 384, 186);
            Lst.DrawItem += ListDraw;
            Lst.DoubleClick += delegate { if (EditSel != null) EditSel(this, EventArgs.Empty); };
            Lst.SelectedIndexChanged += delegate { SyncWidthBox(); };
            card.Controls.Add(Lst);

            Nob b1 = new Nob();
            b1.Text = "新建便签（可写可画）";
            b1.Fill = UI.Blue;
            b1.FillHot = Color.FromArgb(20, 135, 255);
            b1.FillDown = Color.FromArgb(0, 98, 214);
            b1.Edge = Color.FromArgb(0, 0, 0, 0);
            b1.ForeColor = Color.White;
            b1.SetBounds(14, 276, 194, 36);
            b1.Click += delegate { if (AddNote != null) AddNote(this, EventArgs.Empty); };
            Controls.Add(b1);

            Nob b2 = new Nob();
            b2.Text = "钉图片";
            b2.SetBounds(214, 276, 194, 36);
            b2.Click += delegate { if (AddImage != null) AddImage(this, EventArgs.Empty); };
            Controls.Add(b2);

            Nob b3 = new Nob();
            b3.Text = "钉 Word / Excel / PDF";
            b3.SetBounds(14, 320, 400, 34);
            b3.Click += delegate { if (AddDoc != null) AddDoc(this, EventArgs.Empty); };
            Controls.Add(b3);

            Nob b4 = new Nob();
            b4.Text = "编辑选中";
            b4.SetBounds(14, 364, 126, 32);
            b4.Click += delegate { if (EditSel != null) EditSel(this, EventArgs.Empty); };
            Controls.Add(b4);

            Nob b5 = new Nob();
            b5.Text = "移动 / 锁定";
            b5.SetBounds(146, 364, 126, 32);
            b5.Click += delegate { if (LockSel != null) LockSel(this, EventArgs.Empty); };
            Controls.Add(b5);

            Nob b6 = new Nob();
            b6.Text = "删除";
            b6.ForeColor = UI.Red;
            b6.SetBounds(278, 364, 136, 32);
            b6.Click += delegate { if (DelSel != null) DelSel(this, EventArgs.Empty); };
            Controls.Add(b6);

            Label lw = new Label();
            lw.Text = "宽度";
            lw.ForeColor = UI.Dim;
            lw.SetBounds(14, 412, 40, 20);
            Controls.Add(lw);

            TxtW = new TextBox();
            TxtW.BorderStyle = BorderStyle.None;      // 去掉系统那圈黑边，外面套一个圆角白托
            TxtW.BackColor = Color.White;
            TxtW.ForeColor = UI.Text;
            TxtW.Font = new Font("Microsoft YaHei UI", 9.5f);
            TxtW.SetBounds(7, 5, 50, 18);
            Field fldW = new Field();
            fldW.SetBounds(52, 406, 64, 26);
            fldW.Controls.Add(TxtW);
            Controls.Add(fldW);

            Nob b7 = new Nob();
            b7.Text = "应用";
            b7.SetBounds(124, 404, 92, 28);
            b7.Click += delegate { if (WidthChanged != null) WidthChanged(this, EventArgs.Empty); };
            Controls.Add(b7);

            Nob b8 = new Nob();
            b8.Text = "检查更新";
            b8.SetBounds(222, 404, 96, 28);
            b8.Click += delegate { if (CheckUpdate != null) CheckUpdate(this, EventArgs.Empty); };
            Controls.Add(b8);

            Nob b9 = new Nob();
            b9.Text = "退出程序";
            b9.SetBounds(326, 404, 88, 28);
            b9.Click += delegate { if (ExitApp != null) ExitApp(this, EventArgs.Empty); };
            Controls.Add(b9);

            CbTrans = new Chk();                     // 自绘圆角复选框，替掉系统那个黑方框
            CbTrans.Text = "透明底（透出壁纸）";
            CbTrans.ForeColor = UI.Text;
            CbTrans.BackColor = Color.Transparent;
            CbTrans.SetBounds(14, 445, 172, 26);
            CbTrans.CheckedChanged += delegate { if (!syncing && NoteStyleChanged != null) NoteStyleChanged(this, EventArgs.Empty); };
            Controls.Add(CbTrans);

            CbColor = new ComboBox();
            CbColor.DropDownStyle = ComboBoxStyle.DropDownList;
            CbColor.FlatStyle = FlatStyle.Flat;
            CbColor.BackColor = UI.Card;
            CbColor.Items.AddRange(TextStyle.Names);
            CbColor.SetBounds(186, 444, 126, 26);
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
            CbColor.Visible = false;                 // 真正的下拉框藏起来，只留数据，界面用自绘按钮代替
            PickColor = MakePick(CbColor, 186, 444, 126, 26);
            CbColor.SelectedIndexChanged += delegate { RefreshPicks(); };

            Label lf = new Label();
            lf.Text = "字体";
            lf.ForeColor = UI.Dim;
            lf.SetBounds(14, 481, 34, 20);
            Controls.Add(lf);

            CbFont = new ComboBox();
            CbFont.DropDownStyle = ComboBoxStyle.DropDownList;
            CbFont.FlatStyle = FlatStyle.Flat;
            CbFont.BackColor = UI.Card;
            CbFont.Items.AddRange(TextStyle.FontNames());
            CbFont.SetBounds(50, 478, 132, 26);
            CbFont.SelectedIndexChanged += delegate { if (!syncing && NoteStyleChanged != null) NoteStyleChanged(this, EventArgs.Empty); };
            Controls.Add(CbFont);
            CbFont.Visible = false;
            PickFont = MakePick(CbFont, 50, 478, 132, 26);
            CbFont.SelectedIndexChanged += delegate { RefreshPicks(); };

            BtnBg = new Nob();
            BtnBg.Text = "底色";
            BtnBg.SetBounds(190, 478, 58, 26);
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

            BtnBgReset = new Nob();
            BtnBgReset.Text = "默认底";
            BtnBgReset.SetBounds(252, 478, 66, 26);
            BtnBgReset.Click += delegate
            {
                bgColor = 0;
                UpdateBgBtn();
                if (NoteStyleChanged != null) NoteStyleChanged(this, EventArgs.Empty);
            };
            Controls.Add(BtnBgReset);

            PickColor.Text = CbColor.Text;
            PickFont.Text = (CbFont.SelectedItem as string) ?? "";

            Label tip = new Label();
            tip.Text = "关闭或最小化只收进右下角托盘，双击托盘图标恢复。\r\n绿色圆点切换面板置顶；检查更新会比对 GitHub 上的最新版本。";
            tip.ForeColor = UI.Dim;
            tip.Font = new Font("Microsoft YaHei UI", 8f);
            tip.SetBounds(14, 510, 404, 44);
            Controls.Add(tip);

            tray = new NotifyIcon();
            tray.Icon = SystemIcons.Application;
            tray.Text = "桌面钉板";
            tray.Visible = true;
            trayMenu = MakeMenu();
            trayMenu.Items.Add("显示面板", null, delegate { ShowFromTray(); });
            trayMenu.Items.Add("检查更新", null, delegate { if (CheckUpdate != null) CheckUpdate(this, EventArgs.Empty); });
            trayMenu.Items.Add("退出程序", null, delegate
            {
                reallyExit = true;
                try { tray.Visible = false; } catch { }
                if (ExitApp != null) ExitApp(this, EventArgs.Empty);
            });
            tray.ContextMenuStrip = trayMenu;
            tray.DoubleClick += delegate { ShowFromTray(); };
        }

        void ListDraw(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool sel = (e.State & DrawItemState.Selected) != 0;
            Rectangle r = new Rectangle(e.Bounds.X + 4, e.Bounds.Y + 2, e.Bounds.Width - 8, e.Bounds.Height - 4);
            if (sel)
            {
                using (GraphicsPath p = UI.Round(r, 8))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(232, 241, 255)))
                    g.FillPath(b, p);
            }
            string txt = "";
            if (e.Index < Lst.Items.Count) txt = Lst.Items[e.Index].ToString();
            Color tc = sel ? Color.FromArgb(0, 90, 200) : UI.Text;
            TextRenderer.DrawText(g, txt, Lst.Font, new Rectangle(r.X + 10, r.Y, r.Width - 20, r.Height),
                tc, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        void DragWindow(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            Native.ReleaseCapture();
            Native.SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x00020000;   // CS_DROPSHADOW，无边框窗口给一点系统投影
                return cp;
            }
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

        public void HideToTrayPublic()
        {
            HideToTray();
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
            Nob nb = BtnBg as Nob;
            if (nb != null)
            {
                nb.Fill = c;
                nb.FillHot = ControlPaint.Light(c, 0.12f);
                nb.FillDown = ControlPaint.Dark(c, 0.10f);
                nb.Edge = Wall.Lum(c) < 200 ? Color.FromArgb(0, 0, 0, 0) : UI.Line;
                nb.ForeColor = Wall.Lum(c) < 128 ? Color.White : UI.Text;
                nb.Invalidate();
            }
            else
            {
                BtnBg.BackColor = c;
                BtnBg.ForeColor = Wall.Lum(c) < 128 ? Color.White : Color.Black;
            }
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
            RefreshPicks();
        }

        /// <summary>把隐藏的下拉框包成一个自绘圆角按钮，点开是菜单，避免系统下拉框那圈黑边。</summary>
        Nob MakePick(ComboBox cb, int x, int y, int w, int h)
        {
            Nob b = new Nob();
            b.SelectStyle = true;
            b.Radius = 8;
            b.Font = new Font("Microsoft YaHei UI", 9f);
            b.SetBounds(x, y, w, h);
            b.Click += delegate
            {
                if (!b.Enabled) return;
                ContextMenuStrip m = MakeMenu();
                for (int i = 0; i < cb.Items.Count; i++)
                {
                    int idx = i;
                    ToolStripMenuItem mi = new ToolStripMenuItem(cb.Items[i].ToString());
                    mi.Checked = (cb.SelectedIndex == idx);
                    mi.Click += delegate { cb.SelectedIndex = idx; };
                    m.Items.Add(mi);
                }
                m.Show(b, new Point(0, b.Height - 4));
            };
            Controls.Add(b);
            return b;
        }

        /// <summary>做一个苹果风格的弹出菜单：白底圆角、无边框图片栏、悬停蓝底白字。</summary>
        ContextMenuStrip MakeMenu()
        {
            return Pick.Menu();          // 和便签编辑器共用同一套苹果风菜单
        }

        void RefreshPicks()
        {
            if (PickColor == null || PickFont == null) return;
            PickColor.Text = CbColor.SelectedIndex >= 0 ? CbColor.Text : "字色";
            PickColor.Enabled = CbColor.Enabled;
            PickFont.Text = (CbFont.SelectedItem as string) ?? "";
            PickFont.Enabled = CbFont.Enabled;
        }

        /// <summary>标题下面那行小字临时变提示，几秒后自动恢复。不弹窗、不响、不挡操作。</summary>
        public void Toast(string msg, int ms)
        {
            if (sub == null) return;
            if (string.IsNullOrEmpty(subDefault)) subDefault = sub.Text;
            sub.Text = msg;
            sub.ForeColor = Color.FromArgb(0, 110, 230);
            if (toast == null)
            {
                toast = new System.Windows.Forms.Timer();
                toast.Interval = ms > 0 ? ms : 3500;
                toast.Tick += delegate
                {
                    toast.Stop();
                    sub.Text = subDefault;
                    sub.ForeColor = UI.Dim;
                };
            }
            toast.Stop();
            toast.Interval = ms > 0 ? ms : 3500;
            toast.Start();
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

        // 拖四边四角改尺寸：0=没在拖；1左 2右 3上 4下 5左上 6右上 7左下 8右下
        Item rsItem;
        int rsEdge;
        Rectangle rsRect;
        Point rsDown;
        const int EdgeGrab = 6;     // 边：命中宽度 6px
        const int CornerGrab = 12;  // 角：比边宽一点，好抓
        System.Windows.Forms.Timer rsTimer;   // 拖拽中轮询光标（有些环境下钩子收不到 mousemove）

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
            Panel.CheckUpdate += delegate { CheckUpdate(false); };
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

            // 启动后静默查一次更新，有新版本才打扰
            Thread th = new Thread(delegate()
            {
                try { Thread.Sleep(4000); } catch { }
                try { Panel.BeginInvoke((MethodInvoker)delegate { CheckUpdate(true); }); } catch { }
            });
            th.IsBackground = true;
            th.Start();
        }

        /// <summary>检查更新。silent=true 表示启动自动检查，没新版本就不打扰。</summary>
        void CheckUpdate(bool silent)
        {
            Thread th = new Thread(delegate()
            {
                string err = "";
                bool ok = Updater.Check(out err);
                if (!ok)
                {
                    if (!silent)
                        Panel.BeginInvoke((MethodInvoker)delegate
                        {
                            MessageBox.Show(Panel, "检查更新失败：\r\n" + err, "桌面钉板",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        });
                    return;
                }

                bool newer = Updater.IsNewer(Updater.LatestTag, Updater.Ver);
                if (!newer)
                {
                    if (!silent)
                    {
                        string msg;
                        if (Updater.NoRelease)
                            msg = "GitHub 上还没有发布版本。\r\n先在仓库 Releases 里发一个 v" + Updater.Ver + "（附上 " + Updater.AssetName + "），自动升级才有东西可拉。";
                        else if (Updater.NoAsset)
                            msg = "最新版本是 " + Updater.LatestTag + "，但这个 Release 里没有 " + Updater.AssetName + " 附件，升不了。";
                        else
                            msg = "已经是最新版本 v" + Updater.Ver;
                        Panel.BeginInvoke((MethodInvoker)delegate
                        {
                            MessageBox.Show(Panel, msg, "桌面钉板",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                        });
                    }
                    return;
                }

                string tag = Updater.LatestTag;
                string url = Updater.LatestExeUrl;
                string note = Updater.LatestNotes == null ? "" : Updater.LatestNotes.Trim();
                if (note.Length > 300) note = note.Substring(0, 300) + "…";
                Panel.BeginInvoke((MethodInvoker)delegate
                {
                    string body = "发现新版本 " + tag + "，当前 v" + Updater.Ver + "。\r\n现在下载并更新？程序会自动重启。";
                    if (note.Length > 0) body += "\r\n\r\n更新说明：\r\n" + note;
                    DialogResult dr = MessageBox.Show(Panel, body,
                        "桌面钉板", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (dr != DialogResult.Yes)
                    {
                        try { Process.Start(Updater.ReleasesUrl); } catch { }
                        return;
                    }
                    if (string.IsNullOrEmpty(url) || !url.ToLower().EndsWith(".exe"))
                    {
                        MessageBox.Show(Panel, "这个版本没有附带 exe 文件，已打开发布页。", "桌面钉板",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        try { Process.Start(Updater.ReleasesUrl); } catch { }
                        return;
                    }

                    Panel.HideToTrayPublic();
                    Updater.WriteLog("==== 界面内升级开始 当前 v" + Updater.Ver + "，目标 " + tag + " ====");
                    Thread dl = new Thread(delegate()
                    {
                        string dest = Updater.TempExe;
                        bool got = Updater.Download(url, dest);
                        Panel.BeginInvoke((MethodInvoker)delegate
                        {
                            if (!got)
                            {
                                Updater.WriteLog("界面内升级：下载失败");
                                DialogResult go = MessageBox.Show(Panel,
                                    "下载失败：4 条通道都没成功。\r\n\r\n详细日志：\r\n" + Updater.LogPath
                                    + "\r\n\r\n现在打开发布页手动下载？",
                                    "桌面钉板", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                                if (go == DialogResult.Yes) { try { Process.Start(Updater.ReleasesUrl); } catch { } }
                                Panel.ShowFromTray();
                                return;
                            }
                            string e2 = "";
                            if (Updater.InstallAndRestart(dest, out e2))
                            {
                                Updater.WriteLog("界面内升级：已替换并启动 " + tag);
                                ExitApp();
                            }
                            else
                            {
                                MessageBox.Show(Panel, "更新失败：" + e2, "桌面钉板",
                                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                                Panel.ShowFromTray();
                            }
                        });
                    });
                    dl.IsBackground = true;
                    dl.Start();
                });
            });
            th.IsBackground = true;
            th.Start();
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
            if (it == null) { if (Panel != null) Panel.Toast("先在列表里选一项", 2500); return; }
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
                        it.Height = 0;   // 改完内容就让高度重新贴合文字，不再留一大块空白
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
                if (!File.Exists(target)) { if (Panel != null) Panel.Toast("原文件已移动或删除", 3000); return; }
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(target) { UseShellExecute = true });
            }
            catch (Exception ex) { if (Panel != null) Panel.Toast("打不开：" + ex.Message, 4000); }
        }

        void ToggleLockSelected()
        {
            Item it = SelItem;
            if (it == null) { if (Panel != null) Panel.Toast("先在列表里选一项", 2500); return; }
            if (it.Locked)
            {
                Unpin(it);
                if (Panel != null) Panel.Toast("已解锁：现在能拖动它，也能拖四条边、四个角改大小", 4000);
            }
            else
            {
                it.X = it.Win.Left;
                it.Y = it.Win.Top;
                Pin(it);
                if (Panel != null) Panel.Toast("已锁定：位置和大小都固定住了", 3000);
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
            if (!Ask.Confirm("删除这条钉窗？", "删除后，便签里的文字和手写就一起没了。")) return;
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
                if (nCode >= 0)
                {
                    int msg = wParam.ToInt32();
                    Native.MSLLHOOKSTRUCT info =
                        (Native.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.MSLLHOOKSTRUCT));
                    int x = info.pt.X, y = info.pt.Y;

                    // 拖边/拖角改尺寸：命中就开始。这里不吞消息，否则系统不会更新按键状态，
                    // 后续就判断不出用户什么时候松手（点击落在钉窗自己身上，不会误选桌面图标）。
                    if (msg == Native.WM_LBUTTONDOWN)
                    {
                        BeginResize(x, y);
                    }
                    else if (msg == Native.WM_MOUSEMOVE)
                    {
                        if (rsItem == null) ShowEdgeCursor(x, y);
                    }
                    else if (msg == Native.WM_LBUTTONUP)
                    {
                        if (rsItem != null)
                        {
                            EndResize();
                            lastTick = 0;   // 缩放结束时别被误判成双击
                            return (IntPtr)1;
                        }
                        int now = Environment.TickCount;
                        bool dbl = lastTick != 0
                                   && (now - lastTick) <= (int)Native.GetDoubleClickTime()
                                   && Math.Abs(x - lastX) <= 5
                                   && Math.Abs(y - lastY) <= 5;
                        if (dbl)
                        {
                            lastTick = 0;
                            int px = x, py = y;
                            try { Panel.BeginInvoke((MethodInvoker)delegate { HitTest(px, py); }); }
                            catch { }
                        }
                        else
                        {
                            lastTick = now;
                            lastX = x;
                            lastY = y;
                        }
                    }
                }
            }
                    catch { }
            return Native.CallNextHookEx(hook, nCode, wParam, lParam);
        }

        /// <summary>钉窗在屏幕上的真实矩形。钉住时窗口是桌面层的子窗口，Left/Top 是客户区坐标，不能用。</summary>
        Rectangle ScreenRect(Item it)
        {
            if (it == null || it.Win == null) return Rectangle.Empty;
            if (!it.Locked) return it.Win.Bounds;
            int w = it.Rendered != null ? it.Rendered.Width : it.Width;
            int h = it.Rendered != null ? it.Rendered.Height : 100;
            return new Rectangle(it.X, it.Y, Math.Max(1, w), Math.Max(1, h));
        }

        int EdgeAt(Rectangle r, int x, int y)
        {
            if (r.IsEmpty || !r.Contains(x, y)) return 0;
            bool L = x <= r.Left + CornerGrab;
            bool R = x >= r.Right - 1 - CornerGrab;
            bool T = y <= r.Top + CornerGrab;
            bool B = y >= r.Bottom - 1 - CornerGrab;
            if (L && T) return 5;
            if (R && T) return 6;
            if (L && B) return 7;
            if (R && B) return 8;
            if (x <= r.Left + EdgeGrab) return 1;
            if (x >= r.Right - 1 - EdgeGrab) return 2;
            if (y <= r.Top + EdgeGrab) return 3;
            if (y >= r.Bottom - 1 - EdgeGrab) return 4;
            return 0;
        }

        Item EdgeItem(int x, int y, out int edge)
        {
            edge = 0;
            for (int i = Items.Count - 1; i >= 0; i--)   // 后加的在上层，先判
            {
                Item it = Items[i];
                if (it.Locked) continue;                 // 锁定=固定住，不给拖边角；解锁后才允许改大小
                int e = EdgeAt(ScreenRect(it), x, y);
                if (e != 0) { edge = e; return it; }
            }
            return null;
        }

        static Cursor EdgeCursor(int e)
        {
            switch (e)
            {
                case 1: case 2: return Cursors.SizeWE;
                case 3: case 4: return Cursors.SizeNS;
                case 5: case 8: return Cursors.SizeNWSE;
                case 6: case 7: return Cursors.SizeNESW;
                default: return Cursors.Default;
            }
        }

        bool BeginResize(int x, int y)
        {
            if (Panel != null && Panel.Visible && Panel.Bounds.Contains(x, y)) return false;
            int e;
            Item it = EdgeItem(x, y, out e);
            if (it == null) return false;
            rsItem = it;
            rsEdge = e;
            rsRect = ScreenRect(it);
            rsDown = new Point(x, y);
            PinForm pf = it.Win as PinForm;
            if (pf != null) pf.NoDrag = true;      // 这一按是改大小，别让窗口自己跟着挪
            try { Native.SetCursor(EdgeCursor(e).Handle); } catch { }
            StartRsTimer();
            return true;
        }

        /// <summary>拖拽期间靠定时器轮询光标位置和鼠标状态：低层钩子在本机收不到 mousemove，不能依赖它。</summary>
        void StartRsTimer()
        {
            if (rsTimer == null)
            {
                rsTimer = new System.Windows.Forms.Timer();
                rsTimer.Interval = 20;
                rsTimer.Tick += delegate
                {
                    try
                    {
                        if (rsItem == null) { rsTimer.Stop(); return; }
                        bool down = (Native.GetAsyncKeyState(0x01) & 0x8000) != 0;
                        if (!down) { rsTimer.Stop(); EndResize(); return; }
                        DoResize();
                    }
                    catch { }
                };
            }
            rsTimer.Start();
        }

        bool ShowEdgeCursor(int x, int y)
        {
            if (Panel != null && Panel.Visible && Panel.Bounds.Contains(x, y)) return false;
            int e;
            if (EdgeItem(x, y, out e) == null) return false;
            try { Native.SetCursor(EdgeCursor(e).Handle); } catch { }
            return true;
        }

        void DoResize()
        {
            if (rsItem == null) return;
            Point now = Cursor.Position;
            int dx = now.X - rsDown.X;
            int dy = now.Y - rsDown.Y;
            int l = rsRect.Left, t = rsRect.Top, r = rsRect.Right, b = rsRect.Bottom;
            bool L = rsEdge == 1 || rsEdge == 5 || rsEdge == 7;
            bool R = rsEdge == 2 || rsEdge == 6 || rsEdge == 8;
            bool T = rsEdge == 3 || rsEdge == 5 || rsEdge == 6;
            bool B = rsEdge == 4 || rsEdge == 7 || rsEdge == 8;
            if (L) l += dx;
            if (R) r += dx;
            if (T) t += dy;
            if (B) b += dy;

            int minW = rsItem.Type == "note" ? 120 : 80;
            int minH = rsItem.Type == "note" ? 72 : 60;
            if (r - l < minW) { if (L) l = r - minW; else r = l + minW; }
            if (b - t < minH) { if (T) t = b - minH; else b = t + minH; }

            int w = r - l, h = b - t;

            // 图片和文档卡片保持原比例，拉变形了难看；便签自由缩放，高度固定后超出的字裁掉
            if (rsItem.Type != "note" && rsRect.Width > 20 && rsRect.Height > 20)
            {
                double k = rsRect.Height / (double)rsRect.Width;
                if (rsEdge == 3 || rsEdge == 4) w = (int)Math.Round(h / k);
                else h = (int)Math.Round(w * k);
                w = Math.Max(minW, w);
                h = Math.Max(minH, h);
                if (L) l = rsRect.Right - w; else r = l + w;
                if (T) t = rsRect.Bottom - h; else b = t + h;
            }
            ApplySize(rsItem, l, t, r - l, b - t);
        }

        void ApplySize(Item it, int x, int y, int w, int h)
        {
            if (it == null || it.Win == null) return;
            it.X = x; it.Y = y; it.Width = Math.Max(40, w);
            it.Height = it.Type == "note" ? Math.Max(40, h) : 0;
            Bitmap bmp;
            try { bmp = Draw.Render(it); }
            catch { return; }
            if (bmp == null) return;
            try { ((PinForm)it.Win).SetBitmap(bmp); } catch { return; }
            PlaceWindow(it);
        }

        /// <summary>按记录的位置摆放窗口：钉住的是桌面层子窗口，要换算成宿主客户区坐标。</summary>
        void PlaceWindow(Item it)
        {
            if (it == null || it.Win == null) return;
            if (!it.Locked)
            {
                it.Win.Bounds = new Rectangle(it.X, it.Y, it.Win.Width, it.Win.Height);
                return;
            }
            IntPtr host = DesktopHost();
            if (host == IntPtr.Zero) return;
            Native.POINT pt = new Native.POINT();
            pt.X = it.X; pt.Y = it.Y;
            Native.ScreenToClient(host, ref pt);
            Native.SetWindowPos(it.Win.Handle, IntPtr.Zero, pt.X, pt.Y, it.Win.Width, it.Win.Height,
                Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
        }

        void EndResize()
        {
            Item it = rsItem;
            rsItem = null;
            rsEdge = 0;
            if (rsTimer != null) rsTimer.Stop();
            if (it == null) return;
            PinForm pf = it.Win as PinForm;
            if (pf != null) pf.NoDrag = false;
            it.Save();
            try { Panel.Refill(); } catch { }
        }

        void HitTest(int x, int y)
        {
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                Item it = Items[i];
                if (it.Win == null) continue;
                Rectangle r = ScreenRect(it);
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

            // 无界面升级：桌面钉板.exe --update
            // 供脚本/另一台电脑直接拉新版，不弹窗、不开面板，过程写日志到 %TEMP%\pindesk_update\update.log
            if (args.Length > 0 && (args[0] == "--update" || args[0] == "/update")) { Updater.RunHeadless(); return; }

            // 单实例锁。两种情形要区分：
            //   1) 升级刚换完文件、由旧进程拉起的新进程：旧进程正在退出，必须等它放锁（--resume，等 10 秒）；
            //   2) 用户手滑又点了一次：等 3 秒还没锁就认为老实例还活着，发个唤醒事件自己退掉。
            // 不这么写的话，升级时新进程会比旧进程先跑到锁这里，直接被当成"重复实例"退掉——表现就是
            //「更新完程序消失了」。
            bool resume = args.Length > 0 && args[0] == "--resume";
            int waitMs = resume ? 10000 : 3000;
            bool created;
            Mutex mtx = new Mutex(true, "Local\\PinDeskMutex_9a2f", out created);
            for (int waited = 0; !created && waited < waitMs; waited += 200)
            {
                Thread.Sleep(200);
                try { mtx.Dispose(); } catch { }
                mtx = new Mutex(true, "Local\\PinDeskMutex_9a2f", out created);
            }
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

            if (resume) Updater.WriteLog("升级后新进程已接管（等锁成功）");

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
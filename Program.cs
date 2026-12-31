using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Net;

using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System.Web.Script.Serialization;

namespace UPTECH
{
    internal static class Program
    {
        private const string AppName = "UPTECH";
        private const string HostName = "uptech.local";

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr LoadLibrary(string lpFileName);

        internal static void EnableModernTls()
        {
            try
            {
                // Enable TLS 1.2/1.1/1.0 for GitHub downloads on older .NET runtimes
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072 | (SecurityProtocolType)768 | (SecurityProtocolType)192;
            }
            catch { }
        }

        [STAThread]
        private static void Main()
        {
            Program.EnableModernTls();
            AppDomain.CurrentDomain.AssemblyResolve += OnResolve;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                LogError(ex.ToString());
                MessageBox.Show("تعذّر تشغيل البرنامج:\r\n" + ex.Message,
                    "UPTECH", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        internal static void LogError(string text)
        {
            try
            {
                string path = Path.Combine(Path.GetTempPath(), "uptech-error.txt");
                File.WriteAllText(path, text, System.Text.Encoding.UTF8);
            }
            catch { }
        }

        private static Assembly OnResolve(object sender, ResolveEventArgs args)
        {
            string name = new AssemblyName(args.Name).Name;
            string res = name == "Microsoft.Web.WebView2.WinForms" ? "winforms.dll"
                       : name == "Microsoft.Web.WebView2.Core" ? "core.dll" : null;
            if (res == null) return null;
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(res))
            {
                if (s == null) return null;
                using (MemoryStream ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return Assembly.Load(ms.ToArray());
                }
            }
        }

        private static string BaseDir()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName);
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static void ExtractResource(string name, string target)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (s == null) throw new Exception("المورد مفقود: " + name);
                byte[] data = new byte[s.Length];
                int read = 0;
                while (read < data.Length)
                {
                    int n = s.Read(data, read, data.Length - read);
                    if (n == 0) break;
                    read += n;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.WriteAllBytes(target, data);
            }
        }

        private static void PrepareLoader()
        {
            string file = Environment.Is64BitProcess ? "loader64.dll" : "loader86.dll";
            string path = Path.Combine(BaseDir(), "loader", "WebView2Loader.dll");
            ExtractResource(file, path);
            if (LoadLibrary(path) == IntPtr.Zero)
                throw new Exception("تعذّر تحميل مكوّن WebView2 (" + Marshal.GetLastWin32Error() + ")");
        }

        private sealed class MainForm : Form
        {
            private readonly WebView2 _view;
            private readonly string _appDir;
            private readonly string _userData;

            public MainForm()
            {
                string baseDir = BaseDir();
                _appDir = Path.Combine(baseDir, "app");
                _userData = Path.Combine(baseDir, "userdata");
                Directory.CreateDirectory(_appDir);
                Directory.CreateDirectory(_userData);
                ExtractResource("uptech.html", Path.Combine(_appDir, "index.html"));
                ExtractResource("styles.css", Path.Combine(_appDir, "styles.css"));
                Directory.CreateDirectory(Path.Combine(_appDir, "assets"));
                ExtractResource("uptech-logo.svg", Path.Combine(_appDir, "assets", "uptech-logo.svg"));
                ExtractResource("app.js", Path.Combine(_appDir, "app.js"));
                PrepareLoader();

                Text = "UPTECH — إدارة السوبيرات";
                RightToLeft = RightToLeft.Yes;
                StartPosition = FormStartPosition.CenterScreen;
                MinimumSize = new Size(900, 600);
                Size = new Size(1280, 860);
                WindowState = FormWindowState.Maximized;
                BackColor = Color.FromArgb(238, 244, 242);

                _view = new WebView2
                {
                    Dock = DockStyle.Fill,
                    DefaultBackgroundColor = Color.FromArgb(238, 244, 242)
                };
                Controls.Add(_view);

                Shown += OnShown;
                _view.CoreWebView2InitializationCompleted += OnInitialized;
            }

            private async void OnShown(object sender, EventArgs e)
            {
                try
                {
                    string bundledRuntime = Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory, "runtime");
                    if (!File.Exists(Path.Combine(bundledRuntime, "msedgewebview2.exe")))
                        bundledRuntime = null;
                    CoreWebView2Environment env =
                        await CoreWebView2Environment.CreateAsync(bundledRuntime, _userData, null);
                    await _view.EnsureCoreWebView2Async(env);
                }
                catch (Exception ex)
                {
                    LogError(ex.ToString());
                    MessageBox.Show("تعذّر تهيئة محرّك العرض (WebView2):\r\n" + ex.Message +
                        "\r\n\r\nتأكد من تثبيت Microsoft Edge WebView2 Runtime.",
                        "UPTECH", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    Close();
                }
            }

            private void OnInitialized(object sender, CoreWebView2InitializationCompletedEventArgs e)
            {
                if (!e.IsSuccess)
                {
                    LogError(e.InitializationException == null ? "init failed" : e.InitializationException.ToString());
                    MessageBox.Show("تعذّر تهيئة العرض: " + (e.InitializationException == null ? "" : e.InitializationException.Message),
                        "UPTECH", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                try
                {
                    CoreWebView2 core = _view.CoreWebView2;
                    core.AddHostObjectToScript("host", new AbdoHost());
                    core.SetVirtualHostNameToFolderMapping(HostName, _appDir,
                        CoreWebView2HostResourceAccessKind.Allow);
                    core.NewWindowRequested += (s, a) =>
                    {
                        a.Handled = true;
                        try
                        {
                            Process.Start(new ProcessStartInfo(a.Uri) { UseShellExecute = true });
                        }
                        catch { }
                    };
                    core.Navigate("https://" + HostName + "/index.html");
                }
                catch (Exception ex)
                {
                    LogError(ex.ToString());
                    MessageBox.Show("تعذّر تجهيز التطبيق:\r\n" + ex.Message,
                        "UPTECH", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }

            protected override void OnFormClosing(FormClosingEventArgs e)
            {
                base.OnFormClosing(e);
                if (_view != null && _view.CoreWebView2 != null)
                    _view.Dispose();
            }
        }
    }

    [ComVisible(true)]
    [InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
        public interface IAbdoHost
        {
            string ImportWord();
            string GetLatestRelease();
            string DownloadAndRunUpdate(string url);
        }

        [ComVisible(true)]
        [ClassInterface(ClassInterfaceType.None)]
        public sealed class AbdoHost : IAbdoHost
        {
            public string GetLatestRelease()
            {
                Program.EnableModernTls();
                try
                {
                    using (var client = new System.Net.WebClient())
                    {
                        client.Encoding = Encoding.UTF8;
                        client.Headers[System.Net.HttpRequestHeader.UserAgent] = "UPTECH-Updater";
                        client.Headers[System.Net.HttpRequestHeader.Accept] = "application/vnd.github+json";
                        return client.DownloadString("https://api.github.com/repos/abdelnoraissani/UPTECH/releases/latest");
                    }
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException("تعذر الاتصال بخادم التحديثات. تأكد من اتصال الإنترنت ثم أعد المحاولة. (" + ex.Message + ")");
                }
            }

            public string DownloadAndRunUpdate(string url)
            {
                const string prefix = "https://github.com/abdelnoraissani/UPTECH/releases/download/";
                if (String.IsNullOrWhiteSpace(url) || !url.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("رابط التحديث غير موثوق.");
                string updatePath = Path.Combine(Path.GetTempPath(), "UPTECH-Setup-latest.exe");
                new System.Threading.Thread(() =>
                {
                    try
                    {
                        Program.EnableModernTls();
                        using (var client = new System.Net.WebClient())
                        {
                            client.Headers[System.Net.HttpRequestHeader.UserAgent] = "UPTECH-Updater";
                            client.DownloadFile(url, updatePath);
                        }
                        if (!File.Exists(updatePath) || new FileInfo(updatePath).Length < 1000000)
                            throw new InvalidOperationException("ملف التحديث غير مكتمل.");
                        Process.Start(new ProcessStartInfo(updatePath) { UseShellExecute = true });
                        System.Threading.Thread.Sleep(1200);
                        Environment.Exit(0);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("تعذر تنزيل التحديث:\r\n" + ex.Message + "\r\nتأكد من اتصال الإنترنت.",
                            "UPTECH", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }) { IsBackground = true }.Start();
                return "started";
            }

            public string ImportWord()
            {
                using (OpenFileDialog dlg = new OpenFileDialog())
                {
                    dlg.Title = "اختر ملفات Word لإضافتها كطلبات جديدة";
                    dlg.Filter = "ملفات Word والنصوص (*.docx;*.doc;*.rtf;*.txt)|*.docx;*.doc;*.rtf;*.txt|كل الملفات (*.*)|*.*";
                    dlg.Multiselect = true;
                    dlg.RestoreDirectory = true;
                    if (dlg.ShowDialog() != DialogResult.OK) return "[]";

                    List<Dictionary<string, string>> result = new List<Dictionary<string, string>>();
                    foreach (string path in dlg.FileNames)
                    {
                        Dictionary<string, string> item;
                        try { item = ParseFile(path); }
                        catch (Exception ex)
                        {
                            string fallback = Path.GetFileNameWithoutExtension(path);
                            item = new Dictionary<string, string> {
                                { "n", fallback }, { "to", "...................." },
                                { "s", fallback },
                                { "b", "تعذّرت قراءة الملف: " + ex.Message },
                                { "a", "" }
                            };
                        }
                        result.Add(item);
                    }
                    return new JavaScriptSerializer().Serialize(result);
                }
            }

            private static Dictionary<string, string> ParseFile(string path)
            {
                string ext = Path.GetExtension(path).ToLowerInvariant();
                string raw;
                if (ext == ".docx") raw = ReadDocx(path);
                else if (ext == ".doc") raw = ReadDocLegacy(path);
                else if (ext == ".rtf")
                {
                    using (RichTextBox box = new RichTextBox())
                    {
                        box.Rtf = File.ReadAllText(path);
                        raw = box.Text;
                    }
                }
                else raw = File.ReadAllText(path, Encoding.UTF8);

                raw = (raw ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Replace('\v', '\n');
                raw = new string(raw.Where(c => c == '\n' || c == '\t' || c >= 32).ToArray());
                List<string> lines = raw.Split('\n')
                    .Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
                string fileName = Path.GetFileNameWithoutExtension(path).Trim();

                bool firstIsHeader = lines.Count > 0 &&
                    (lines[0].StartsWith("الاسم") || lines[0].StartsWith("إلى ") ||
                     lines[0].StartsWith("الى ") || lines[0].StartsWith("الموضوع") ||
                     lines[0].StartsWith("تاريخ"));
                string name = !firstIsHeader && lines.Count > 0 && lines[0].Length <= 70
                    ? lines[0] : fileName;
                string to = "....................";
                string subject = name;
                int subjIdx = -1, toIdx = -1, attIdx = -1;
                List<string> attachments = new List<string>();

                for (int i = 0; i < lines.Count; i++)
                {
                    string l = lines[i];
                    if (attIdx < 0 && (l.StartsWith("المرفقات") || l.StartsWith("المرفقة")))
                    {
                        attIdx = i;
                        continue;
                    }
                    if (attIdx >= 0)
                    {
                        if ((l.StartsWith("-") || l.StartsWith("•") || l.StartsWith("ـ") || l.StartsWith("*")) &&
                            !l.StartsWith("إمضاء"))
                            attachments.Add(l.TrimStart('-', '•', 'ـ', '*', ' ').Trim());
                        continue;
                    }
                    if (subjIdx < 0 && l.StartsWith("الموضوع"))
                    {
                        int colon = l.IndexOf(':');
                        subject = colon >= 0 ? l.Substring(colon + 1).Trim() : l.Replace("الموضوع", "").Trim();
                        subjIdx = i;
                        continue;
                    }
                    if (toIdx < 0 && (l.StartsWith("إلى ") || l.StartsWith("الى ") || l.StartsWith("السيد") || l.StartsWith("السادة")))
                    {
                        to = l.Replace("إلى السيد(ة):", "").Replace("إلى السيد(ة)", "")
                              .Replace("إلى ", "").Replace("الى ", "").Trim();
                        if (to.Length == 0) to = "....................";
                        toIdx = i;
                    }
                }

                List<string> body = new List<string>();
                for (int i = 0; i < lines.Count; i++)
                {
                    if (i == subjIdx || i == toIdx) continue;
                    if (attIdx >= 0 && i >= attIdx) continue;
                    if (i == 0 && lines[0] == name) continue;
                    string l = lines[i];
                    if (l.StartsWith("سيدي") || l.StartsWith("السادة") || l.StartsWith("السيد المحترم") ||
                        l.Contains("وفي انتظار ردكم") || l.Contains("فائق عبارات الاحترام") ||
                        l.Contains("تقبلوا مني") || l.StartsWith("إمضاء") || l.StartsWith("الاسم واللقب:") ||
                        l.StartsWith("تاريخ ومكان الميلاد:") || l.StartsWith("العنوان:") ||
                        l.StartsWith("الهاتف:") || l.StartsWith("البلدية"))
                        continue;
                    body.Add(l);
                }
                if (body.Count == 0) body = lines;

                return new Dictionary<string, string> {
                    { "n", name }, { "to", to }, { "s", subject },
                    { "b", string.Join("\n", body.ToArray()) },
                    { "a", string.Join("\n", attachments.ToArray()) }
                };
            }

            private static string ReadDocx(string path)
            {
                using (ZipArchive zip = ZipFile.OpenRead(path))
                {
                    ZipArchiveEntry entry = zip.GetEntry("word/document.xml");
                    if (entry == null) throw new Exception("ملف Word غير صالح أو فارغ");
                    XDocument doc = XDocument.Load(entry.Open());
                    XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
                    StringBuilder sb = new StringBuilder();
                    foreach (XElement p in doc.Descendants(w + "p"))
                    {
                        foreach (XElement node in p.Descendants())
                        {
                            if (node.Name == w + "t") sb.Append(node.Value);
                            else if (node.Name == w + "tab") sb.Append('\t');
                            else if (node.Name == w + "br" || node.Name == w + "cr") sb.Append('\n');
                        }
                        sb.Append('\n');
                    }
                    return sb.ToString();
                }
            }

            private static string ReadDocLegacy(string path)
            {
                Type t = Type.GetTypeFromProgID("Word.Application");
                if (t == null) throw new Exception("صيغة .doc القديمة تحتاج Microsoft Word؛ احفظ الملف بصيغة .docx");
                object word = null, doc = null;
                try
                {
                    word = Activator.CreateInstance(t);
                    dynamic app = word;
                    app.Visible = false;
                    doc = app.Documents.Open(path, false, true);
                    dynamic d = doc;
                    return (string)d.Content.Text;
                }
                finally
                {
                    if (doc != null)
                    {
                        try { ((dynamic)doc).Close(false); } catch { }
                        Marshal.ReleaseComObject(doc);
                    }
                    if (word != null)
                    {
                        try { ((dynamic)word).Quit(); } catch { }
                        Marshal.ReleaseComObject(word);
                    }
                }
            }
        }
}


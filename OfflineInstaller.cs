using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Diagnostics;
using System.Windows.Forms;

internal static class OfflineInstaller
{
    [STAThread]
    private static void Main()
    {
        try
        {
            string target = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "UPTECH");
            string temp = Path.Combine(Path.GetTempPath(), "UPTECH-Install-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            string zip = Path.Combine(temp, "package.zip");
            using (Stream input = Assembly.GetExecutingAssembly().GetManifestResourceStream("package.zip"))
            using (FileStream output = File.Create(zip))
                input.CopyTo(output);
            string extracted = Path.Combine(temp, "files");
            ZipFile.ExtractToDirectory(zip, extracted);
            string source = Path.Combine(extracted, "UPTECH-Offline-Setup");
            if (!File.Exists(Path.Combine(source, "UPTECH.exe")))
                throw new Exception("ملفات التثبيت غير مكتملة.");
            if (Directory.Exists(target))
                Directory.Delete(target, true);
            CopyDirectory(source, target);
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string link = Path.Combine(desktop, "UPTECH.lnk");
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            dynamic shell = Activator.CreateInstance(shellType);
            dynamic shortcut = shell.CreateShortcut(link);
            shortcut.TargetPath = Path.Combine(target, "UPTECH.exe");
            shortcut.WorkingDirectory = target;
            shortcut.IconLocation = Path.Combine(target, "UPTECH.exe");
            shortcut.Description = "UPTECH — إدارة السوبيرات";
            shortcut.Save();
            try { Directory.Delete(temp, true); } catch { }
            MessageBox.Show("تم تثبيت UPTECH بنجاح.\r\nستجد الاختصار على سطح المكتب.",
                "UPTECH", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Process.Start(Path.Combine(target, "UPTECH.exe"));
        }
        catch (Exception ex)
        {
            MessageBox.Show("فشل التثبيت:\r\n" + ex.Message,
                "UPTECH", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void CopyDirectory(string source, string target)
    {
        Directory.CreateDirectory(target);
        foreach (string file in Directory.GetFiles(source))
            File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
        foreach (string dir in Directory.GetDirectories(source))
            CopyDirectory(dir, Path.Combine(target, Path.GetFileName(dir)));
    }
}

using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

namespace ImmoCal
{
    static class Program
    {
        public const string Start = "https://immocal.org/";
        public static readonly string Ordner = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ImmoCal");

        /// <summary>Nachricht an ein schon laufendes ImmoCal: Fenster nach vorn holen.</summary>
        public static readonly int NachVorn = RegisterWindowMessage("org.immocal.app.NachVorn");

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string name);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)] static extern void SetCurrentProcessExplicitAppUserModelID(string id);

        [STAThread]
        static void Main()
        {
            using (var einmal = new Mutex(true, "org.immocal.app", out bool erstes))
            {
                if (!erstes)
                {
                    AllowSetForegroundWindow(-1);
                    PostMessage((IntPtr)0xffff, NachVorn, IntPtr.Zero, IntPtr.Zero);
                    return;
                }
                SetCurrentProcessExplicitAppUserModelID("org.immocal.app");
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                if (!LaufzeitBereit()) return;
                Application.Run(new Hauptfenster());
            }
        }

        public static Icon Symbol()
        {
            using (var s = typeof(Program).Assembly.GetManifestResourceStream("immocal.ico")) return new Icon(s);
        }

        /// <summary>Öffnet eine Adresse im Standardbrowser bzw. Mail- oder Telefonprogramm.</summary>
        public static void Extern(string adresse)
        {
            if (!Adressen.DarfNachDraussen(adresse)) return;
            try { Process.Start(new ProcessStartInfo(adresse) { UseShellExecute = true })?.Dispose(); }
            catch (System.ComponentModel.Win32Exception)
            {
                MessageBox.Show("Dafür ist auf diesem Computer kein Programm eingerichtet:\n" + adresse, "ImmoCal",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        // WebView2 gehört zu Windows 11 und fast jedem Windows 10. Fehlt es, holen wir es von Microsoft.
        static bool LaufzeitBereit()
        {
            if (LaufzeitDa()) return true;
            if (MessageBox.Show("ImmoCal braucht die kostenlose Microsoft-Komponente „WebView2“. Sie fehlt auf diesem Computer.\n\nJetzt von Microsoft laden und installieren?",
                    "ImmoCal einrichten", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return false;
            using (var w = new Form
            {
                Text = "ImmoCal einrichten", Icon = Symbol(), ClientSize = new Size(420, 90), ControlBox = false,
                FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterScreen
            })
            {
                w.Controls.Add(new ProgressBar { Style = ProgressBarStyle.Marquee, Bounds = new Rectangle(20, 50, 380, 18) });
                w.Controls.Add(new Label { Text = "WebView2 wird installiert. Das dauert etwa eine Minute …", AutoSize = true, Location = new Point(17, 18) });
                w.Shown += async (s, e) =>
                {
                    try { await LaufzeitHolen(); }
                    catch (Exception x) { MessageBox.Show(w, "Das hat nicht geklappt: " + x.Message, "ImmoCal", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                    w.Close();
                };
                w.ShowDialog();
            }
            if (LaufzeitDa()) return true;
            MessageBox.Show("WebView2 konnte nicht installiert werden. Bitte starten Sie ImmoCal später noch einmal oder nutzen Sie immocal.org im Browser.",
                "ImmoCal", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        static bool LaufzeitDa()
        {
            try { return !string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString()); }
            catch (WebView2RuntimeNotFoundException) { return false; }
        }

        static async Task LaufzeitHolen()
        {
            var ziel = Path.Combine(Path.GetTempPath(), "ImmoCal-WebView2-" + Guid.NewGuid().ToString("N") + ".exe");
            try
            {
                // Offizielle, gleichbleibende Microsoft-Adresse des WebView2-Installers
                using (var http = new HttpClient())
                    File.WriteAllBytes(ziel, await http.GetByteArrayAsync("https://go.microsoft.com/fwlink/p/?LinkId=2124703"));
                using (var p = Process.Start(new ProcessStartInfo(ziel, "/silent /install") { UseShellExecute = false }))
                    await Task.Run(() => p.WaitForExit());
            }
            finally { File.Delete(ziel); }
        }
    }
}

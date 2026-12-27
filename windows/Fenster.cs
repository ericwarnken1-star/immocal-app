using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace ImmoCal
{
    /// <summary>Ein Fenster mit einer Webseite darin. Grundlage für Haupt- und Nebenfenster.</summary>
    class Webfenster : Form
    {
        // Lässt die Webseite wissen, dass sie als installiertes Programm läuft (blendet „App installieren“ aus).
        // Push-Nachrichten kann WebView2 nicht, deshalb soll die Seite sie hier auch nicht anbieten.
        const string Vorspann = @"if (location.hostname === 'immocal.org' || location.hostname.endsWith('.immocal.org')) {
            Object.defineProperty(navigator, 'standalone', { value: true });
            delete window.PushManager;
        }";
        static readonly Color Dunkel = Color.FromArgb(0x0a, 0x25, 0x40);

        protected readonly WebView2 Web = new WebView2 { Dock = DockStyle.Fill };
        readonly Panel leiste = new Panel { Dock = DockStyle.Top, Visible = false, BackColor = Dunkel };
        readonly Label wo = new Label { Dock = DockStyle.Fill, ForeColor = Color.White, TextAlign = ContentAlignment.MiddleLeft };
        bool darfSchliessen, fragtGerade;

        public Webfenster()
        {
            Text = "ImmoCal";
            Icon = Program.Symbol();
            BackColor = Dunkel;
            Font = new Font("Segoe UI", 10f);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96, 96);
            Web.DefaultBackgroundColor = Dunkel;
            var zurueck = new Button
            {
                Text = "←  Zurück zu ImmoCal", Dock = DockStyle.Left, Width = 190, FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White, BackColor = Color.FromArgb(0xc9, 0x2f, 0x5e)
            };
            zurueck.FlatAppearance.BorderSize = 0;
            zurueck.Click += (s, e) => ZurueckZuImmoCal();
            wo.Padding = new Padding(12, 0, 0, 0);
            leiste.Height = 38;
            leiste.Controls.Add(wo);
            leiste.Controls.Add(zurueck);
            Controls.Add(Web);
            Controls.Add(leiste);
        }

        protected virtual void ZurueckZuImmoCal() => Close();

        /// <summary>Nebenfenster zeigen nur Eigenes. Steuert die Seite dort später Fremdes an, übernimmt der Browser.</summary>
        protected virtual bool GehoertNachDraussen(string adresse) =>
            Adressen.Fremd(adresse) != null && !Adressen.FensterImProgramm(adresse);
        protected virtual void NachDraussenGeschickt() { darfSchliessen = true; Close(); }

        protected virtual void Geladen(CoreWebView2NavigationCompletedEventArgs e) { }

        public async Task Vorbereiten(CoreWebView2Environment umgebung)
        {
            await Web.EnsureCoreWebView2Async(umgebung);
            var c = Web.CoreWebView2;
            c.Settings.IsStatusBarEnabled = false;
            c.Settings.IsPasswordAutosaveEnabled = true;
            c.Settings.IsGeneralAutofillEnabled = true;
            c.Settings.UserAgent += " ImmoCalWindows/" + Application.ProductVersion;
            await c.AddScriptToExecuteOnDocumentCreatedAsync(Vorspann);

            c.DocumentTitleChanged += (s, e) => TitelSetzen();
            c.SourceChanged += (s, e) => TitelSetzen();
            c.WindowCloseRequested += (s, e) => { darfSchliessen = true; Close(); };
            c.NavigationStarting += (s, e) =>
            {
                if (!GehoertNachDraussen(e.Uri)) return;
                e.Cancel = true;
                var ziel = e.Uri;
                BeginInvoke((Action)(() => { Program.Extern(ziel); NachDraussenGeschickt(); }));
            };
            c.NewWindowRequested += (s, e) => NeuesFenster(umgebung, e);
            c.LaunchingExternalUriScheme += (s, e) => { e.Cancel = true; var ziel = e.Uri; BeginInvoke((Action)(() => Program.Extern(ziel))); };
            c.ProcessFailed += (s, e) =>
            {
                if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited) c.Reload();
                else if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited)
                {
                    MessageBox.Show(this, "ImmoCal wurde unerwartet unterbrochen. Bitte starten Sie das Programm neu.", "ImmoCal", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    darfSchliessen = true;
                    Application.Exit();
                }
            };
            c.NavigationCompleted += (s, e) =>
            {
                // Dunkel nur bis zum ersten Bild (kein weißes Aufblitzen), danach weiß wie im Browser
                Web.DefaultBackgroundColor = Color.White;
                Geladen(e);
            };
        }

        void TitelSetzen()
        {
            var c = Web.CoreWebView2;
            var fremd = Adressen.Fremd(c.Source);
            if (fremd != null && fremd.EndsWith(".supabase.co")) fremd = null; // eigene Dokumentenablage
            leiste.Visible = fremd != null;
            wo.Text = fremd == null ? "" : "Sie sind gerade auf: " + fremd;
            var t = c.DocumentTitle;
            Text = string.IsNullOrWhiteSpace(t) || t.StartsWith("about:") || t.Contains("supabase.co/") || t.StartsWith("blob:") ? "ImmoCal"
                 : t.Contains("ImmoCal") ? t : t + " · ImmoCal";
        }

        async void NeuesFenster(CoreWebView2Environment umgebung, CoreWebView2NewWindowRequestedEventArgs e)
        {
            if (!Adressen.FensterImProgramm(e.Uri))
            {
                e.Handled = true;
                if (e.IsUserInitiated) Program.Extern(e.Uri);
                return;
            }
            var warten = e.GetDeferral();
            try
            {
                var f = new Webfenster { StartPosition = FormStartPosition.Manual };
                f.Web.DefaultBackgroundColor = Color.White; // Dokumente und Druckansichten haben keinen eigenen Hintergrund
                f.Bounds = Einpassen(new Rectangle(Left + LogicalToDeviceUnits(36), Top + LogicalToDeviceUnits(36),
                    LogicalToDeviceUnits(1000), LogicalToDeviceUnits(800)));
                f.Show();
                await f.Vorbereiten(umgebung);
                e.NewWindow = f.Web.CoreWebView2;
            }
            catch (Exception x) when (x is InvalidOperationException || x is System.Runtime.InteropServices.COMException)
            {
                // Hauptfenster wurde währenddessen geschlossen – dann braucht es auch kein neues Fenster mehr.
            }
            finally
            {
                e.Handled = true;
                warten.Complete();
            }
        }

        protected static Rectangle Einpassen(Rectangle r)
        {
            var platz = Screen.FromRectangle(r).WorkingArea;
            r.Width = Math.Min(r.Width, platz.Width);
            r.Height = Math.Min(r.Height, platz.Height);
            r.X = Math.Max(platz.Left, Math.Min(r.X, platz.Right - r.Width));
            r.Y = Math.Max(platz.Top, Math.Min(r.Y, platz.Bottom - r.Height));
            return r;
        }

        // Vor dem Schließen die Seite fragen, ob noch Arbeit läuft (sie meldet das über „beforeunload“).
        protected override async void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            // Windows fährt herunter oder das Programm beendet sich selbst: nicht aufhalten
            var vonHand = e.CloseReason == CloseReason.UserClosing || e.CloseReason == CloseReason.TaskManagerClosing;
            if (e.Cancel || darfSchliessen || Web.CoreWebView2 == null || !vonHand) return;
            e.Cancel = true;
            if (fragtGerade) return;
            fragtGerade = true;
            try
            {
                if (await ArbeitLaeuft() && MessageBox.Show(this, "In ImmoCal ist noch etwas offen: Entweder wird gerade gearbeitet, oder ein Formular ist noch nicht gespeichert.\n\nTrotzdem schließen?",
                        "ImmoCal schließen", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                darfSchliessen = true;
                if (!IsDisposed) Close();
            }
            finally { fragtGerade = false; }
        }

        async Task<bool> ArbeitLaeuft()
        {
            try
            {
                var frage = Web.CoreWebView2.ExecuteScriptAsync("(()=>{const e=new Event('beforeunload',{cancelable:true});dispatchEvent(e);return e.defaultPrevented})()");
                // Antwortet die Seite nicht, soll sie das Schließen auch nicht verhindern.
                return await Task.WhenAny(frage, Task.Delay(3000)) == frage && await frage == "true";
            }
            catch (Exception x) when (x is InvalidOperationException || x is System.Runtime.InteropServices.COMException) { return false; }
        }
    }

    class Hauptfenster : Webfenster
    {
        static readonly string Merkzettel = Path.Combine(Program.Ordner, "fenster.txt");
        string letzte = Program.Start;
        double zoom = 1;

        public Hauptfenster()
        {
            MinimumSize = new Size(420, 480);
            StartPosition = FormStartPosition.Manual;
            var platz = Screen.PrimaryScreen.WorkingArea;
            var g = new Size(LogicalToDeviceUnits(1320), LogicalToDeviceUnits(880));
            Bounds = Einpassen(new Rectangle(platz.Left + (platz.Width - g.Width) / 2, platz.Top + (platz.Height - g.Height) / 2, g.Width, g.Height));
            Laden();
        }

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);
            try
            {
                var optionen = new CoreWebView2EnvironmentOptions { Language = "de" };
#if PRUEFBAU
                optionen.AdditionalBrowserArguments = "--remote-debugging-port=9333"; // nur für test/test.mjs
#endif
                var umgebung = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Program.Ordner, "WebView2"), optionen);
                await Vorbereiten(umgebung);
                Web.ZoomFactor = zoom;
                Web.CoreWebView2.WebMessageReceived += (s, a) =>
                {
                    // Nur die eingebaute „Keine Verbindung“-Seite darf neu laden lassen.
                    if (Adressen.Fremd(a.Source) == null && !Adressen.Eigene(a.Source) && a.TryGetWebMessageAsString() == "neu-laden")
                        Web.CoreWebView2.Navigate(letzte);
                };
                Web.CoreWebView2.NavigationStarting += (s, a) => { if (Adressen.Eigene(a.Uri)) letzte = a.Uri; };
                Web.CoreWebView2.Navigate(Program.Start);
            }
            catch (Exception x)
            {
                if (IsDisposed) return;
                MessageBox.Show(this, "ImmoCal konnte nicht gestartet werden:\n" + x.Message, "ImmoCal", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Application.Exit();
            }
        }

        protected override void ZurueckZuImmoCal() => Web.CoreWebView2.Navigate(Program.Start);

        // Zahlung und Bankanmeldung laufen im Hauptfenster und kommen von selbst zurück
        protected override bool GehoertNachDraussen(string adresse) => Adressen.WhatsApp(adresse);
        protected override void NachDraussenGeschickt() { }

        protected override void Geladen(CoreWebView2NavigationCompletedEventArgs e)
        {
            if (e.IsSuccess || e.HttpStatusCode != 0) return;
            switch (e.WebErrorStatus)
            {
                case CoreWebView2WebErrorStatus.Disconnected:
                case CoreWebView2WebErrorStatus.HostNameNotResolved:
                case CoreWebView2WebErrorStatus.CannotConnect:
                case CoreWebView2WebErrorStatus.ConnectionAborted:
                case CoreWebView2WebErrorStatus.ConnectionReset:
                case CoreWebView2WebErrorStatus.ServerUnreachable:
                case CoreWebView2WebErrorStatus.Timeout:
                    using (var r = new StreamReader(typeof(Program).Assembly.GetManifestResourceStream("offline.html")))
                        Web.CoreWebView2.NavigateToString(r.ReadToEnd());
                    break;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Program.NachVorn)
            {
                if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
                Activate();
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            Merken();
            base.OnFormClosing(e);
        }

        void Laden()
        {
            try
            {
                var t = File.ReadAllText(Merkzettel).Split(';');
                int Z(int i) => int.Parse(t[i], CultureInfo.InvariantCulture);
                var r = new Rectangle(Z(0), Z(1), Z(2), Z(3));
                if (r.Width >= 420 && r.Height >= 480) Bounds = Einpassen(r);
                if (t[4] == "max") WindowState = FormWindowState.Maximized;
                zoom = Math.Max(0.5, Math.Min(3, double.Parse(t[5], CultureInfo.InvariantCulture)));
            }
            catch (Exception x) when (x is IOException || x is FormatException || x is IndexOutOfRangeException || x is OverflowException || x is UnauthorizedAccessException) { }
        }

        void Merken()
        {
            try
            {
                Directory.CreateDirectory(Program.Ordner);
                var r = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
                var z = Web.CoreWebView2 == null ? zoom : Web.ZoomFactor;
                File.WriteAllText(Merkzettel, string.Format(CultureInfo.InvariantCulture, "{0};{1};{2};{3};{4};{5}",
                    r.X, r.Y, r.Width, r.Height, WindowState == FormWindowState.Maximized ? "max" : "normal", z));
            }
            catch (Exception x) when (x is IOException || x is UnauthorizedAccessException) { }
        }
    }
}

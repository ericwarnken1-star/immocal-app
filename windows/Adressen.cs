using System;

namespace ImmoCal
{
    /// <summary>Entscheidet, was im Programm bleibt und was der Standardbrowser öffnet.</summary>
    static class Adressen
    {
        public static bool Eigene(string adresse) =>
            Uri.TryCreate(adresse, UriKind.Absolute, out var u) && u.Scheme == "https" &&
            (u.Host == "immocal.org" || u.Host.EndsWith(".immocal.org"));

        /// <summary>Neue Fenster: eigene Seiten, Dokumente und noch leere Fenster bleiben im Programm.</summary>
        public static bool FensterImProgramm(string adresse)
        {
            if (string.IsNullOrEmpty(adresse) || adresse.StartsWith("about:blank") || adresse.StartsWith("blob:https://immocal.org/")) return true;
            return Eigene(adresse) ||
                   Uri.TryCreate(adresse, UriKind.Absolute, out var u) && u.Scheme == "https" && u.Host.EndsWith(".supabase.co");
        }

        /// <summary>Nur harmlose Adressarten an Windows weitergeben, nie file: oder fremde Programme.</summary>
        public static bool DarfNachDraussen(string adresse) =>
            Uri.TryCreate(adresse, UriKind.Absolute, out var u) &&
            (u.Scheme == "https" || u.Scheme == "http" || u.Scheme == "mailto" || u.Scheme == "tel" || u.Scheme == "sms" || u.Scheme == "whatsapp");

        /// <summary>WhatsApp gehört immer in den Browser bzw. die WhatsApp-App, dort ist man angemeldet.</summary>
        public static bool WhatsApp(string adresse) =>
            Uri.TryCreate(adresse, UriKind.Absolute, out var u) && (u.Host == "wa.me" || u.Host == "whatsapp.com" || u.Host.EndsWith(".whatsapp.com"));

        /// <summary>Rechnername einer fremden Webseite, sonst null.</summary>
        public static string Fremd(string adresse) =>
            Uri.TryCreate(adresse, UriKind.Absolute, out var u) && (u.Scheme == "https" || u.Scheme == "http") && !Eigene(adresse) ? u.Host : null;
    }
}

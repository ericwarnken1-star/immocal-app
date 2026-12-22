import SwiftUI
import WebKit
import Capacitor

public struct CapacitorView: UIViewControllerRepresentable {
    public func makeUIViewController(context: Context) -> CAPBridgeViewController {
        ImmoBridgeViewController()
    }

    public func updateUIViewController(_ vc: CAPBridgeViewController, context: Context) {}
}

/// In der iPhone-App werden keine Preise, Tarife oder Kaufknöpfe gezeigt
/// (App-Store-Regel 3.1.1). Abos werden nur auf immocal.org im Browser abgeschlossen.
class ImmoBridgeViewController: CAPBridgeViewController {
    override func capacitorDidLoad() {
        let js = """
        (function(){
          document.documentElement.classList.add('immo-ios-app');
          var css='a[href*="tarife"],a[href*="kuendigen"],a[href*="checkout.stripe"],a[href*="buy.stripe"],a[href*="installieren"],#instBtn,#lnd-vgl,[data-kauf],.kauf,.abo-kaufen{display:none!important}';
          function addCss(){if(document.getElementById('immo-ios-css'))return;var s=document.createElement('style');s.id='immo-ios-css';s.textContent=css;(document.head||document.documentElement).appendChild(s);}
          addCss();document.addEventListener('DOMContentLoaded',addCss);
          if(/\\/(tarife|kuendigen)(\\.html)?$/.test(location.pathname)){
            document.addEventListener('DOMContentLoaded',function(){
              document.body.innerHTML='<div style="font-family:system-ui;padding:40px 24px;text-align:center;color:#0a2540"><h2>Ihr Abo</h2><p>Ihr Abo verwalten Sie in Ihrem Kundenkonto auf der ImmoCal-Webseite.</p><p><a href="./" style="display:inline-block;margin-top:12px;padding:12px 20px;border-radius:10px;background:#0a2540;color:#fff;text-decoration:none">Zurück zur App</a></p></div>';
            });
          }
        })();
        """
        let script = WKUserScript(source: js, injectionTime: .atDocumentStart, forMainFrameOnly: true)
        webView?.configuration.userContentController.addUserScript(script)
    }
}

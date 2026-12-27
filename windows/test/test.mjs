// Prüft das installierte Programm auf echtem Windows: node test.mjs <ImmoCal-Setup.exe> <Prüfbau.exe> <Bilderordner>
// Der Prüfbau ist dasselbe Programm mit offenem Testanschluss. Ausgeliefert wird er nicht.
import { chromium } from 'playwright-core';
import { execFileSync, spawn } from 'node:child_process';
import { copyFileSync, existsSync, mkdirSync, readFileSync, writeFileSync, appendFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { setTimeout as warte } from 'node:timers/promises';

const setup = resolve(process.argv[2]), pruefbau = resolve(process.argv[3]), bilder = resolve(process.argv[4]);
mkdirSync(bilder, { recursive: true });
const L = process.env.LOCALAPPDATA, exe = join(L, 'Programs', 'ImmoCal', 'ImmoCal.exe');
const HOSTS = 'C:\\Windows\\System32\\drivers\\etc\\hosts';
let fehler = 0;
const ok = (name, gut, info = '') => { console.log(`${gut ? 'OK    ' : 'FEHLER'} ${name}${gut ? '' : '  ' + info}`); if (!gut) fehler++; };
const ps = c => execFileSync('powershell', ['-NoProfile', '-Command', c], { encoding: 'utf8' }).trim();
const bild = n => { try { console.log(execFileSync('powershell', ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', 'bild.ps1', join(bilder, n)], { cwd: import.meta.dirname, encoding: 'utf8' }).trim()); } catch (e) { console.log('Bild fehlt:', e.message); } };
const laeuft = () => Number(ps('@(Get-Process ImmoCal -ErrorAction SilentlyContinue).Count'));
const bis = async (f, ms = 20000) => { const t = Date.now(); let r; while (Date.now() - t < ms) { r = await f(); if (r) return r; await warte(250); } return r; };
const schliessen = () => ps('(Get-Process ImmoCal -ErrorAction SilentlyContinue | ForEach-Object { $_.CloseMainWindow() }) | Out-Null');

const normalStarten = () => spawn(exe, { detached: true, stdio: 'ignore' }).unref();

async function starten() {
  normalStarten();
  const da = await bis(() => fetch('http://127.0.0.1:9333/json/version').then(r => r.ok, () => false), 30000);
  if (!da) { console.log(ps('Get-CimInstance Win32_Process | Where-Object Name -match "ImmoCal|webview2" | Select-Object -First 4 -ExpandProperty CommandLine')); bild('start-fehlgeschlagen'); throw new Error('Programm antwortet nicht'); }
  const b = await chromium.connectOverCDP('http://127.0.0.1:9333');
  const ctx = b.contexts()[0];
  return { b, ctx, seite: await bis(() => ctx.pages()[0]) };
}

// Installieren
execFileSync(setup, ['/S']);
ok('Installiert ohne Administrator im Benutzerordner', existsSync(exe));
ok('Startmenü-Eintrag', existsSync(join(process.env.APPDATA, 'Microsoft/Windows/Start Menu/Programs/ImmoCal.lnk')));
const REG = 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\ImmoCal';
ok('Steht unter „Installierte Apps“', ps(`(Get-ItemProperty '${REG}').DisplayName`) === 'ImmoCal');

// Das ausgelieferte Programm selbst: starten, ansehen, schließen
normalStarten(); await warte(12000);
bild('1-ausgeliefert');
ok('Ausgeliefertes Programm läuft', laeuft() === 1);
schliessen();
ok('Ausgeliefertes Programm schließt sauber', await bis(() => laeuft() === 0, 10000));
execFileSync('cmd', ['/c', 'rmdir', '/s', '/q', join(L, 'ImmoCal')]);
copyFileSync(pruefbau, exe);

// Ohne Internet beim allerersten Start
const hosts = readFileSync(HOSTS, 'utf8');
writeFileSync(HOSTS, hosts + '\r\n127.0.0.1 immocal.org\r\n'); ps('ipconfig /flushdns');
let { b, ctx, seite } = await starten();
ok('Ohne Verbindung erscheint die Hinweisseite', await bis(async () => /nicht erreichbar/.test(await seite.textContent('h1').catch(() => ''))));
bild('1b-ohne-internet');
writeFileSync(HOSTS, hosts); ps('ipconfig /flushdns');
await warte(1500);
await bis(async () => { await seite.click('#neu', { timeout: 1000 }).catch(() => {}); await warte(1500); return seite.url() === 'https://immocal.org/'; }, 60000);
ok('„Erneut versuchen“ lädt ImmoCal', seite.url() === 'https://immocal.org/', seite.url());
await seite.waitForLoadState('load'); await warte(4000);
bild('2-start');
ok('Titel kommt von ImmoCal', /ImmoCal/.test(await seite.title()));
ok('Webseite erkennt das installierte Programm', await seite.evaluate(() => window.immoInstall?.standalone === true));
ok('Push wird nicht fälschlich angeboten', await seite.evaluate(() => !('PushManager' in window)));
ok('Kennung im Browsernamen', /ImmoCalWindows\/1\.0/.test(await seite.evaluate(() => navigator.userAgent)));
ok('Deutsche Sprache', /^de/.test(await seite.evaluate(() => navigator.language)));

// Neue Fenster (echter Klick, wie im Programm)
const klick = async js => { await seite.evaluate(js => { document.getElementById('tst')?.remove(); const k = document.createElement('button'); k.id = 'tst'; k.style.cssText = 'position:fixed;inset:0;z-index:2147483647'; k.onclick = () => { k.remove(); (0, eval)(js); }; (document.querySelector('dialog[open]') || document.body).append(k); }, js); await seite.click('#tst'); };
const neues = async js => { const alt = new Set(ctx.pages()); await klick(js); return bis(() => ctx.pages().find(p => !alt.has(p)), 10000); };
let p = await neues(`{const w=window.open('','_blank');w.document.write('<title>Druck</title><p id=x>Kündigung</p>');w.document.close();window.__w=w}`);
ok('Leeres Fenster lässt sich füllen (Drucken)', p && await bis(async () => (await p.textContent('#x').catch(() => '')) === 'Kündigung'));
bild('3-zweites-fenster');
await seite.evaluate(() => window.__w.close());
ok('Seite kann ihr Fenster wieder schließen', await bis(() => ctx.pages().length === 1));
p = await neues(`{const w=window.open('','_blank');setTimeout(()=>{w.location.href=URL.createObjectURL(new Blob(['Dokument'],{type:'text/plain'}))},300);window.__w=w}`);
ok('Dokument öffnet im eigenen Fenster', p && await bis(() => p.url().startsWith('blob:https://immocal.org/')), p?.url());
await seite.evaluate(() => window.__w.close()); await bis(() => ctx.pages().length === 1);
p = await neues(`window.open('hilfe.html','_blank')`);
ok('Hilfe öffnet im Programm', p && await bis(() => /immocal\.org\/hilfe/.test(p.url())), p?.url());
await p?.evaluate(() => window.close()).catch(() => {}); await bis(() => ctx.pages().length === 1);
const browserVorher = Number(ps('@(Get-Process msedge,chrome,firefox -ErrorAction SilentlyContinue).Count'));
p = await neues(`window.open('https://example.com/','_blank')`);
ok('Fremde Seite öffnet nicht im Programm', !p, p?.url());
ok('Fremde Seite öffnet im Standardbrowser', await bis(() => Number(ps('@(Get-Process msedge,chrome,firefox -ErrorAction SilentlyContinue).Count')) > browserVorher));

// Download
const [dl] = await Promise.all([seite.waitForEvent('download', { timeout: 15000 }).catch(() => null), klick(`{const a=document.createElement('a');a.href=URL.createObjectURL(new Blob(['a;b'],{type:'text/csv'}));a.download='immocal-test.csv';document.body.append(a);a.click()}`)]);
ok('Dateien lassen sich herunterladen', dl?.suggestedFilename() === 'immocal-test.csv');

// Fremde Seite im Hauptfenster: Zurück-Leiste
await seite.goto('https://example.com/'); await warte(1500); bild('4-fremde-seite');
await seite.goto('https://immocal.org/'); await warte(2500);

// Nur ein Programm gleichzeitig
normalStarten(); await warte(4000);
ok('Zweiter Start öffnet kein zweites Programm', laeuft() === 1, String(laeuft()));

// Schließen: warnt bei laufender Arbeit, sonst sofort
await klick(`addEventListener('beforeunload',window.__h=e=>{e.preventDefault();e.returnValue='x'})`);
let gefragt = 0; seite.on('dialog', async d => { gefragt++; await d.dismiss(); });
schliessen(); await warte(2500);
ok('Warnt, wenn noch etwas läuft, und bleibt offen', gefragt === 1 && laeuft() === 1, `${gefragt}/${laeuft()}`);
await seite.evaluate(() => removeEventListener('beforeunload', window.__h)).catch(e => ok('Seite nach „Bleiben“ noch da', false, e.message));
await b.close().catch(() => {});
schliessen();
ok('Schließt sauber', await bis(() => laeuft() === 0, 15000));
ok('Fenstergröße gemerkt', existsSync(join(L, 'ImmoCal', 'fenster.txt')));

// Aktualisieren, während ImmoCal läuft
({ b, ctx, seite } = await starten()); await warte(3000); await b.close().catch(() => {});
let code = 0; try { execFileSync(setup, ['/S'], { timeout: 60000 }); } catch (e) { code = e.status ?? -1; }
ok('Update bei laufendem Programm', code === 0 && existsSync(exe) && laeuft() === 0, `Code ${code}`);

// Entfernen (_?= wartet, bis es fertig ist)
const dir = join(L, 'Programs', 'ImmoCal');
execFileSync(join(dir, 'Deinstallieren.exe'), ['/S', `_?=${dir}`]);
ok('Entfernt sich vollständig', !existsSync(exe) && ps(`Test-Path '${REG}'`) === 'False');
ok('Anmeldung bleibt ohne Rückfrage erhalten', existsSync(join(L, 'ImmoCal', 'WebView2')));

console.log(fehler ? `${fehler} Fehler` : 'Alles in Ordnung');
if (process.env.GITHUB_STEP_SUMMARY) appendFileSync(process.env.GITHUB_STEP_SUMMARY, fehler ? `${fehler} Fehler\n` : 'Alles in Ordnung\n');
process.exit(fehler ? 1 : 0);

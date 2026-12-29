// Kurulan program: oyunu kendi penceresinde açar. "/kaldir" ile çağrılırsa oyunu kaldırır.
using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

static class Oyun {
  [STAThread]
  static int Main(string[] a) {
    Application.EnableVisualStyles();
    try { return a.Length > 0 && a[0] == "/kaldir" ? Kaldir() : Ac(); }
    catch (Exception e) { Soyle("Bir sorun oldu: " + e.Message, MessageBoxButtons.OK); return 1; }
  }

  static DialogResult Soyle(string yazi, MessageBoxButtons d) {
#if DENEME
    Console.WriteLine(yazi); return Environment.GetEnvironmentVariable("BVG_CEVAP") == "hayir" && yazi.StartsWith("İlerleme") ? DialogResult.No : DialogResult.Yes;
#else
    return MessageBox.Show(yazi, Ortak.Ad, d, d == MessageBoxButtons.OK ? MessageBoxIcon.Information : MessageBoxIcon.Question);
#endif
  }

  /** Windows'ta hazır gelen Edge, yoksa Chrome. */
  static string Tarayici() {
    foreach (string ad in new[] { "msedge.exe", "chrome.exe" })
      foreach (RegistryKey kok in new[] { Registry.CurrentUser, Registry.LocalMachine })
        using (RegistryKey k = kok.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + ad)) { string y = k == null ? null : k.GetValue(null) as string; if (y != null) { y = y.Trim('"'); if (File.Exists(y)) return y; } }
    foreach (string f in new[] { "ProgramFiles(x86)", "ProgramFiles" }) { string y = Path.Combine(Environment.GetEnvironmentVariable(f) ?? "", @"Microsoft\Edge\Application\msedge.exe"); if (File.Exists(y)) return y; }
    return null;
  }

  static int Ac() {
    string dosya = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "oyun", "index.html"), sayfa = new Uri(dosya).AbsoluteUri, t = Tarayici();
    if (!File.Exists(dosya)) { Soyle("Oyunun dosyaları eksik. Kurulumu yeniden çalıştır.", MessageBoxButtons.OK); return 1; }
    // Ayrı kayıt klasörü: tarayıcı geçmişi silinse de oyundaki ilerleme durur.
    string arg = "--app=\"" + sayfa + "\" --user-data-dir=\"" + Ortak.Veri + "\" --no-first-run --no-default-browser-check --disable-sync --window-size=1280,800";
#if DENEME
    Console.WriteLine(t); Console.WriteLine(arg); return 0;
#else
    if (t == null) Process.Start(dosya); else Process.Start(new ProcessStartInfo(t, arg) { UseShellExecute = false }); return 0;
#endif
  }

  static int Kaldir() {
    if (Soyle("Bekle ve Gör bu bilgisayardan kaldırılsın mı?", MessageBoxButtons.YesNo) != DialogResult.Yes) return 0;
    bool kayitDa = Directory.Exists(Ortak.Veri) && Soyle("İlerleme kaydın da silinsin mi? Oyunu yeniden kurmayı düşünüyorsan Hayır de.", MessageBoxButtons.YesNo) == DialogResult.Yes, kaldi = false;
    if (kayitDa) try { Directory.Delete(Ortak.Veri, true); } catch (IOException) { kaldi = true; } catch (UnauthorizedAccessException) { kaldi = true; }
    if (kaldi) { Soyle("Oyun açık görünüyor. Penceresini kapatıp yeniden dene.", MessageBoxButtons.OK); return 1; }
    // Yalnızca kurulumun koyduğu dosyalar silinir; klasörler boşsa kaldırılır.
    string liste = Path.Combine(Ortak.Hedef, "dosyalar.txt"), oyun = Path.Combine(Ortak.Hedef, "oyun");
    if (File.Exists(liste)) { foreach (string s in File.ReadAllLines(liste)) if (s.StartsWith("oyun/") && !s.Contains("..")) File.Delete(Path.Combine(Ortak.Hedef, s.Replace('/', '\\'))); File.Delete(liste); }
    if (Directory.Exists(oyun) && Directory.GetFileSystemEntries(oyun).Length == 0) Directory.Delete(oyun);
    Ortak.KisayolSil(); Ortak.KayitSil(); Soyle("Bekle ve Gör kaldırıldı.", MessageBoxButtons.OK);
    // Çalışan program kendini silemez; kapandıktan hemen sonra silinir.
    Process.Start(new ProcessStartInfo("cmd.exe", "/d /c ping -n 3 127.0.0.1 >nul & del \"" + Path.Combine(Ortak.Hedef, Ortak.Exe) + "\" & rmdir \"" + Ortak.Hedef + "\"") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetTempPath() });
    return 0;
  }
}

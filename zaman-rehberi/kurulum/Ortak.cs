// Kurulum ile oyunu açan programın ortak bilgileri: yerler, kısayollar, kayıt defteri.
using System;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

[assembly: AssemblyTitle("Bekle ve Gör")]
[assembly: AssemblyProduct("Bekle ve Gör")]
[assembly: AssemblyCompany("Zaman Rehberi")]
[assembly: AssemblyVersion("1.0.0.0")]

static class Ortak {
  public const string Ad = "Bekle ve Gör", Exe = "BekleVeGor.exe";
#if DENEME
  // Deneme sürümü hiçbir şeyi gerçek yerine yazmaz; hepsi BVG_DENEME klasörüne gider.
  static string D { get { return Environment.GetEnvironmentVariable("BVG_DENEME"); } }
  public static string Hedef { get { return Path.Combine(D, "Programs", "Bekle ve Gor"); } }
  public static string Veri { get { return Path.Combine(D, "Bekle ve Gor Kayit"); } }
  public static string Masa { get { return Path.Combine(D, "masaustu"); } }
  public static string Menu { get { return Path.Combine(D, "menu"); } }
  public const string Anahtar = @"Software\BekleVeGorDeneme";
#else
  static string Y(Environment.SpecialFolder f) { return Environment.GetFolderPath(f); }
  public static string Hedef { get { return Path.Combine(Y(Environment.SpecialFolder.LocalApplicationData), "Programs", "Bekle ve Gor"); } }
  public static string Veri { get { return Path.Combine(Y(Environment.SpecialFolder.LocalApplicationData), "Bekle ve Gor Kayit"); } }
  public static string Masa { get { return Y(Environment.SpecialFolder.DesktopDirectory); } }
  public static string Menu { get { return Y(Environment.SpecialFolder.Programs); } }
  public const string Anahtar = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\BekleVeGor";
#endif
  static string Lnk(string klasor) { return Path.Combine(klasor, Ad + ".lnk"); }

  public static void Kisayol(string klasor) {
    Directory.CreateDirectory(klasor);
    // Önce harfleri sade bir adla yazılır, sonra asıl adına taşınır: her dildeki Windows'ta çalışsın.
    string gecici = Path.Combine(klasor, "bvg-kurulum.lnk"), hedef = Path.Combine(Hedef, Exe);
    Type t = Type.GetTypeFromProgID("WScript.Shell"); object k = Activator.CreateInstance(t);
    object s = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, k, new object[] { gecici }); Type st = s.GetType();
    Action<string, string> yaz = (ad, deger) => st.InvokeMember(ad, BindingFlags.SetProperty, null, s, new object[] { deger });
    yaz("TargetPath", hedef); yaz("WorkingDirectory", Hedef); yaz("IconLocation", hedef + ",0"); yaz("Description", "60 adımlık bekleme oyunu");
    st.InvokeMember("Save", BindingFlags.InvokeMethod, null, s, null);
    if (File.Exists(Lnk(klasor))) File.Delete(Lnk(klasor)); File.Move(gecici, Lnk(klasor));
  }
  public static void KisayolSil() { foreach (string k in new[] { Masa, Menu }) if (File.Exists(Lnk(k))) File.Delete(Lnk(k)); }

  public static void Kaydet(long boyut) {
    string exe = Path.Combine(Hedef, Exe);
    using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Anahtar)) {
      k.SetValue("DisplayName", Ad); k.SetValue("DisplayVersion", "1.0"); k.SetValue("Publisher", "Zaman Rehberi"); k.SetValue("DisplayIcon", exe); k.SetValue("InstallLocation", Hedef);
      k.SetValue("UninstallString", "\"" + exe + "\" /kaldir"); k.SetValue("EstimatedSize", (int)(boyut / 1024), RegistryValueKind.DWord); k.SetValue("NoModify", 1, RegistryValueKind.DWord); k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
    }
  }
  public static void KayitSil() { Registry.CurrentUser.DeleteSubKeyTree(Anahtar, false); }
}

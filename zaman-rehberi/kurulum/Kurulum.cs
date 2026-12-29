// Kurulum penceresi. Oyunun bütün dosyaları bu programın içindedir; internetten bir şey indirmez, yönetici izni istemez.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

class Kurulum : Form {
  static readonly Color Koyu = Color.FromArgb(29, 11, 61), Sari = Color.FromArgb(244, 238, 42), Acik = Color.FromArgb(244, 238, 255);
  readonly Label baslik = new Label(), yazi = new Label(); readonly CheckBox masa = new CheckBox(); readonly Button kur = new Button(), cik = new Button(); bool kuruldu;

  Kurulum() {
    Text = "Bekle ve Gör kurulumu"; AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi; ClientSize = new Size(640, 556); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen; BackColor = Koyu; ForeColor = Acik; Font = new Font("Segoe UI", 10.5f);
    try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
    PictureBox r = new PictureBox { Image = Image.FromStream(Ac("oyun/kapak.jpg")), SizeMode = PictureBoxSizeMode.Zoom, Bounds = new Rectangle(0, 0, 640, 336), BackColor = Color.Black };
    baslik.SetBounds(32, 354, 576, 40); baslik.Font = new Font("Segoe UI", 18f, FontStyle.Bold); yazi.SetBounds(34, 398, 572, 52); masa.SetBounds(36, 454, 400, 28); masa.Text = "Masaüstüne kısayol koy"; masa.Checked = true;
    bool var = File.Exists(Path.Combine(Ortak.Hedef, Ortak.Exe)); baslik.Text = "Bekle ve Gör"; yazi.Text = var ? "Oyun bu bilgisayarda kurulu. Yeniden kurarsan dosyalar yenilenir, ilerlemen durur." : "60 adımlık bekleme oyunu bu bilgisayara kurulacak. İnternet olmadan da çalışır. İlerlemen bu bilgisayarda saklanır.";
    Dugme(kur, var ? "Yeniden kur" : "Kur", 32, Sari, Color.FromArgb(29, 11, 61)); Dugme(cik, "Vazgeç", 200, Koyu, Acik); cik.FlatAppearance.BorderSize = 1; cik.FlatAppearance.BorderColor = Color.FromArgb(140, 120, 180);
    kur.Click += (s, e) => { if (kuruldu) { Process.Start(new ProcessStartInfo(Path.Combine(Ortak.Hedef, Ortak.Exe)) { UseShellExecute = false, WorkingDirectory = Ortak.Hedef }); Close(); } else Basla(); }; cik.Click += (s, e) => Close();
    AcceptButton = kur; CancelButton = cik; Controls.AddRange(new Control[] { kur, cik, baslik, yazi, masa, r }); // ilk odak "Kur" düğmesinde
  }
  void Dugme(Button b, string y, int x, Color zemin, Color on) { b.Text = y; b.SetBounds(x, 494, 156, 42); b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0; b.BackColor = zemin; b.ForeColor = on; b.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold); b.UseVisualStyleBackColor = false; b.Cursor = Cursors.Hand; }

  static Stream Ac(string ad) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(ad); }

  void Basla() {
    kur.Enabled = cik.Enabled = masa.Enabled = false; Cursor = Cursors.WaitCursor;
    try { Kur(masa.Checked); kuruldu = true; baslik.Text = "Kuruldu"; yazi.Text = masa.Checked ? "Oyunu masaüstündeki ya da Başlat menüsündeki “Bekle ve Gör” kısayolundan açabilirsin." : "Oyunu Başlat menüsündeki “Bekle ve Gör” kısayolundan açabilirsin."; masa.Visible = false; kur.Text = "Oyunu aç"; cik.Text = "Kapat"; }
    catch (Exception e) { baslik.Text = "Kurulamadı"; yazi.Text = "Oyun açıksa kapatıp yeniden dene. " + e.Message; }
    Cursor = Cursors.Default; kur.Enabled = cik.Enabled = masa.Enabled = true; kur.Focus();
  }

  static void Kur(bool masaustu) {
    long boyut = 0; List<string> L = new List<string>();
    foreach (string ad in Assembly.GetExecutingAssembly().GetManifestResourceNames()) {
      if (ad != Ortak.Exe && !ad.StartsWith("oyun/")) continue;
      string yol = Path.Combine(Ortak.Hedef, ad.Replace('/', '\\')); Directory.CreateDirectory(Path.GetDirectoryName(yol));
      using (Stream s = Ac(ad)) using (FileStream f = File.Create(yol)) { s.CopyTo(f); boyut += s.Length; } L.Add(ad);
    }
    File.WriteAllLines(Path.Combine(Ortak.Hedef, "dosyalar.txt"), L); Ortak.Kisayol(Ortak.Menu); if (masaustu) Ortak.Kisayol(Ortak.Masa); Ortak.Kaydet(boyut);
  }

  [STAThread]
  static void Main(string[] a) {
    Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
#if DENEME
    // Pencereyi ekranın dışında çizip resmini alır, sonra "Kur" düğmesine basılmış gibi kurar.
    Kurulum p = new Kurulum { StartPosition = FormStartPosition.Manual, Location = new Point(-6000, 0), ShowInTaskbar = false }; p.Show(); Application.DoEvents(); p.Cek(a[0] + "-1.png"); p.Basla(); Application.DoEvents(); p.Cek(a[0] + "-2.png"); Console.WriteLine(p.baslik.Text + " | " + p.yazi.Text);
#else
    Application.Run(new Kurulum());
#endif
  }
#if DENEME
  void Cek(string yol) { using (Bitmap b = new Bitmap(Width, Height)) { DrawToBitmap(b, new Rectangle(0, 0, Width, Height)); b.Save(yol); } }
#endif
}

// ============================================================================
// DECKORATE · DeckorateKodGuncelleyici.cs
// Mekanik: Editör aracı: yapıştırılan ya da _Yeni klasörüne bırakılan .cs dosyalarını aynı isimli
//          eskisinin yerine koyar, eskisini yedekler.
// Neden:   Takımda kod dosyalarını hızlı ve güvenli değiştirmek için; her değişiklik DeckorateYedek
//          klasörüne yedeklenir.
// ============================================================================

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

// DECKORATE - Kod güncelleme aracı
// Bu dosya MUTLAKA "Editor" klasöründe olmalı (ör. Assets/Code/Editor/)
//
// 2 kullanım yolu:
//  1) DECKORATE -> Kod Güncelle : kodu yapıştır (ya da kopyala + "Panodan Uygula") -> eski dosya otomatik değişir
//  2) İndirdiğin .cs dosyalarını Project penceresinde "Assets/_Yeni" klasörüne sürükle -> aynı isimli eski dosyaların yerine geçer
//
// Eski haller her seferinde proje klasöründeki "DeckorateYedek" klasörüne kaydedilir (Assets'in DIŞINDA,
// yoksa Unity aynı sınıfı iki kere görüp hata verirdi).
public static class KodGuncelleyici
{
    public const string YENI_KLASOR = "Assets/_Yeni";
    const string KOD_KLASORU = "Assets/Code";
    const string EDITOR_KLASORU = "Assets/Code/Editor";

    public struct Sonuc
    {
        public string dosya;
        public string durum; // "güncellendi", "yeni", "aynı", "hata"
        public string detay;
    }

    static string yedekKlasoru; // bu oturumdaki yedek klasörü (bir güncellemede hepsi aynı yere)

    // ------------------------------------------------------------------
    // Yapıştırılan metni dosyalara ayırıp her birini yerine koyar
    // ------------------------------------------------------------------
    public static List<Sonuc> MetniUygula(string metin)
    {
        var sonuclar = new List<Sonuc>();
        if (string.IsNullOrWhiteSpace(metin)) return sonuclar;

        YeniYedekOturumu();
        foreach (var parca in Parcala(metin))
            sonuclar.Add(KoduYerineKoy(parca, null));

        AssetDatabase.Refresh();
        Raporla(sonuclar);
        return sonuclar;
    }

    // Tek bir dosyanın kodunu doğru yere yazar. kaynakAdi: sürüklenen dosyanın adı (varsa)
    public static Sonuc KoduYerineKoy(string kod, string kaynakAdi)
    {
        var tipler = TipAdlari(kod);
        if (tipler.Count == 0 && string.IsNullOrEmpty(kaynakAdi))
            return new Sonuc { dosya = "?", durum = "hata", detay = "Kodda class/enum adı bulunamadı" };

        // 1) Önce aynı isimli mevcut dosyayı ara (ör. Dil.cs'te önce enum var, sonra class Dil)
        string hedef = null;
        var adaylar = new List<string>();
        if (!string.IsNullOrEmpty(kaynakAdi)) adaylar.Add(kaynakAdi);
        adaylar.AddRange(tipler.Select(t => t.ad));

        foreach (var ad in adaylar)
        {
            hedef = MevcutDosyayiBul(ad);
            if (hedef != null) break;
        }

        // 2) Yoksa yeni dosya: editör kodu Editor klasörüne, diğerleri Code klasörüne
        bool yeni = hedef == null;
        if (yeni)
        {
            string ad = !string.IsNullOrEmpty(kaynakAdi) ? kaynakAdi
                      : (tipler.FirstOrDefault(t => t.tur == "class").ad ?? tipler[0].ad);
            string klasor = EditorKoduMu(kod) ? EDITOR_KLASORU : KOD_KLASORU;
            Directory.CreateDirectory(TamYol(klasor));
            hedef = $"{klasor}/{ad}.cs";
        }

        string dosyaAdi = Path.GetFileName(hedef);

        try
        {
            string tamYol = TamYol(hedef);
            if (!yeni)
            {
                string eski = File.ReadAllText(tamYol);
                if (Normal(eski) == Normal(kod))
                    return new Sonuc { dosya = dosyaAdi, durum = "aynı", detay = "Zaten güncel" };

                Yedekle(tamYol, dosyaAdi);
            }

            File.WriteAllText(tamYol, kod, new UTF8Encoding(false));
            return new Sonuc { dosya = dosyaAdi, durum = yeni ? "yeni" : "güncellendi", detay = hedef };
        }
        catch (Exception e)
        {
            return new Sonuc { dosya = dosyaAdi, durum = "hata", detay = e.Message };
        }
    }

    // ------------------------------------------------------------------
    // Yardımcılar
    // ------------------------------------------------------------------

    // Arka arkaya yapıştırılmış birden fazla dosyayı ayırır:
    // en solda "}" ya da "#endif" ile biten bir dosyadan sonra en solda "using" / "#if UNITY_EDITOR" gelirse yeni dosya başlar
    static List<string> Parcala(string metin)
    {
        var parcalar = new List<string>();
        var sb = new StringBuilder();
        bool icerikVar = false;
        string sonDoluSatir = "";

        foreach (var satir in metin.Replace("\r\n", "\n").Split('\n'))
        {
            string t = satir.TrimEnd();
            bool yeniDosya = (t.StartsWith("using ") || t.StartsWith("#if UNITY_EDITOR"))
                             && (sonDoluSatir == "}" || sonDoluSatir == "#endif");

            if (yeniDosya && icerikVar)
            {
                parcalar.Add(sb.ToString().TrimEnd() + "\n");
                sb.Clear();
                icerikVar = false;
            }

            sb.Append(satir).Append('\n');
            if (t.Length > 0) { icerikVar = true; sonDoluSatir = t; }
        }

        if (icerikVar) parcalar.Add(sb.ToString().TrimEnd() + "\n");
        return parcalar;
    }

    static readonly Regex TipRegex = new Regex(
        @"^\s*(?:\[[^\]]*\]\s*)*(?:(?:public|internal|static|sealed|abstract|partial)\s+)*(class|struct|enum|interface)\s+(\w+)",
        RegexOptions.Multiline);

    static List<(string tur, string ad)> TipAdlari(string kod) =>
        TipRegex.Matches(kod).Cast<Match>()
            .Select(m => (m.Groups[1].Value, m.Groups[2].Value))
            .ToList();

    static string MevcutDosyayiBul(string ad)
    {
        foreach (var guid in AssetDatabase.FindAssets($"{ad} t:MonoScript"))
        {
            string yol = AssetDatabase.GUIDToAssetPath(guid);
            if (!yol.StartsWith("Assets/") || yol.StartsWith(YENI_KLASOR + "/")) continue;
            if (Path.GetFileNameWithoutExtension(yol) == ad) return yol;
        }
        return null;
    }

    static bool EditorKoduMu(string kod) =>
        kod.TrimStart().StartsWith("#if UNITY_EDITOR") || kod.Contains("[MenuItem(") || kod.Contains(": EditorWindow");

    static string TamYol(string assetYolu) =>
        Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetYolu);

    static string Normal(string s) => s.Replace("\r\n", "\n").Trim();

    public static string YedekKokKlasoru =>
        Path.Combine(Directory.GetParent(Application.dataPath).FullName, "DeckorateYedek");

    public static void YeniYedekOturumu() =>
        yedekKlasoru = Path.Combine(YedekKokKlasoru, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));

    static void Yedekle(string tamYol, string dosyaAdi)
    {
        if (yedekKlasoru == null) YeniYedekOturumu();
        Directory.CreateDirectory(yedekKlasoru);
        File.Copy(tamYol, Path.Combine(yedekKlasoru, dosyaAdi), true);
    }

    public static void Raporla(List<Sonuc> sonuclar)
    {
        foreach (var s in sonuclar)
        {
            string mesaj = $"[DECKORATE] {s.dosya}: {s.durum}  ({s.detay})";
            if (s.durum == "hata") Debug.LogError(mesaj);
            else Debug.Log(mesaj);
        }
    }
}

// ======================================================================
//  1) Yapıştır-güncelle penceresi
// ======================================================================
public class KodGuncellePenceresi : EditorWindow
{
    string metin = "";
    Vector2 kaydir, sonucKaydir;
    List<KodGuncelleyici.Sonuc> sonuclar = new List<KodGuncelleyici.Sonuc>();

    [MenuItem("DECKORATE/Kod Güncelle %#u")] // kısayol: Ctrl+Shift+U
    static void Ac()
    {
        var p = GetWindow<KodGuncellePenceresi>("Kod Güncelle");
        p.minSize = new Vector2(520, 420);
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("Yeni kodu buraya yapıştır (birden fazla dosya olabilir)", EditorStyles.boldLabel);

        kaydir = EditorGUILayout.BeginScrollView(kaydir, GUILayout.ExpandHeight(true));
        metin = EditorGUILayout.TextArea(metin, GUILayout.ExpandHeight(true));
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space(4);
        using (new EditorGUILayout.HorizontalScope())
        {
            GUI.backgroundColor = new Color(0.4f, 0.9f, 0.5f);
            if (GUILayout.Button("Panodan Uygula  (Ctrl+C yaptığın kod)", GUILayout.Height(34)))
            {
                metin = GUIUtility.systemCopyBuffer;
                Uygula();
            }

            GUI.backgroundColor = new Color(0.5f, 0.7f, 1f);
            if (GUILayout.Button("Uygula", GUILayout.Height(34))) Uygula();

            GUI.backgroundColor = Color.white;
            if (GUILayout.Button("Temizle", GUILayout.Height(34), GUILayout.Width(90)))
            {
                metin = "";
                sonuclar.Clear();
                GUI.FocusControl(null);
            }
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Yedekleri Aç"))
            {
                Directory.CreateDirectory(KodGuncelleyici.YedekKokKlasoru);
                EditorUtility.RevealInFinder(KodGuncelleyici.YedekKokKlasoru);
            }
            if (GUILayout.Button("_Yeni Klasörünü Göster"))
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<DefaultAsset>(KodGuncelleyici.YENI_KLASOR);
        }

        if (sonuclar.Count > 0)
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Sonuç", EditorStyles.boldLabel);
            sonucKaydir = EditorGUILayout.BeginScrollView(sonucKaydir, GUILayout.Height(120));
            foreach (var s in sonuclar)
            {
                string ikon = s.durum switch { "güncellendi" => "[OK]", "yeni" => "[YENİ]", "aynı" => "[ - ]", _ => "[HATA]" };
                EditorGUILayout.LabelField($"{ikon}  {s.dosya}  —  {s.durum}", s.durum == "hata" ? s.detay : "");
            }
            EditorGUILayout.EndScrollView();
        }
    }

    void Uygula()
    {
        if (string.IsNullOrWhiteSpace(metin))
        {
            ShowNotification(new GUIContent("Önce kodu yapıştır"));
            return;
        }

        sonuclar = KodGuncelleyici.MetniUygula(metin);
        int tamam = sonuclar.Count(s => s.durum == "güncellendi" || s.durum == "yeni");
        ShowNotification(new GUIContent($"{tamam} dosya güncellendi"));
        GUI.FocusControl(null);
    }
}

// ======================================================================
//  2) Sürükle-bırak klasörü: Assets/_Yeni
// ======================================================================
[InitializeOnLoad]
public class YeniKlasorIzleyici : AssetPostprocessor
{
    static YeniKlasorIzleyici()
    {
        // Klasör yoksa oluştur
        EditorApplication.delayCall += () =>
        {
            if (!AssetDatabase.IsValidFolder(KodGuncelleyici.YENI_KLASOR))
                AssetDatabase.CreateFolder("Assets", "_Yeni");
        };
    }

    static void OnPostprocessAllAssets(string[] eklenen, string[] silinen, string[] tasinan, string[] eskiYerler)
    {
        var gelenler = eklenen.Concat(tasinan)
            .Where(y => y.StartsWith(KodGuncelleyici.YENI_KLASOR + "/") && y.EndsWith(".cs"))
            .Distinct()
            .ToList();
        if (gelenler.Count == 0) return;

        KodGuncelleyici.YeniYedekOturumu();
        var sonuclar = new List<KodGuncelleyici.Sonuc>();

        foreach (var yol in gelenler)
        {
            string tamYol = Path.Combine(Directory.GetParent(Application.dataPath).FullName, yol);
            if (!File.Exists(tamYol)) continue;

            string kod = File.ReadAllText(tamYol);
            string ad = Path.GetFileNameWithoutExtension(yol);

            // İndirilen dosyanın adı "Dil (1).cs" gibi olabilir, temizle
            ad = Regex.Replace(ad, @"\s*\(\d+\)$", "");

            var sonuc = KodGuncelleyici.KoduYerineKoy(kod, ad);
            sonuclar.Add(sonuc);

            if (sonuc.durum != "hata")
            {
                AssetDatabase.DeleteAsset(yol); // _Yeni klasörü boşalsın
                if (sonuc.durum != "aynı") AssetDatabase.ImportAsset(sonuc.detay);
            }
        }

        KodGuncelleyici.Raporla(sonuclar);
    }
}
#endif
// ============================================================================
// DECKORATE · DeckorateFontDuzelt.cs
// Mekanik: Editör aracı: Türkçe ve Rusça harfleri içeren yeni bir TextMeshPro fontu üretip her
//          yerde varsayılan yapar.
// Neden:   Hazır TMP fontu sadece İngilizce harf içeriyordu; ı, ş, ğ ve Kiril harfleri bozuk
//          görünüyordu.
// ============================================================================

#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// DECKORATE - Türkçe (ı ş ğ İ...) ve Rusça (Кириллица) harfleri düzelten font aracı
// Bu dosya "Editor" klasöründe olmalı (ör. Assets/Code/Editor/)
// Kullanım: DECKORATE -> Fontu Düzelt (Türkçe + Rusça)
//
// Sorun: TextMeshPro'nun hazır fontu (LiberationSans SDF) sadece İngilizce harfleri içeriyor.
// Türkçe/Rusça harfler yedek fonttan geliyordu ve o yedek bozuk/karışık çiziliyordu.
// Çözüm: Bütün harfleri içeren yeni bir font dosyası (DeckorateFont) oluşturup her yerde onu kullanıyoruz.
public static class DeckorateFontDuzelt
{
    const string KLASOR = "Assets/Fonts";
    const string FONT_YOLU = KLASOR + "/DeckorateFont SDF.asset";

    [MenuItem("DECKORATE/Fontu Düzelt (Türkçe + Rusça)")]
    static void Duzelt()
    {
        // 1) Kaynak .ttf fontu bul (TextMeshPro ile gelen LiberationSans Türkçe ve Kiril harflerini içerir)
        Font kaynak = KaynakFontuBul();
        if (kaynak == null)
        {
            EditorUtility.DisplayDialog("DECKORATE",
                "Projede .ttf font bulunamadı.\n\nWindows'tan C:\\Windows\\Fonts\\arial.ttf dosyasını " +
                "Assets/Fonts klasörüne sürükleyip aracı tekrar çalıştır.", "Tamam");
            return;
        }

        // 2) Eski DeckorateFont varsa sil, yenisini oluştur
        if (!AssetDatabase.IsValidFolder(KLASOR)) AssetDatabase.CreateFolder("Assets", "Fonts");
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_YOLU) != null) AssetDatabase.DeleteAsset(FONT_YOLU);

        var fontAsset = TMP_FontAsset.CreateFontAsset(kaynak, 64, 7, GlyphRenderMode.SDFAA,
                                                      2048, 2048, AtlasPopulationMode.Dynamic, true);
        fontAsset.name = "DeckorateFont SDF";
        AssetDatabase.CreateAsset(fontAsset, FONT_YOLU);

        // Atlas dokusu ve materyal font dosyasının içine kaydedilsin (yoksa yeniden açınca bozulur)
        fontAsset.atlasTextures[0].name = "DeckorateFont Atlas";
        AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
        fontAsset.material.name = "DeckorateFont Material";
        AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);

        // 3) Bütün harfleri şimdiden atlasa ekle
        fontAsset.TryAddCharacters(Karakterler(), out string eksik);
        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();

        // 4) TextMeshPro'nun varsayılan fontu bu olsun (yeni oluşturulan bütün yazılar)
        VarsayilanYap(fontAsset);

        // 5) Açık sahnelerdeki bütün yazılara uygula
        int sayi = 0;
        foreach (var yazi in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (yazi.font == fontAsset) continue;
            Undo.RecordObject(yazi, "Font değiştir");
            yazi.font = fontAsset;
            EditorUtility.SetDirty(yazi);
            sayi++;
        }
        for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetSceneAt(i));

        string eksikNot = string.IsNullOrEmpty(eksik)
            ? ""
            : $"\n\n(Fontta olmayan {eksik.Length} özel işaret atlandı, sorun değil)";

        Debug.Log($"[DECKORATE] Font hazır: {FONT_YOLU}  (kaynak: {kaynak.name}, {sayi} yazı güncellendi)");
        EditorUtility.DisplayDialog("DECKORATE",
            $"Font düzeltildi! ✓\n\nKaynak font: {kaynak.name}\nGüncellenen yazı: {sayi}" + eksikNot +
            "\n\nŞimdi Ctrl+S ile sahneyi kaydet.\nDiğer sahneler (Oyun) için o sahneyi açıp aracı bir kez daha çalıştır.",
            "Tamam");
    }

    static Font KaynakFontuBul()
    {
        // Önce LiberationSans (TextMesh Pro Essentials ile gelir), sonra Arial, sonra projedeki herhangi bir font
        string[] tercihler = { "LiberationSans", "arial", "Arial", "segoeui" };
        foreach (var ad in tercihler)
        {
            foreach (var guid in AssetDatabase.FindAssets($"{ad} t:Font"))
            {
                string yol = AssetDatabase.GUIDToAssetPath(guid);
                if (!yol.EndsWith(".ttf") && !yol.EndsWith(".otf")) continue;
                var f = AssetDatabase.LoadAssetAtPath<Font>(yol);
                if (f != null) return f;
            }
        }

        var herhangi = AssetDatabase.FindAssets("t:Font")
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(y => y.EndsWith(".ttf") || y.EndsWith(".otf"));
        return herhangi != null ? AssetDatabase.LoadAssetAtPath<Font>(herhangi) : null;
    }

    static string Karakterler()
    {
        var sb = new StringBuilder();
        void Aralik(int bas, int son) { for (int c = bas; c <= son; c++) sb.Append((char)c); }

        Aralik(0x0020, 0x007E); // İngilizce harfler, rakamlar, işaretler
        Aralik(0x00A0, 0x00FF); // Latin-1 (Ç Ö Ü ç ö ü ×...)
        Aralik(0x0100, 0x017F); // Latin Extended-A (Ğ ğ İ ı Ş ş...)
        sb.Append("ƏəĞğ");      // Azerbaycan harfleri de olsun (oda adlarında yazılabilir)
        Aralik(0x0400, 0x045F); // Kiril (Rusça)
        sb.Append("•–—…‘’“”№✓▶✖⏸□■▮▯");
        return sb.ToString();
    }

    static void VarsayilanYap(TMP_FontAsset fontAsset)
    {
        var ayarlar = TMP_Settings.instance;
        if (ayarlar == null)
        {
            Debug.LogWarning("[DECKORATE] TMP Settings bulunamadı (TMP Essentials kurulu mu?)");
            return;
        }

        var so = new SerializedObject(ayarlar);

        var varsayilan = so.FindProperty("m_defaultFontAsset");
        if (varsayilan != null) varsayilan.objectReferenceValue = fontAsset;

        // Yedek font listesinin başına da ekle
        var yedekler = so.FindProperty("m_fallbackFontAssets");
        if (yedekler != null && yedekler.isArray)
        {
            bool varMi = false;
            for (int i = 0; i < yedekler.arraySize; i++)
                if (yedekler.GetArrayElementAtIndex(i).objectReferenceValue == fontAsset) varMi = true;

            if (!varMi)
            {
                yedekler.InsertArrayElementAtIndex(0);
                yedekler.GetArrayElementAtIndex(0).objectReferenceValue = fontAsset;
            }
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(ayarlar);
        AssetDatabase.SaveAssets();
    }
}
#endif

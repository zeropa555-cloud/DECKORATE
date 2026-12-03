// ============================================================================
// DECKORATE · LinkedInEkranGoruntusu.cs
// Mekanik: Editör aracı: Play modunda Game görünümünün ekran görüntüsünü alır (Ctrl+Shift+K).
// Neden:   Paylaşım ve portfolyo için temiz oyun görüntüleri almak; dosyalar Assets dışına
//          kaydedilir.
// ============================================================================

#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// LinkedIn paylaşımı için Game view görüntüsü alır.
// Play modunda: Tools > LinkedIn > Ekran Görüntüsü Al  (kısayol: Ctrl+Shift+K)
// Kayıt yeri: proje klasörü / LinkedIn / (Assets dışında, projeye eklenmez)
public static class LinkedInEkranGoruntusu
{
    [MenuItem("Tools/LinkedIn/Ekran Görüntüsü Al %#k")]
    static void Al()
    {
        string klasor = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "LinkedIn");
        Directory.CreateDirectory(klasor);
        string dosya = Path.Combine(klasor, "ekran_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
        ScreenCapture.CaptureScreenshot(dosya, 2);
        Debug.Log("[LinkedIn] Görüntü kaydedildi: " + dosya);
    }

    [MenuItem("Tools/LinkedIn/Klasörü Aç")]
    static void Ac()
    {
        string klasor = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "LinkedIn");
        Directory.CreateDirectory(klasor);
        EditorUtility.RevealInFinder(klasor);
    }
}
#endif

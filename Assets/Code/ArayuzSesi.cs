// ============================================================================
// DECKORATE · ArayuzSesi.cs
// Mekanik: Arayüz sesleri: tıklama, üstüne gelme, panel açma/kapama; Resources/Sesler'den adıyla
//          yüklenir.
// Neden:   Hiçbir şey bağlamadan her butona ses vermek ve menüye dokunsal his katmak için.
// ============================================================================

using UnityEngine;

// DECKORATE - Arayüz sesleri (tıklama, üstüne gelme, panel açma/kapama)
// Ses dosyaları "Assets/Resources/Sesler/" klasöründe olmalı:
//   ui_tik.wav, ui_ustune.wav, ui_ac.wav, ui_kapa.wav
// Hiçbir şeyi bağlamana gerek yok, kod dosyaları isimleriyle kendisi bulur.
// Ses seviyesi Ayarlar'daki "Efektler" kaydırıcısına göre ayarlanır.
public static class ArayuzSesi
{
    public enum Tur { Tik, Ustune, Ac, Kapa }

    static AudioSource kaynak;
    static AudioClip tik, ustune, ac, kapa;
    static bool yuklendi;
    static float sonUstune; // üstüne gelme sesi art arda çok hızlı çalmasın

    public static void Cal(Tur tur)
    {
        Hazirla();

        AudioClip ses = tur switch
        {
            Tur.Tik => tik,
            Tur.Ustune => ustune,
            Tur.Ac => ac,
            _ => kapa
        };
        if (ses == null) return;

        if (tur == Tur.Ustune)
        {
            if (Time.unscaledTime - sonUstune < 0.06f) return;
            sonUstune = Time.unscaledTime;
        }

        float seviye = tur == Tur.Ustune ? 0.5f : 1f;
        kaynak.PlayOneShot(ses, Ayarlar.EfektSesi * seviye);
    }

    static void Hazirla()
    {
        if (kaynak == null)
        {
            // Sahne değişse de yaşasın (menüden oyuna geçince de çalabilsin)
            var go = new GameObject("ArayuzSesi");
            Object.DontDestroyOnLoad(go);
            kaynak = go.AddComponent<AudioSource>();
            kaynak.playOnAwake = false;
            kaynak.spatialBlend = 0f;
        }

        if (yuklendi) return;
        yuklendi = true;
        tik    = Resources.Load<AudioClip>("Sesler/ui_tik");
        ustune = Resources.Load<AudioClip>("Sesler/ui_ustune");
        ac     = Resources.Load<AudioClip>("Sesler/ui_ac");
        kapa   = Resources.Load<AudioClip>("Sesler/ui_kapa");

        if (tik == null)
            Debug.LogWarning("[DECKORATE] Arayüz sesleri bulunamadı. ui_*.wav dosyalarını Assets/Resources/Sesler içine koy.");
    }
}

// ============================================================================
// DECKORATE · Ayarlar.cs
// Mekanik: Kayıtlı ayarlar: ana ses, müzik, efekt, ekran; oyun açılırken yüklenir.
// Neden:   Ayarlar tüm sahnelerde aynı kalsın ve tek yerden okunsun diye.
// ============================================================================

using UnityEngine;

// DECKORATE - Kayıtlı ayarlar (ses, ekran). Oyun açılırken kendiliğinden yüklenir.
// Müzik / efekt sesi eklerken: audioSource.volume = Ayarlar.MuzikSesi (ya da EfektSesi)
public static class Ayarlar
{
    const string ANA = "ayar_ana_ses", MUZIK = "ayar_muzik", EFEKT = "ayar_efekt";

    public static float AnaSes    { get; private set; } = 1f;
    public static float MuzikSesi { get; private set; } = 0.7f;
    public static float EfektSesi { get; private set; } = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Yukle()
    {
        AnaSes    = PlayerPrefs.GetFloat(ANA, 1f);
        MuzikSesi = PlayerPrefs.GetFloat(MUZIK, 0.7f);
        EfektSesi = PlayerPrefs.GetFloat(EFEKT, 1f);
        AudioListener.volume = AnaSes;
    }

    public static void AnaSesAyarla(float v)
    {
        AnaSes = Mathf.Clamp01(v);
        AudioListener.volume = AnaSes; // bütün oyunun sesi
        PlayerPrefs.SetFloat(ANA, AnaSes);
    }

    public static void MuzikAyarla(float v)
    {
        MuzikSesi = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(MUZIK, MuzikSesi);
    }

    public static void EfektAyarla(float v)
    {
        EfektSesi = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(EFEKT, EfektSesi);
    }

    public static void Kaydet() => PlayerPrefs.Save();
}
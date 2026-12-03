// ============================================================================
// DECKORATE · Profil.cs
// Mekanik: Oyuncunun seçtiği isim ve logo; bilgisayarda kayıtlı kalır. İsmi güvenli hale getirir
//          (en fazla 14 harf, emoji yok).
// Neden:   Ağdan gönderilen ismin sınırı (29 bayt) ve yazı biçimini bozan karakterler yüzünden.
// ============================================================================

using System.Text;
using UnityEngine;

// DECKORATE - Oyuncunun kendi seçtiği isim (bilgisayarda kayıtlı kalır)
public static class Profil
{
    const string KAYIT = "oyuncu_adi";
    public const int MAX_UZUNLUK = 14;

    public static string Ad
    {
        get => Temizle(PlayerPrefs.GetString(KAYIT, ""));
        set { PlayerPrefs.SetString(KAYIT, Temizle(value)); PlayerPrefs.Save(); }
    }

    // Seçtiğin logo (ilk açılışta rastgele bir tane verilir)
    const string LOGO = "oyuncu_logo";
    public static int Logo
    {
        get
        {
            if (!PlayerPrefs.HasKey(LOGO)) { PlayerPrefs.SetInt(LOGO, Random.Range(0, Logolar.SAYI)); PlayerPrefs.Save(); }
            return Mathf.Clamp(PlayerPrefs.GetInt(LOGO), 0, Logolar.SAYI - 1);
        }
        set { PlayerPrefs.SetInt(LOGO, Mathf.Clamp(value, 0, Logolar.SAYI - 1)); PlayerPrefs.Save(); }
    }

    // İsmi güvenli hale getirir: < > yok (yazı biçimini bozmasın), emoji yok, en fazla 14 harf
    public static string Temizle(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new StringBuilder();
        foreach (char c in s)
        {
            if (c == '<' || c == '>' || char.IsSurrogate(c) || char.IsControl(c)) continue;
            sb.Append(c);
        }
        string sonuc = sb.ToString().Trim();
        if (sonuc.Length > MAX_UZUNLUK) sonuc = sonuc.Substring(0, MAX_UZUNLUK).Trim();
        // Ağdan gönderilen isim 29 baytı geçemez (Türkçe/Rusça harfler 2 bayt)
        while (Encoding.UTF8.GetByteCount(sonuc) > 29) sonuc = sonuc.Substring(0, sonuc.Length - 1);
        return sonuc;
    }
}

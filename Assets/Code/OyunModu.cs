// ============================================================================
// DECKORATE · OyunModu.cs
// Mekanik: Oyun modları: Herkes Tek (1v1v1v1), Takım 2v2, Blok Savaşı (Tetris + Clash Royale), Blok
//          Alan ve hepsini art arda oynatan Parti.
// Neden:   Aynı arena ve kodla farklı oyun deneyimleri sunup tekrar oynanabilirliği artırmak için.
// ============================================================================

using UnityEngine;

// DECKORATE - Oyun modları
// HerkesTek : 1v1v1v1, herkes kendi renginde
// Takim2v2  : Kırmızı takım vs Mavi takım (1v1 ya da 2v2, takımlar eşit olmalı)
// BlokSavasi: Tetris + Clash Royale: elindeki parça kartlarını enerjiyle tahtaya yerleştir
// BlokAlan  : aynı blok oyunu ama sıra patlamaz, en çok alanı boyayan kazanır
// Parti    : hepsi art arda, her turda sıralama puanı, sonunda şampiyon
public enum OyunModu : byte { HerkesTek = 0, Takim2v2 = 1, BlokSavasi = 2, BlokAlan = 3, Parti = 4 }

// Host'un menüde seçtiği mod (son seçim hatırlanır)
public static class ModAyari
{
    const string KAYIT = "ayar_mod";
    const string KAYIT_TAKIM = "ayar_blok_takim";

    // Blok modlarında 2v2 takım mı oynanacak (false = herkes tek)
    public static bool BlokTakim
    {
        get => PlayerPrefs.GetInt(KAYIT_TAKIM, 0) == 1;
        set { PlayerPrefs.SetInt(KAYIT_TAKIM, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static bool BlokMu(OyunModu m) => m == OyunModu.BlokSavasi || m == OyunModu.BlokAlan;

    public static OyunModu Secili
    {
        get => (OyunModu)PlayerPrefs.GetInt(KAYIT, 0);
        set { PlayerPrefs.SetInt(KAYIT, (int)value); PlayerPrefs.Save(); }
    }

    // Oda adının başına eklenir, açık odalar listesinde mod görünsün diye
    public static string Etiket(OyunModu mod)
    {
        string e = mod == OyunModu.Takim2v2 ? "2v2" : mod == OyunModu.BlokSavasi ? "BLOK"
                 : mod == OyunModu.BlokAlan ? "BLOK-ALAN" : mod == OyunModu.Parti ? "PARTİ" : "FFA";
        if (BlokMu(mod) && BlokTakim) e += " 2v2";
        return e;
    }
}

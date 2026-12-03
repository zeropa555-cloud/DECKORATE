using UnityEngine;

// DECKORATE - Oyun modları
// HerkesTek : 1v1v1v1, herkes kendi renginde
// Takim2v2  : Kırmızı takım vs Mavi takım (1v1 ya da 2v2, takımlar eşit olmalı)
// BlokSavasi: Tetris + Clash Royale: elindeki parça kartlarını enerjiyle tahtaya yerleştir
// BlokAlan  : aynı blok oyunu ama sıra patlamaz, en çok alanı boyayan kazanır
public enum OyunModu : byte { HerkesTek = 0, Takim2v2 = 1, BlokSavasi = 2, BlokAlan = 3 }

// Host'un menüde seçtiği mod (son seçim hatırlanır)
public static class ModAyari
{
    const string KAYIT = "ayar_mod";

    public static OyunModu Secili
    {
        get => (OyunModu)PlayerPrefs.GetInt(KAYIT, 0);
        set { PlayerPrefs.SetInt(KAYIT, (int)value); PlayerPrefs.Save(); }
    }

    // Oda adının başına eklenir, açık odalar listesinde mod görünsün diye
    public static string Etiket(OyunModu mod) =>
        mod == OyunModu.Takim2v2 ? "2v2" : mod == OyunModu.BlokSavasi ? "BLOK" : mod == OyunModu.BlokAlan ? "BLOK-ALAN" : "FFA";
}

// ============================================================================
// DECKORATE · Renkler.cs
// Mekanik: Ortak renk tablosu: boş karo, 4 oyuncu rengi ve altın; seçili dile göre renk adı.
// Neden:   Tahta, kartlar ve arayüz aynı renkleri kullansın diye tek kaynak.
// ============================================================================

using UnityEngine;

// DECKORATE - Ortak renk tablosu
// 0 = boş karo, 1-4 = oyuncu renkleri, 5 = altın kart
public static class Renkler
{
    public const byte BOS = 0;
    public const byte ALTIN = 5;

    static readonly Color[] liste =
    {
        new Color(0.85f, 0.87f, 0.92f), // 0 boş (açık gri)
        new Color(0.93f, 0.27f, 0.30f), // 1 kırmızı
        new Color(0.20f, 0.50f, 0.95f), // 2 mavi
        new Color(0.25f, 0.80f, 0.35f), // 3 yeşil
        new Color(0.97f, 0.80f, 0.15f), // 4 sarı
        new Color(1.00f, 0.72f, 0.05f)  // 5 altın
    };

    public static Color Al(byte renk) => liste[Mathf.Clamp(renk, 0, liste.Length - 1)];

    // Şimdilik her oyuncunun rengi bağlantı sırasına göre: host = kırmızı, sonra mavi, yeşil, sarı
    public static byte OyuncuRengi(ulong clientId) => (byte)(clientId % 4 + 1);

    // Seçili dile göre renk adı (Kırmızı / Red / Красный)
    public static string Isim(byte renk) => Dil.T("renk_" + (renk <= 5 ? renk : 0));
}
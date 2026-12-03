// ============================================================================
// DECKORATE · Logolar.cs
// Mekanik: Oyuncu logoları (Kedi, Robot, Uzaylı, Hayalet, Panda, Kurbağa, Ninja, Kral); lobide
//          seçilir.
// Neden:   Oyuncuların kendini ifade etmesi ve skor tablosunda kolay ayırt edilmesi için.
// ============================================================================

using UnityEngine;

// DECKORATE - Oyuncu logoları (lobide seçilir)
// Resimler "Assets/Resources/Logolar/logo_0.png ... logo_7.png" (içe aktarma ayarı fark etmez)
// 0 Kedi, 1 Robot, 2 Uzaylı, 3 Hayalet, 4 Panda, 5 Kurbağa, 6 Ninja, 7 Kral
public static class Logolar
{
    public const int SAYI = 8;
    static readonly Sprite[] onbellek = new Sprite[SAYI];
    static bool uyarildi;

    public static Sprite Al(int i)
    {
        i = Mathf.Clamp(i, 0, SAYI - 1);
        if (onbellek[i] != null) return onbellek[i];

        var doku = Resources.Load<Texture2D>("Logolar/logo_" + i);
        if (doku == null)
        {
            if (!uyarildi) Debug.LogWarning("[DECKORATE] Logolar bulunamadı: Resources/Logolar/logo_0.png ...");
            uyarildi = true;
            return null;
        }
        onbellek[i] = Sprite.Create(doku, new Rect(0, 0, doku.width, doku.height), new Vector2(0.5f, 0.5f), 100f);
        return onbellek[i];
    }
}

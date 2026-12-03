// ============================================================================
// DECKORATE · BlokParcalari.cs
// Mekanik: Blok modlarının parçaları: 7 Tetris şekli + nadir özel kartlar (Hayalet, Bomba, Buz,
//          Lazer) ve gelme oranları.
// Neden:   Blok Savaşı'na sürpriz ve geri dönüş anları eklemek için; oranlar tek yerde, kolay
//          dengelenir.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;

// DECKORATE - Blok modlarındaki parçalar: 7 Tetris şekli + özel kartlar
//  HAYALET : 3x3 alandaki rakip karelerini senin rengine çevirir
//  BOMBA   : 3x3 alandaki bütün kareleri siler (kimin olursa olsun, dikkat!)
//  BUZ     : rakiplerin enerjisi birkaç saniye dolmaz (tahtanın herhangi bir yerine bırak)
//  LAZER   : 8 karelik bir çizgideki BOŞ kareleri boyar (sırayı tamamlamak için birebir)
public static class BlokParcalari
{
    public enum OzelTur : byte { Yok, Hayalet, Bomba, Buz, Lazer }

    public const byte HAYALET = 7;
    public const byte BOMBA = 8;
    public const byte BUZ = 9;
    public const byte LAZER = 10;
    public const int MAX_ENERJI = 10;
    public const float BUZ_SURESI = 5f; // saniye

    public struct Parca
    {
        public Vector2Int[] hucreler;
        public int maliyet;
        public OzelTur ozel;
        public bool hayalet => ozel == OzelTur.Hayalet;
        public bool OzelMi => ozel != OzelTur.Yok;
    }

    static readonly Parca[] parcalar =
    {
        P(4, OzelTur.Yok, (0,0),(1,0),(2,0),(3,0)),          // 0 I
        P(3, OzelTur.Yok, (0,0),(1,0),(0,1),(1,1)),          // 1 O
        P(3, OzelTur.Yok, (0,0),(1,0),(2,0),(1,1)),          // 2 T
        P(3, OzelTur.Yok, (0,0),(0,1),(0,2),(1,0)),          // 3 L
        P(3, OzelTur.Yok, (1,0),(1,1),(1,2),(0,0)),          // 4 J
        P(3, OzelTur.Yok, (0,0),(1,0),(1,1),(2,1)),          // 5 S
        P(3, OzelTur.Yok, (0,1),(1,1),(1,0),(2,0)),          // 6 Z
        P(5, OzelTur.Hayalet, (0,0),(1,0),(2,0),(0,1),(1,1),(2,1),(0,2),(1,2),(2,2)), // 7 Hayalet
        P(4, OzelTur.Bomba,   (0,0),(1,0),(2,0),(0,1),(1,1),(2,1),(0,2),(1,2),(2,2)), // 8 Bomba
        P(3, OzelTur.Buz,     (1,0),(0,1),(1,1),(2,1),(1,2)),                         // 9 Buz (kar tanesi)
        P(5, OzelTur.Lazer,   (0,0),(1,0),(2,0),(3,0),(4,0),(5,0),(6,0),(7,0)),       // 10 Lazer
    };

    static Parca P(int maliyet, OzelTur ozel, params (int x, int y)[] h)
    {
        var dizi = new Vector2Int[h.Length];
        for (int i = 0; i < h.Length; i++) dizi[i] = new Vector2Int(h[i].x, h[i].y);
        return new Parca { hucreler = dizi, maliyet = maliyet, ozel = ozel };
    }

    public static Parca Al(byte tur) => parcalar[Mathf.Clamp(tur, 0, parcalar.Length - 1)];

    // Özel kartlar nadir gelir: Hayalet %8, Bomba %7, Buz %5, Lazer %5 (toplam %25)
    public static byte Rastgele()
    {
        float r = Random.value;
        if (r < 0.08f) return HAYALET;
        if (r < 0.15f) return BOMBA;
        if (r < 0.20f) return BUZ;
        if (r < 0.25f) return LAZER;
        return (byte)Random.Range(0, 7);
    }

    // Özel kartın rengi (kartta ve tahtadaki önizlemede)
    public static Color OzelRenk(OzelTur o)
    {
        switch (o)
        {
            case OzelTur.Hayalet: return new Color(0.88f, 0.80f, 1.00f);
            case OzelTur.Bomba:   return new Color(1.00f, 0.45f, 0.18f);
            case OzelTur.Buz:     return new Color(0.55f, 0.90f, 1.00f);
            case OzelTur.Lazer:   return new Color(1.00f, 0.92f, 0.30f);
            default:              return Color.white;
        }
    }

    // Kartın altında yazan ad ve seçiliyken ipucu satırında çıkan açıklama (Dil anahtarları)
    public static string AdAnahtari(OzelTur o) =>
        o == OzelTur.Hayalet ? "blok_hayalet" : o == OzelTur.Bomba ? "blok_bomba"
      : o == OzelTur.Buz ? "blok_buz" : o == OzelTur.Lazer ? "blok_lazer" : "";

    public static string AciklamaAnahtari(OzelTur o) =>
        o == OzelTur.Hayalet ? "acik_hayalet" : o == OzelTur.Bomba ? "acik_bomba"
      : o == OzelTur.Buz ? "acik_buz" : o == OzelTur.Lazer ? "acik_lazer" : "";

    // Parçayı döndürüp (0-3 x 90°) fare hücresinin etrafına ortalar, tahtadaki hücrelerini verir
    public static List<Vector2Int> Hucreler(byte tur, int donus, int merkezX, int merkezZ)
    {
        var p = Al(tur);
        var liste = new List<Vector2Int>(p.hucreler.Length);
        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;

        foreach (var h in p.hucreler)
        {
            var d = h;
            for (int i = 0; i < (donus & 3); i++) d = new Vector2Int(d.y, -d.x); // 90° döndür
            liste.Add(d);
            minX = Mathf.Min(minX, d.x); minY = Mathf.Min(minY, d.y);
            maxX = Mathf.Max(maxX, d.x); maxY = Mathf.Max(maxY, d.y);
        }

        int ortaX = (minX + maxX) / 2, ortaY = (minY + maxY) / 2;
        for (int i = 0; i < liste.Count; i++)
            liste[i] = new Vector2Int(liste[i].x - ortaX + merkezX, liste[i].y - ortaY + merkezZ);
        return liste;
    }
}

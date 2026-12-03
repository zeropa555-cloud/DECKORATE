using System.Collections.Generic;
using UnityEngine;

// DECKORATE - Blok Savaşı modundaki parçalar (Tetris şekilleri + Hayalet özel kartı)
public static class BlokParcalari
{
    public const byte HAYALET = 7;
    public const int MAX_ENERJI = 10;

    public struct Parca
    {
        public Vector2Int[] hucreler;
        public int maliyet;
        public bool hayalet; // true: sadece rakibin karelerini senin rengine çevirir
    }

    static readonly Parca[] parcalar =
    {
        P(4, (0,0),(1,0),(2,0),(3,0)),          // 0 I
        P(3, (0,0),(1,0),(0,1),(1,1)),          // 1 O
        P(3, (0,0),(1,0),(2,0),(1,1)),          // 2 T
        P(3, (0,0),(0,1),(0,2),(1,0)),          // 3 L
        P(3, (1,0),(1,1),(1,2),(0,0)),          // 4 J
        P(3, (0,0),(1,0),(1,1),(2,1)),          // 5 S
        P(3, (0,1),(1,1),(1,0),(2,0)),          // 6 Z
        new Parca                               // 7 Hayalet: 3x3 alandaki rakip karelerini çalar
        {
            maliyet = 5, hayalet = true,
            hucreler = new[] { new Vector2Int(0,0), new Vector2Int(1,0), new Vector2Int(2,0),
                               new Vector2Int(0,1), new Vector2Int(1,1), new Vector2Int(2,1),
                               new Vector2Int(0,2), new Vector2Int(1,2), new Vector2Int(2,2) }
        },
    };

    static Parca P(int maliyet, params (int x, int y)[] h)
    {
        var dizi = new Vector2Int[h.Length];
        for (int i = 0; i < h.Length; i++) dizi[i] = new Vector2Int(h[i].x, h[i].y);
        return new Parca { hucreler = dizi, maliyet = maliyet, hayalet = false };
    }

    public static Parca Al(byte tur) => parcalar[Mathf.Clamp(tur, 0, parcalar.Length - 1)];

    // Hayalet kart daha nadir gelsin (%12)
    public static byte Rastgele() => Random.value < 0.12f ? HAYALET : (byte)Random.Range(0, 7);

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

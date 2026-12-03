// ============================================================================
// DECKORATE · Yerelyazi.cs
// Mekanik: Bir yazıyı seçili dile göre otomatik çevirir; dil değişince kendini günceller.
// Neden:   Sahnedeki her sabit yazıyı kod yazmadan çevrilebilir yapmak için.
// ============================================================================

using TMPro;
using UnityEngine;

// DECKORATE - Bir TextMeshPro yazısını seçili dile göre otomatik çevirir
// Yazının olduğu objeye ekle, "anahtar" alanına Dil.cs'teki anahtarı yaz (ör. "katil").
// Dil değişince yazı kendiliğinden güncellenir.
[RequireComponent(typeof(TMP_Text))]
public class YerelYazi : MonoBehaviour
{
    public string anahtar;

    TMP_Text yazi;

    void Awake() => yazi = GetComponent<TMP_Text>();

    void OnEnable()
    {
        Dil.Degisti += Guncelle;
        Guncelle();
    }

    void OnDisable() => Dil.Degisti -= Guncelle;

    public void Guncelle()
    {
        if (yazi != null && !string.IsNullOrEmpty(anahtar))
            yazi.text = Dil.T(anahtar);
    }
}
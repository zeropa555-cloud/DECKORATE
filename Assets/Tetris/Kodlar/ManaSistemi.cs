// ============================================================================
// DECKORATE · ManaSistemi.cs
// Mekanik: Prototip: zamanla dolan mana (enerji).
// Neden:   Clash Royale tarzı enerji fikrini test etmek için; ana oyunda BlokHUD/OyuncuKartlar'a
//          taşındı.
// ============================================================================

using UnityEngine;
using TMPro;

public class ManaSistemi : MonoBehaviour
{
    private TextMeshProUGUI manaYazisi;
    
    // Unity'den değiştirebileceğin dolum hızı
    public float dolumHizi = 1.5f; 
    private float sayac = 0f;

    void Start()
    {
        manaYazisi = GameObject.Find("ManaText").GetComponent<TextMeshProUGUI>();
    }

    void Update()
    {
        // TiklamaYonetici'deki manayı kontrol ediyoruz
        if (TiklamaYonetici.ortakMana < 10)
        {
            sayac += Time.deltaTime;

            if (sayac >= dolumHizi)
            {
                TiklamaYonetici.ortakMana++;
                manaYazisi.text = "Mana: " + TiklamaYonetici.ortakMana;
                sayac = 0f;
            }
        }
    }
}
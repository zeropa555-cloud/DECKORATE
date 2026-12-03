// ============================================================================
// DECKORATE · TahtaOlusturucu.cs
// Mekanik: Prototip: döngüyle X-Y koordinatlarına küp dizerek tahta oluşturur (Kup_2_3 gibi
//          adlarla).
// Neden:   Karolara kodla kolayca ulaşabilmek için.
// ============================================================================

using UnityEngine;

public class TahtaOlusturucu : MonoBehaviour
{
    public GameObject kupSablonu; // Aşağıdaki şablonu buraya atayacağız
    
    public int genislik = 7;
    public int yukseklik = 7;

    void Start()
    {
        // Döngü ile X ve Y koordinatlarına küpleri diziyoruz
        for (int x = 0; x < genislik; x++)
        {
            for (int y = 0; y < yukseklik; y++)
            {
                GameObject yeniKup = Instantiate(kupSablonu, new Vector3(x, y, 0), Quaternion.identity);
                
                // Küplerin isimlerini koordinat yapıyoruz ki kodla kolayca bulabilelim (Örn: Kup_2_3)
                yeniKup.name = "Kup_" + x + "_" + y; 
            }
        }
    }
}
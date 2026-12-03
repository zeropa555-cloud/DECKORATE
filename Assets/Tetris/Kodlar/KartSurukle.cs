// ============================================================================
// DECKORATE · KartSurukle.cs
// Mekanik: Prototip: kartı fareyle sürükleyip bırakma.
// Neden:   Kartların sürüklenerek oynanması fikrini denemek için.
// ============================================================================

using UnityEngine;
using UnityEngine.EventSystems; // UI sürükleme için bu kütüphane şarttır

// IBeginDragHandler, IDragHandler, IEndDragHandler = Sürüklemeyi başlatan, devam ettiren ve bitiren kilitler
public class KartSurukle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public int slotIndex; // Bu kart 0., 1. veya 2. slot mu olduğunu bilecek
    private Vector3 baslangicPozisyonu;
    private TiklamaYonetici yonetici;

    void Start()
    {
        yonetici = GameObject.Find("OyunYoneticisi").GetComponent<TiklamaYonetici>();
    }

    // Fareyle karta tıkladığımız an çalışır
    public void OnBeginDrag(PointerEventData eventData)
    {
        baslangicPozisyonu = transform.position; // Bıraktığımızda geri döneceği yeri kaydet
        yonetici.seciliSlot = slotIndex; // Hangi kartı tuttuğumuzu yöneticiye fısılda
        yonetici.SekliGuncelle();
        yonetici.surukleniyorMu = true; // Tahtada hologramları yakmaya başla!
    }

    // Kartı sürüklediğimiz sürece çalışır
    public void OnDrag(PointerEventData eventData)
    {
        transform.position = Input.mousePosition; // Kart farenin ucuna yapışıp takip etsin
    }

    // Fareyi bıraktığımız an çalışır
    public void OnEndDrag(PointerEventData eventData)
    {
        transform.position = baslangicPozisyonu; // Kartı UI'daki o eski boşluğuna geri oturt
        yonetici.surukleniyorMu = false; // Hologram çizmeyi durdur
        yonetici.YereBirakmayiDene(); // Karta "Şekli tahtaya yerleştir" komutu ver
    }
}
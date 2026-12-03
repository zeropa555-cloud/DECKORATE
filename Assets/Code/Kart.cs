// ============================================================================
// DECKORATE · Kart.cs
// Mekanik: Arenaya gökten düşen kart: renkli kartı sadece o renkteki oyuncu, altın kartı herkes
//          alır.
// Neden:   Oyunun ilk adımı 'topla': kartlar boyama hakkı demek. Dönme ve süzülme efekti her
//          oyuncuda yerel çalışır, ağa yük bindirmez.
// ============================================================================

using Unity.Netcode;
using UnityEngine;

// DECKORATE - Gökten düşen kart
// Renkli kartı sadece o renkteki oyuncu alır, altın kartı herkes alır.
public class Kart : NetworkBehaviour
{
    public NetworkVariable<byte> renk = new NetworkVariable<byte>(1);

    [SerializeField] float dusmeHizi = 5f;
    [SerializeField] float yerYuksekligi = 0.5f;
    [SerializeField] float toplamaMesafesi = 1.4f;

    Transform gorsel;
    float faz;

    public override void OnNetworkSpawn()
    {
        gorsel = transform.childCount > 0 ? transform.GetChild(0) : transform;
        faz = Random.value * 10f;

        // Küpü ince, dikdörtgen bir karta çevir
        if (gorsel != transform)
        {
            gorsel.localScale = new Vector3(0.7f, 0.08f, 1.0f);
            gorsel.localRotation = Quaternion.Euler(25f, 0f, 0f);
        }
        RengiUygula(0, renk.Value);
        renk.OnValueChanged += RengiUygula;
    }

    public override void OnNetworkDespawn()
    {
        renk.OnValueChanged -= RengiUygula;
    }

    void RengiUygula(byte eski, byte yeni)
    {
        var r = GetComponentInChildren<Renderer>();
        if (r == null) return;
        var m = r.material;
        m.color = Renkler.Al(yeni);

        // Kendi kendine hafifçe parlasın (altın daha çok)
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", Renkler.Al(yeni) * (yeni == Renkler.ALTIN ? 0.9f : 0.35f));
    }

    void Update()
    {
        // Görsel efekt: dön + yerdeyken hafifçe yukarı aşağı süzül (herkeste yerel, ağa yük bindirmez)
        if (gorsel != null && gorsel != transform)
        {
            gorsel.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
            gorsel.localPosition = new Vector3(0f, 0.25f + Mathf.Sin(Time.time * 3f + faz) * 0.12f, 0f);
        }

        if (!IsServer) return;
        if (!OyunDurumu.Oynaniyor) return; // duraklatmada havada asılı kalsın

        // Güvenlik: arenanın dışında kalan kart aşağı düşüp yok olsun
        var konum = transform.position;
        if (Mathf.Abs(konum.x) > 10.2f || Mathf.Abs(konum.z) > 15.2f)
        {
            konum.y -= dusmeHizi * 2f * Time.deltaTime;
            transform.position = konum;
            if (konum.y < -8f) NetworkObject.Despawn();
            return;
        }

        // Düşme
        if (transform.position.y > yerYuksekligi)
        {
            var p = transform.position;
            p.y = Mathf.Max(yerYuksekligi, p.y - dusmeHizi * Time.deltaTime);
            transform.position = p;
        }

        // Toplama kontrolü
        foreach (var client in NetworkManager.ConnectedClientsList)
        {
            var oyuncu = client.PlayerObject;
            if (oyuncu == null) continue;
            if (Vector3.Distance(oyuncu.transform.position, transform.position) > toplamaMesafesi) continue;

            var envanter = oyuncu.GetComponent<OyuncuKartlar>();
            if (envanter == null || !envanter.Toplayabilir(renk.Value)) continue;

            envanter.KartEkle(renk.Value);
            OyunDurumu.HerkeseCal(renk.Value == Renkler.ALTIN ? OyunSesi.Tur.Altin : OyunSesi.Tur.Kart,
                                  transform.position);
            NetworkObject.Despawn();
            return;
        }
    }
}

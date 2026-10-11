using Unity.Netcode;
using UnityEngine;

// DECKORATE - Gökten düşen kart (şimdilik küp)
// Renkli kartı sadece o renkteki oyuncu alır, altın kartı herkes alır.
public class Kart : NetworkBehaviour
{
    public NetworkVariable<byte> renk = new NetworkVariable<byte>(1);

    [SerializeField] float dusmeHizi = 5f;
    [SerializeField] float yerYuksekligi = 0.5f;
    [SerializeField] float toplamaMesafesi = 1.4f;

    Transform gorsel;

    public override void OnNetworkSpawn()
    {
        gorsel = transform.childCount > 0 ? transform.GetChild(0) : transform;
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
        if (r != null) r.material.color = Renkler.Al(yeni);
    }

    void Update()
    {
        // Görsel dönme efekti (herkeste yerel, ağa yük bindirmez)
        if (gorsel != null && gorsel != transform)
            gorsel.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);

        if (!IsServer) return;
        if (!OyunDurumu.Oynaniyor) return; // duraklatmada havada asılı kalsın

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

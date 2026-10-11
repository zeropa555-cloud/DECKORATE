using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// DECKORATE - Gökten kart yağdırır (sadece host/sunucu çalıştırır)
public class KartSpawner : MonoBehaviour
{
    [SerializeField] NetworkObject kartPrefab;
    [SerializeField] Vector2 alan = new Vector2(18f, 28f); // arenanın içi (x, z)
    [SerializeField] float dusmeYuksekligi = 15f;
    [SerializeField] float aralik = 0.8f;                  // kaç saniyede bir kart
    [SerializeField, Range(0f, 1f)] float altinSansi = 0.15f;
    [SerializeField] int maxKart = 40;

    public static KartSpawner Instance { get; private set; }

    float sayac;
    readonly List<NetworkObject> kartlar = new List<NetworkObject>();

    void Awake() => Instance = this;

    // Sadece sunucu: bir oyuncunun düşürdüğü kartı yere bırakır
    public void KartBirak(Vector3 konum, byte renk)
    {
        var nm = NetworkManager.Singleton;
        if (nm == null || !nm.IsServer) return;

        Vector2 sapma = Random.insideUnitCircle * 0.8f;
        var kart = Instantiate(kartPrefab, konum + new Vector3(sapma.x, 2.5f, sapma.y), Quaternion.identity);
        kart.Spawn(true);
        kart.GetComponent<Kart>().renk.Value = renk; // Spawn'dan sonra yaz (yoksa Unity uyarı veriyor)
    }

    void Update()
    {
        var nm = NetworkManager.Singleton;
        if (nm == null || !nm.IsServer) return;
        if (!OyunDurumu.Oynaniyor) return; // oyun başlamadan kart yağmaz

        sayac += Time.deltaTime;
        if (sayac < aralik) return;
        sayac = 0f;

        kartlar.RemoveAll(k => k == null || !k.IsSpawned);
        if (kartlar.Count >= maxKart) return;

        var oyuncular = nm.ConnectedClientsIds;
        if (oyuncular.Count == 0) return;

        // Altın mı, yoksa bağlı oyunculardan birinin rengi mi?
        // Oyunculardan birinin rengi (2v2'de takım rengi). Altın her moda düşer.
        var lobiler = OyuncuLobi.Hepsi;
        byte renk = Random.value < altinSansi || lobiler.Count == 0
            ? Renkler.ALTIN
            : lobiler[Random.Range(0, lobiler.Count)].Renk;

        Vector3 konum = transform.position + new Vector3(
            Random.Range(-alan.x / 2f, alan.x / 2f),
            dusmeYuksekligi,
            Random.Range(-alan.y / 2f, alan.y / 2f));

        var kart = Instantiate(kartPrefab, konum, Quaternion.identity);
        kart.Spawn(true);
        kart.GetComponent<Kart>().renk.Value = renk; // Spawn'dan sonra yaz (yoksa Unity uyarı veriyor)
        kartlar.Add(kart);
    }
}

// ============================================================================
// DECKORATE · Oyuncuspawner.cs
// Mekanik: Sunucuda oyuncuları doğma noktalarında oluşturur; sonradan katılanları da ekler.
// Neden:   Doğma işini sadece host yapsın ki iki kopya karakter oluşmasın.
// ============================================================================

using Unity.Netcode;
using UnityEngine;

// DECKORATE - Oyun sahnesi: oyuncuları doğma noktalarında oluşturur (sadece host/sunucu çalıştırır)
public class OyuncuSpawner : MonoBehaviour
{
    [SerializeField] NetworkObject oyuncuPrefab;
    [SerializeField] Transform[] dogmaNoktalari; // 4 tane boş obje koy

    public static OyuncuSpawner Instance { get; private set; }

    void Awake() => Instance = this;

    // Herkes kullanabilir: düşen oyuncu nerede yeniden doğacak
    public Vector3 DogmaNoktasi(ulong clientId) =>
        dogmaNoktalari[(int)(clientId % (ulong)dogmaNoktalari.Length)].position;

    void Start()
    {
        var nm = NetworkManager.Singleton;
        if (nm == null || !nm.IsServer) return;

        // Sahne yüklendiğinde zaten bağlı olanlar (host)
        foreach (var id in nm.ConnectedClientsIds)
            Spawnla(id);

        // Sonradan katılanlar
        nm.OnClientConnectedCallback += Spawnla;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientConnectedCallback -= Spawnla;
    }

    void Spawnla(ulong id)
    {
        var nm = NetworkManager.Singleton;
        if (nm.ConnectedClients.TryGetValue(id, out var c) && c.PlayerObject != null)
            return; // zaten karakteri var

        Transform nokta = dogmaNoktalari[(int)(id % (ulong)dogmaNoktalari.Length)];
        var oyuncu = Instantiate(oyuncuPrefab, nokta.position, nokta.rotation);
        oyuncu.SpawnAsPlayerObject(id, true);
    }
}
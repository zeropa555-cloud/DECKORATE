using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// DECKORATE - Oyuncunun topladığı kartlar + test için kartla boyama
// [Space] = normal kart: 3x3 boyar   |   [E] = altın kart: 5x5 boyar
public class OyuncuKartlar : NetworkBehaviour
{
    public NetworkVariable<int> normalKart = new NetworkVariable<int>(0);
    public NetworkVariable<int> altinKart = new NetworkVariable<int>(0);

    OyuncuLobi lobi;
    void Awake() => lobi = GetComponent<OyuncuLobi>();

    // 2v2'de takım rengi: takım arkadaşının kartlarını da toplayabilirsin
    public byte Renk => lobi != null ? lobi.Renk : Renkler.OyuncuRengi(OwnerClientId);

    public bool Toplayabilir(byte kartRengi) =>
        kartRengi == Renkler.ALTIN || kartRengi == Renk;

    // Sadece sunucu çağırır (Kart.cs içinden)
    public void KartEkle(byte kartRengi)
    {
        if (kartRengi == Renkler.ALTIN) altinKart.Value++;
        else normalKart.Value++;
    }

    void Update()
    {
        if (!IsOwner) return;
        var k = Keyboard.current;
        if (k == null) return;

        if (k.spaceKey.wasPressedThisFrame) KartKullanRpc(false);
        if (k.eKey.wasPressedThisFrame) KartKullanRpc(true);
    }

    [Rpc(SendTo.Server)]
    void KartKullanRpc(bool altinMi)
    {
        if (!OyunDurumu.Oynaniyor) return;
        var grid = BoyaGrid.Instance;
        if (grid == null) return;

        if (altinMi)
        {
            if (altinKart.Value <= 0) return;
            altinKart.Value--;
            grid.Boya(transform.position, 2, Renk);
        }
        else
        {
            if (normalKart.Value <= 0) return;
            normalKart.Value--;
            grid.Boya(transform.position, 1, Renk);
        }
    }

    // Test için sol üstte kendi kartlarını göster
    GUIStyle stil;
    void OnGUI()
    {
        if (!IsOwner || !OyunDurumu.Oynaniyor) return;
        stil ??= new GUIStyle(GUI.skin.label) { fontSize = 26 };
        GUI.Label(new Rect(20, 70, 900, 40),
            Dil.T("kart_bilgi", Renkler.Isim(Renk), normalKart.Value, altinKart.Value),
            stil);
    }
}

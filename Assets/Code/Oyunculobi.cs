using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine.InputSystem;

// DECKORATE - Oyuncunun hazır durumu (Oyuncu prefab'ına eklenir)
public class OyuncuLobi : NetworkBehaviour
{
    public static readonly List<OyuncuLobi> Hepsi = new List<OyuncuLobi>();

    public NetworkVariable<bool> hazir = new NetworkVariable<bool>(false);

    public byte Renk => Renkler.OyuncuRengi(OwnerClientId);

    public override void OnNetworkSpawn() => Hepsi.Add(this);
    public override void OnNetworkDespawn() => Hepsi.Remove(this);

    void Update()
    {
        if (!IsOwner || OyunDurumu.Instance == null || OyunDurumu.Oynaniyor) return;

        var k = Keyboard.current;
        if (k != null && k.rKey.wasPressedThisFrame)
            HazirDegistirRpc();
    }

    [Rpc(SendTo.Server)]
    void HazirDegistirRpc()
    {
        if (OyunDurumu.Oynaniyor) return;
        hazir.Value = !hazir.Value;
    }
}
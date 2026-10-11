using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// DECKORATE - 3D hareket + oyuncu rengi + takip kamerası
public class OyuncuHareket : NetworkBehaviour
{
    [SerializeField] float hiz = 6f;
    [SerializeField] Vector3 kameraOfset = new Vector3(0f, 16f, -9f); // yukarıdan bakış

    Camera kamera;

    public override void OnNetworkSpawn()
    {
        var r = GetComponentInChildren<Renderer>();
        if (r != null) r.material.color = Renkler.Al(Renkler.OyuncuRengi(OwnerClientId));

        if (IsOwner) kamera = Camera.main;
    }

    void Update()
    {
        if (!IsOwner) return;
        if (OyunDurumu.GeriSayimda || OyunDurumu.Durdu) return; // geri sayımda ve duraklatmada herkes yerinde dursun

        var k = Keyboard.current;
        if (k == null) return;

        Vector3 yon = Vector3.zero;
        if (k.wKey.isPressed) yon.z += 1;
        if (k.sKey.isPressed) yon.z -= 1;
        if (k.aKey.isPressed) yon.x -= 1;
        if (k.dKey.isPressed) yon.x += 1;

        if (yon != Vector3.zero)
        {
            yon.Normalize();
            transform.position += yon * hiz * Time.deltaTime;
            transform.forward = yon;
        }
    }

    void LateUpdate()
    {
        if (!IsOwner || kamera == null) return;
        kamera.transform.position = transform.position + kameraOfset;
        kamera.transform.LookAt(transform.position);
    }
}
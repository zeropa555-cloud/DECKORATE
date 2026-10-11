using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// DECKORATE - 3D test hareketi + oyuncu rengi + takip kamerası
public class OyuncuHareket : NetworkBehaviour
{
    [SerializeField] float hiz = 6f;
    [SerializeField] Vector3 kameraOfset = new Vector3(0f, 10f, -8f);

    // Test renkleri: Kırmızı, Mavi, Yeşil, Sarı
    static readonly Color[] renkler =
    {
        new Color(0.9f, 0.2f, 0.2f),
        new Color(0.2f, 0.4f, 0.95f),
        new Color(0.2f, 0.8f, 0.3f),
        new Color(0.95f, 0.85f, 0.2f)
    };

    Camera kamera;

    public override void OnNetworkSpawn()
    {
        // Herkes her oyuncuyu kendi ID'sine göre aynı renge boyar
        var r = GetComponentInChildren<Renderer>();
        if (r != null) r.material.color = renkler[OwnerClientId % 4];

        if (IsOwner) kamera = Camera.main;
    }

    void Update()
    {
        if (!IsOwner) return; // sadece kendi karakterimi kontrol ederim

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
            transform.forward = yon; // gittiği yöne dönsün
        }
    }

    void LateUpdate()
    {
        if (!IsOwner || kamera == null) return;
        kamera.transform.position = transform.position + kameraOfset;
        kamera.transform.LookAt(transform.position);
    }
}
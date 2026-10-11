using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// DECKORATE - Oyun sahnesi: bilgi yazısı, ESC ile çıkış, bağlantı koparsa menüye dönüş
public class OyunYonetici : MonoBehaviour
{
    [SerializeField] TMP_Text bilgiText;
    [SerializeField] string menuSahnesi = "Menu";

    void Start()
    {
        var nm = NetworkManager.Singleton;

        // Oyun sahnesindeyken direkt Play'e basıldıysa menüye yönlendir
        if (nm == null || !nm.IsListening)
        {
            MenuyeDon();
            return;
        }

        bilgiText.text = nm.IsHost
            ? "Host IP: " + BaglantiMenusu.YerelIpBul() + "    (ESC: çık)"
            : "Bağlandın    (ESC: çık)";

        nm.OnClientDisconnectCallback += Koptu;
    }

    void Update()
    {
        var k = Keyboard.current;
        if (k != null && k.escapeKey.wasPressedThisFrame)
            MenuyeDon();
    }

    void Koptu(ulong id)
    {
        var nm = NetworkManager.Singleton;
        if (nm == null || nm.IsServer) return; // host için: biri çıktı, oyun devam
        MenuyeDon(); // client için: host gitti
    }

    void MenuyeDon()
    {
        var nm = NetworkManager.Singleton;
        if (nm != null)
        {
            nm.OnClientDisconnectCallback -= Koptu;
            nm.Shutdown();
            Destroy(nm.gameObject); // menüde yenisi var, çift olmasın
        }
        SceneManager.LoadScene(menuSahnesi);
    }

    void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientDisconnectCallback -= Koptu;
    }
}
// ============================================================================
// DECKORATE · Oyunyonetici.cs
// Mekanik: Oyun sahnesinde bağlantı koptuğunda ya da maç bittiğinde menüye dönüş.
// Neden:   Bağlantı kopunca oyuncu boş sahnede takılı kalmasın diye.
// ============================================================================

using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

// DECKORATE - Oyun sahnesi: menüye dönüş işleri
// ESC tuşu artık OyuncuLobi'de: bekleme odasında çıkış, oyunda durdurma oylaması
public class OyunYonetici : MonoBehaviour
{
    public static OyunYonetici Instance { get; private set; }

    [SerializeField] TMP_Text bilgiText;
    [SerializeField] string menuSahnesi = "Menu";

    void Awake() => Instance = this;

    void Start()
    {
        var nm = NetworkManager.Singleton;

        // Oyun sahnesindeyken direkt Play'e basıldıysa menüye yönlendir
        if (nm == null || !nm.IsListening)
        {
            MenuyeDon();
            return;
        }

        if (bilgiText != null) bilgiText.text = ""; // ESC ipucu artık OyunHUD'da (sağ üst)
        nm.OnClientDisconnectCallback += Koptu;
    }

    void Koptu(ulong id)
    {
        var nm = NetworkManager.Singleton;
        if (nm == null || nm.IsServer) return; // host için: biri çıktı, oyun devam
        MenuyeDon();                           // client için: host kapattı ya da bağlantı gitti
    }

    public void MenuyeDon()
    {
        BaglantiMenusu.OturumdanCik(); // online oyundaysak Unity oturumundan da çık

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
        if (Instance == this) Instance = null;
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientDisconnectCallback -= Koptu;
    }
}

using Unity.Netcode;
using UnityEngine;

public enum OyunAsamasi : byte { Bekleme, GeriSayim, Oynaniyor }

// DECKORATE - Bekleme odası: en az 2 oyuncu gelip herkes [R] ile hazır olunca
// 3-2-1 geri sayım başlar, sonra oyun başlar.
public class OyunDurumu : NetworkBehaviour
{
    public static OyunDurumu Instance { get; private set; }

    public const int MIN_OYUNCU = 2;
    public const int MAX_OYUNCU = 4;

    [SerializeField] int geriSayimSuresi = 3;

    public NetworkVariable<OyunAsamasi> asama = new NetworkVariable<OyunAsamasi>(OyunAsamasi.Bekleme);
    public NetworkVariable<int> kalan = new NetworkVariable<int>(0);

    public static bool Oynaniyor => Instance != null && Instance.asama.Value == OyunAsamasi.Oynaniyor;
    public static bool GeriSayimda => Instance != null && Instance.asama.Value == OyunAsamasi.GeriSayim;

    float sayac;
    float baslaYazisiBitis; // "BAŞLA!" yazısı kısa süre görünsün

    void Awake() => Instance = this;

    public override void OnNetworkSpawn()
    {
        asama.OnValueChanged += AsamaDegisti;
    }

    public override void OnNetworkDespawn()
    {
        asama.OnValueChanged -= AsamaDegisti;
    }

    public override void OnDestroy()
    {
        if (Instance == this) Instance = null;
        base.OnDestroy();
    }

    void AsamaDegisti(OyunAsamasi eski, OyunAsamasi yeni)
    {
        if (yeni == OyunAsamasi.Oynaniyor) baslaYazisiBitis = Time.time + 1.5f;
    }

    void Update()
    {
        if (!IsServer) return;

        switch (asama.Value)
        {
            case OyunAsamasi.Bekleme:
                if (HerkesHazir())
                {
                    kalan.Value = geriSayimSuresi;
                    sayac = 1f;
                    asama.Value = OyunAsamasi.GeriSayim;
                }
                break;

            case OyunAsamasi.GeriSayim:
                // Biri hazırı iptal ettiyse ya da çıktıysa beklemeye dön
                if (!HerkesHazir())
                {
                    asama.Value = OyunAsamasi.Bekleme;
                    break;
                }
                sayac -= Time.deltaTime;
                if (sayac <= 0f)
                {
                    sayac = 1f;
                    kalan.Value--;
                    if (kalan.Value <= 0) asama.Value = OyunAsamasi.Oynaniyor;
                }
                break;
        }
    }

    bool HerkesHazir()
    {
        var liste = NetworkManager.ConnectedClientsList;
        if (liste.Count < MIN_OYUNCU) return false;

        foreach (var c in liste)
        {
            if (c.PlayerObject == null) return false;
            var lobi = c.PlayerObject.GetComponent<OyuncuLobi>();
            if (lobi == null || !lobi.hazir.Value) return false;
        }
        return true;
    }

    // ---------------- Test arayüzü ----------------
    GUIStyle kutuStil, buyukStil;

    void OnGUI()
    {
        if (!IsSpawned) return;

        kutuStil ??= new GUIStyle(GUI.skin.box)
        {
            fontSize = 30, alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true
        };
        buyukStil ??= new GUIStyle(GUI.skin.label)
        {
            fontSize = 160, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold
        };

        var ekran = new Rect(0, 0, Screen.width, Screen.height);

        switch (asama.Value)
        {
            case OyunAsamasi.Bekleme:
                GUI.Box(new Rect(Screen.width / 2f - 350, Screen.height / 2f - 220, 700, 440), BeklemeYazisi(), kutuStil);
                break;

            case OyunAsamasi.GeriSayim:
                GUI.Label(ekran, kalan.Value.ToString(), buyukStil);
                break;

            case OyunAsamasi.Oynaniyor:
                if (Time.time < baslaYazisiBitis) GUI.Label(ekran, "BAŞLA!", buyukStil);
                break;
        }
    }

    string BeklemeYazisi()
    {
        var oyuncular = OyuncuLobi.Hepsi;
        oyuncular.Sort((a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));

        string yazi = $"<b>OYUNCULAR BEKLENİYOR  ({oyuncular.Count}/{MAX_OYUNCU})</b>\n\n";

        OyuncuLobi ben = null;
        foreach (var o in oyuncular)
        {
            string renkHex = ColorUtility.ToHtmlStringRGB(Renkler.Al(o.Renk));
            string durum = o.hazir.Value ? "<color=#5f5>HAZIR</color>" : "<color=#aaa>bekliyor</color>";
            string senMi = o.IsOwner ? "  (sen)" : "";
            yazi += $"<color=#{renkHex}>■</color> {Renkler.Isim(o.Renk)}{senMi}  —  {durum}\n";
            if (o.IsOwner) ben = o;
        }

        yazi += "\n";
        if (oyuncular.Count < MIN_OYUNCU)
            yazi += $"En az {MIN_OYUNCU} oyuncu gerekli\n";

        if (ben != null)
            yazi += ben.hazir.Value ? "[R] Hazırı iptal et" : "[R] Hazır ol";

        return yazi;
    }
}
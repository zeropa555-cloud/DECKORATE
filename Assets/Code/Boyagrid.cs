using Unity.Netcode;
using UnityEngine;

// DECKORATE - Kare kare boyanan savaş alanı
// Karoların kime ait olduğu sunucuda tutulur, herkese otomatik senkronlanır.
public class BoyaGrid : NetworkBehaviour
{
    public static BoyaGrid Instance { get; private set; }

    [SerializeField] int genislik = 20;
    [SerializeField] int yukseklik = 30;
    [SerializeField] float hucreBoyutu = 1f;

    [Tooltip("Boş bırakılırsa URP/Lit ile otomatik oluşturulur. İstersen ZeminMat gibi bir materyal sürükle.")]
    [SerializeField] Material karoMateryali;

    NetworkList<byte> hucreler;
    Renderer[] karolar;

    void Awake()
    {
        Instance = this;
        hucreler = new NetworkList<byte>();
        KarolariOlustur();
    }

    // Build'de mor (pembe) görünmesin diye karolara URP uyumlu materyal veriyoruz.
    // CreatePrimitive'in kendi materyali eski "Standard" shader'ı kullanıyor, URP build'inde o yok -> mor çıkar.
    Material KaroMateryali()
    {
        if (karoMateryali != null) return karoMateryali;

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (shader == null) shader = Shader.Find("Standard"); // URP yoksa (Built-in proje)

        karoMateryali = new Material(shader) { name = "KaroMateryali (otomatik)" };
        return karoMateryali;
    }

    void KarolariOlustur()
    {
        var materyal = KaroMateryali();
        karolar = new Renderer[genislik * yukseklik];
        Vector3 bas = Baslangic();

        for (int z = 0; z < yukseklik; z++)
        for (int x = 0; x < genislik; x++)
        {
            var karo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(karo.GetComponent<Collider>()); // fiziğe gerek yok
            karo.name = $"Karo_{x}_{z}";
            karo.transform.SetParent(transform, false);
            karo.transform.position = bas + new Vector3(x * hucreBoyutu, -0.1f, z * hucreBoyutu);
            karo.transform.localScale = new Vector3(hucreBoyutu * 0.94f, 0.2f, hucreBoyutu * 0.94f);

            var r = karo.GetComponent<Renderer>();
            r.sharedMaterial = materyal;
            r.material.color = Renkler.Al(Renkler.BOS);
            karolar[x + z * genislik] = r;
        }
    }

    Vector3 Baslangic() => transform.position + new Vector3(
        -(genislik - 1) * hucreBoyutu / 2f, 0f, -(yukseklik - 1) * hucreBoyutu / 2f);

    public override void OnNetworkSpawn()
    {
        if (IsServer && hucreler.Count == 0)
            for (int i = 0; i < karolar.Length; i++) hucreler.Add(Renkler.BOS);

        hucreler.OnListChanged += Degisti;
        TumunuYenile(); // sonradan katılan herkes mevcut boyayı görsün
    }

    public override void OnNetworkDespawn()
    {
        hucreler.OnListChanged -= Degisti;
    }

    void Degisti(NetworkListEvent<byte> e)
    {
        if (e.Type == NetworkListEvent<byte>.EventType.Value ||
            e.Type == NetworkListEvent<byte>.EventType.Add)
            KaroyuBoya(e.Index, e.Value);
        else
            TumunuYenile();
    }

    void TumunuYenile()
    {
        for (int i = 0; i < hucreler.Count && i < karolar.Length; i++)
            KaroyuBoya(i, hucreler[i]);
    }

    void KaroyuBoya(int i, byte renk)
    {
        if (i >= 0 && i < karolar.Length)
            karolar[i].material.color = Renkler.Al(renk);
    }

    // SADECE SUNUCU çağırır: merkezin etrafındaki karoları boyar
    // yaricap 1 = 3x3, yaricap 2 = 5x5
    public void Boya(Vector3 merkez, int yaricap, byte renk)
    {
        if (!IsServer) return;

        Vector3 bas = Baslangic();
        int cx = Mathf.RoundToInt((merkez.x - bas.x) / hucreBoyutu);
        int cz = Mathf.RoundToInt((merkez.z - bas.z) / hucreBoyutu);

        for (int dz = -yaricap; dz <= yaricap; dz++)
        for (int dx = -yaricap; dx <= yaricap; dx++)
        {
            int x = cx + dx, z = cz + dz;
            if (x < 0 || x >= genislik || z < 0 || z >= yukseklik) continue;

            int i = x + z * genislik;
            if (hucreler[i] != renk) hucreler[i] = renk;
        }
    }

    public int ToplamKaro => genislik * yukseklik;

    public int Say(byte renk)
    {
        int n = 0;
        for (int i = 0; i < hucreler.Count; i++)
            if (hucreler[i] == renk) n++;
        return n;
    }

    // Test için sağ üstte yüzdeleri göster
    GUIStyle stil;
    void OnGUI()
    {
        if (!IsSpawned || !OyunDurumu.Oynaniyor) return;
        stil ??= new GUIStyle(GUI.skin.label) { fontSize = 26, alignment = TextAnchor.UpperRight };

        string yazi = "";
        for (byte r = 1; r <= 4; r++)
        {
            int n = Say(r);
            if (n > 0) yazi += $"{Renkler.Isim(r)}: {Dil.Yuzde(n * 100 / karolar.Length)}\n";
        }
        GUI.Label(new Rect(Screen.width - 420, 20, 400, 200), yazi, stil);
    }
}

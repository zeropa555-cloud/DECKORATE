// ============================================================================
// DECKORATE · BlokKontrol.cs
// Mekanik: Blok Savaşı girdisi: [1-3] kart seç, [R]/sağ tık döndür, sol tık tahtaya koy; tahtada
//          önizleme gösterir.
// Neden:   Parçanın nereye düşeceğini koymadan önce görmek hatayı azaltır ve modun öğrenilmesini
//          kolaylaştırır.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// DECKORATE - Blok Savaşı girdisi ve tahtadaki önizleme (OyunHUD kendisi ekler)
// [1] [2] [3] ya da karta tıkla: kart seç
// [R] / sağ tık / fare tekerleği: parçayı döndür
// Sol tık: parçayı tahtaya koy
public class BlokKontrol : MonoBehaviour
{
    public static int SeciliEl { get; set; }
    public static int Donus { get; private set; }

    OyuncuKartlar ben;
    readonly List<Transform> onizleme = new List<Transform>();
    readonly List<Material> onizlemeMat = new List<Material>();

    void Update()
    {
        var grid = BoyaGrid.Instance;
        bool aktif = OyunDurumu.BlokModu && OyunDurumu.Oynaniyor && grid != null;
        if (!aktif) { Gizle(0); return; }

        if (ben == null)
        {
            var nm = Unity.Netcode.NetworkManager.Singleton;
            var obj = nm != null ? nm.LocalClient?.PlayerObject : null;
            if (obj != null) ben = obj.GetComponent<OyuncuKartlar>();
            if (ben == null) return;
        }
        if (ben.el.Count < 4) return;

        // ---- Kart seçme ve döndürme ----
        var k = Keyboard.current;
        var m = Mouse.current;
        if (k != null)
        {
            if (k.digit1Key.wasPressedThisFrame) KartSec(0);
            if (k.digit2Key.wasPressedThisFrame) KartSec(1);
            if (k.digit3Key.wasPressedThisFrame) KartSec(2);
            if (k.rKey.wasPressedThisFrame) Dondur(1);
        }
        if (m != null)
        {
            if (m.rightButton.wasPressedThisFrame) Dondur(1);
            float teker = m.scroll.ReadValue().y;
            if (teker > 0.1f) Dondur(1);
            else if (teker < -0.1f) Dondur(-1);
        }

        // ---- Farenin altındaki kare ----
        var kamera = Camera.main;
        if (m == null || kamera == null) { Gizle(0); return; }

        var isin = kamera.ScreenPointToRay(m.position.ReadValue());
        if (!new Plane(Vector3.up, Vector3.zero).Raycast(isin, out float uzaklik) ||
            !grid.DunyadanHucre(isin.GetPoint(uzaklik), out int x, out int z))
        {
            Gizle(0);
            return;
        }

        byte tur = ben.el[SeciliEl];
        var parca = BlokParcalari.Al(tur);
        var hucreler = BlokParcalari.Hucreler(tur, Donus, x, z);
        bool yerUygun = grid.KonabilirMi(hucreler, ben.Renk, parca.ozel);
        bool enerjiYeter = ben.enerji.Value >= parca.maliyet;
        bool gecerli = yerUygun && enerjiYeter;

        OnizlemeGoster(grid, hucreler, parca.OzelMi ? BlokParcalari.OzelRenk(parca.ozel) : Renkler.Al(ben.Renk), gecerli);

        // ---- Koy ----
        bool uiUstunde = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (m.leftButton.wasPressedThisFrame && !uiUstunde)
        {
            if (gecerli) ben.ParcaKoyRpc((byte)SeciliEl, (short)x, (short)z, (byte)(Donus & 3));
            else ArayuzSesi.Cal(ArayuzSesi.Tur.Kapa); // olmaz sesi
        }
    }

    public static void KartSec(int i)
    {
        if (SeciliEl == i) return;
        SeciliEl = Mathf.Clamp(i, 0, 2);
        ArayuzSesi.Cal(ArayuzSesi.Tur.Tik);
    }

    static void Dondur(int yon)
    {
        Donus = (Donus + yon + 4) & 3;
        ArayuzSesi.Cal(ArayuzSesi.Tur.Ustune);
    }

    // Tahtanın üzerinde yüzen yarı saydam görünümlü küpler: parça nereye gelecek
    void OnizlemeGoster(BoyaGrid grid, List<Vector2Int> hucreler, Color temel, bool gecerli)
    {
        while (onizleme.Count < hucreler.Count)
        {
            var kup = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(kup.GetComponent<Collider>());
            kup.name = "BlokOnizleme";
            var r = kup.GetComponent<Renderer>();
            r.sharedMaterial = grid.KaroMateryaliAl(); // build'de mor çıkmasın
            onizlemeMat.Add(r.material);
            onizleme.Add(kup.transform);
        }

        Color c = gecerli ? Color.Lerp(temel, Color.white, 0.35f) : new Color(0.35f, 0.35f, 0.4f);
        float zipla = 0.35f + Mathf.Sin(Time.time * 6f) * 0.06f;
        float h = grid.HucreBoyutu;

        for (int i = 0; i < onizleme.Count; i++)
        {
            bool goster = i < hucreler.Count && grid.IcindeMi(hucreler[i].x, hucreler[i].y);
            onizleme[i].gameObject.SetActive(goster);
            if (!goster) continue;

            onizleme[i].position = grid.HucreDunya(hucreler[i].x, hucreler[i].y) + Vector3.up * zipla;
            onizleme[i].localScale = new Vector3(h * 0.82f, 0.14f, h * 0.82f);
            onizlemeMat[i].color = c;
        }
    }

    void Gizle(int baslangic)
    {
        for (int i = baslangic; i < onizleme.Count; i++)
            if (onizleme[i] != null) onizleme[i].gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        foreach (var t in onizleme) if (t != null) Destroy(t.gameObject);
    }
}

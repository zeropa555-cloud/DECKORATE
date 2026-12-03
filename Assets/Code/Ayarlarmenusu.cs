// ============================================================================
// DECKORATE · Ayarlarmenusu.cs
// Mekanik: Ayarlar paneli: dil (TR/EN/RU), ekran modu, çözünürlük, ses seviyeleri.
// Neden:   Farklı bilgisayarlarda düzgün çalışması ve oyuncunun kendi tercihini yapabilmesi için.
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// DECKORATE - Ayarlar paneli (AyarlarPaneli objesine eklenir)
// Dil (TR / EN / RU), ekran modu, çözünürlük, ses seviyeleri
public class AyarlarMenusu : MonoBehaviour
{
    [Header("Dil")]
    [SerializeField] Image[] dilButonlari;          // 0 = Türkçe, 1 = English, 2 = Русский

    [Header("Ekran")]
    [SerializeField] TMP_Text ekranModuYazi;
    [SerializeField] TMP_Text cozunurlukYazi;

    [Header("Ses")]
    [SerializeField] Slider anaSesSlider;
    [SerializeField] Slider muzikSlider;
    [SerializeField] Slider efektSlider;
    [SerializeField] TMP_Text anaSesYuzde;
    [SerializeField] TMP_Text muzikYuzde;
    [SerializeField] TMP_Text efektYuzde;

    static readonly Color SeciliRenk = new Color(0.20f, 0.70f, 0.35f);
    static readonly Color NormalRenk = new Color(0.22f, 0.27f, 0.45f);

    List<Vector2Int> cozunurlukler;
    int seciliCozunurluk;
    bool tamEkran;

    void Awake()
    {
        anaSesSlider.onValueChanged.AddListener(v => { Ayarlar.AnaSesAyarla(v); Yuzde(anaSesYuzde, v); });
        muzikSlider.onValueChanged.AddListener(v => { Ayarlar.MuzikAyarla(v); Yuzde(muzikYuzde, v); });
        efektSlider.onValueChanged.AddListener(v => { Ayarlar.EfektAyarla(v); Yuzde(efektYuzde, v); });
    }

    void OnEnable() => Dil.Degisti += Yenile;
    void OnDisable() => Dil.Degisti -= Yenile;

    // ---------------- Butonlardan çağrılanlar ----------------
    public void Ac()
    {
        ArayuzSesi.Cal(ArayuzSesi.Tur.Ac);
        gameObject.SetActive(true);
        CozunurlukleriHazirla();
        tamEkran = Screen.fullScreenMode != FullScreenMode.Windowed;

        anaSesSlider.SetValueWithoutNotify(Ayarlar.AnaSes);
        muzikSlider.SetValueWithoutNotify(Ayarlar.MuzikSesi);
        efektSlider.SetValueWithoutNotify(Ayarlar.EfektSesi);
        Yenile();
    }

    public void Kapat()
    {
        ArayuzSesi.Cal(ArayuzSesi.Tur.Kapa);
        Ayarlar.Kaydet();
        gameObject.SetActive(false);
    }

    public void DilSec(int dil) => Dil.Ayarla((DilSecimi)dil); // Yenile, Dil.Degisti ile gelir

    public void EkranModuDegistir()
    {
        tamEkran = !tamEkran;
        CozunurluguUygula();
    }

    public void CozunurlukSonraki() => CozunurlukKaydir(+1);
    public void CozunurlukOnceki() => CozunurlukKaydir(-1);

    public void OyundanCik()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------------- İç işler ----------------
    void Yenile()
    {
        for (int i = 0; i < dilButonlari.Length; i++)
            if (dilButonlari[i] != null)
                dilButonlari[i].color = (int)Dil.Aktif == i ? SeciliRenk : NormalRenk;

        if (ekranModuYazi != null) ekranModuYazi.text = Dil.T(tamEkran ? "tam_ekran" : "pencere");

        if (cozunurlukYazi != null && cozunurlukler != null && cozunurlukler.Count > 0)
        {
            var c = cozunurlukler[seciliCozunurluk];
            cozunurlukYazi.text = $"{c.x} × {c.y}";
        }

        Yuzde(anaSesYuzde, anaSesSlider.value);
        Yuzde(muzikYuzde, muzikSlider.value);
        Yuzde(efektYuzde, efektSlider.value);
    }

    void CozunurlukleriHazirla()
    {
        // Ekranın desteklediği çözünürlükler (aynı boyutun farklı Hz'leri tek sayılır)
        cozunurlukler = Screen.resolutions
            .Select(r => new Vector2Int(r.width, r.height))
            .Where(r => r.x >= 1024 && r.y >= 576)
            .Distinct()
            .OrderBy(r => r.x * r.y)
            .ToList();

        var simdiki = new Vector2Int(Screen.width, Screen.height);
        if (!cozunurlukler.Contains(simdiki)) cozunurlukler.Add(simdiki);
        cozunurlukler = cozunurlukler.OrderBy(r => r.x * r.y).ToList();
        seciliCozunurluk = cozunurlukler.IndexOf(simdiki);
    }

    void CozunurlukKaydir(int yon)
    {
        if (cozunurlukler == null || cozunurlukler.Count == 0) return;
        seciliCozunurluk = (seciliCozunurluk + yon + cozunurlukler.Count) % cozunurlukler.Count;
        CozunurluguUygula();
    }

    void CozunurluguUygula()
    {
        var c = cozunurlukler[seciliCozunurluk];
        // Not: Editörde çalışmaz, build'de çalışır. Unity bu ayarı kendisi de hatırlar.
        Screen.SetResolution(c.x, c.y, tamEkran ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        Yenile();
    }

    static void Yuzde(TMP_Text yazi, float deger)
    {
        if (yazi != null) yazi.text = Dil.Yuzde(Mathf.RoundToInt(deger * 100f));
    }
}

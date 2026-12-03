// ============================================================================
// DECKORATE · OdaKurulumPaneli.cs
// Mekanik: Oda kurmadan önce açılan 'Oyun Modu' paneli: mod ve takım seçilir, KUR ile oda kurulur.
// Neden:   Host'un maçın kurallarını oda açılmadan belirlemesi için.
// ============================================================================

using TMPro;
using UnityEngine;
using UnityEngine.UI;

// DECKORATE - Oda kurmadan önce açılan "Oyun Modu" paneli (OdaKurulumPaneli objesine eklenir)
// ODA KUR (online) ya da HOST (LAN) butonuna basınca açılır, mod seçilir, KUR ile oda kurulur.
public class OdaKurulumPaneli : MonoBehaviour
{
    [SerializeField] BaglantiMenusu menu;
    [SerializeField] Image herkesTekButon;
    [SerializeField] Image takimButon;
    [SerializeField] Image blokButon;
    [SerializeField] Image blokAlanButon;
    [SerializeField] Image partiButon;
    [SerializeField] Image blokTakimButon;      // blok modlarında: HERKES TEK / 2v2 TAKIM
    [SerializeField] TMP_Text blokTakimYazi;
    [SerializeField] TMP_Text baglantiTuruYazi; // "ONLINE" / "LAN"

    static readonly Color SeciliRenk = new Color(0.20f, 0.62f, 0.38f);
    static readonly Color NormalRenk = new Color(0.20f, 0.25f, 0.43f);

    bool online;

    void OnEnable() => Dil.Degisti += Yenile;
    void OnDisable() => Dil.Degisti -= Yenile;

    // ---------------- Butonlardan çağrılanlar ----------------
    public void AcOnline() { online = true; Ac(); }
    public void AcLan() { online = false; Ac(); }

    public void ModSec(int mod)
    {
        ModAyari.Secili = (OyunModu)mod;
        Yenile();
    }

    public void BlokTakimDegistir()
    {
        ModAyari.BlokTakim = !ModAyari.BlokTakim;
        ArayuzSesi.Cal(ArayuzSesi.Tur.Tik);
        Yenile();
    }

    public void Kur()
    {
        gameObject.SetActive(false);
        if (online) menu.OnlineOdaKur();
        else menu.HostOl();
    }

    public void Kapat()
    {
        ArayuzSesi.Cal(ArayuzSesi.Tur.Kapa);
        gameObject.SetActive(false);
    }

    // ---------------- İç işler ----------------
    void Ac()
    {
        ArayuzSesi.Cal(ArayuzSesi.Tur.Ac);
        gameObject.SetActive(true);
        Yenile();
    }

    void Yenile()
    {
        var secili = ModAyari.Secili;
        if (herkesTekButon != null) herkesTekButon.color = secili == OyunModu.HerkesTek ? SeciliRenk : NormalRenk;
        if (takimButon != null) takimButon.color = secili == OyunModu.Takim2v2 ? SeciliRenk : NormalRenk;
        if (blokButon != null) blokButon.color = secili == OyunModu.BlokSavasi ? SeciliRenk : NormalRenk;
        if (blokAlanButon != null) blokAlanButon.color = secili == OyunModu.BlokAlan ? SeciliRenk : NormalRenk;
        if (partiButon != null) partiButon.color = secili == OyunModu.Parti ? new Color(0.80f, 0.55f, 0.10f) : new Color(0.38f, 0.30f, 0.14f);
        if (blokTakimButon != null)
        {
            bool blok = ModAyari.BlokMu(secili);
            blokTakimButon.gameObject.SetActive(blok); // sadece blok modlarında anlamlı
            blokTakimButon.color = ModAyari.BlokTakim ? new Color(0.55f, 0.30f, 0.85f) : NormalRenk;
            if (blokTakimYazi != null)
                blokTakimYazi.text = Dil.T(ModAyari.BlokTakim ? "blok_oyuncu_2v2" : "blok_oyuncu_tek");
        }
        if (baglantiTuruYazi != null) baglantiTuruYazi.text = Dil.T(online ? "online_baslik" : "lan_baslik");
    }
}

// ============================================================================
// DECKORATE · DeckorateMenuKurucu.cs
// Mekanik: Editör aracı: menü sahnesini (arka plan, renkli başlık, isim kutusu, mod kartları,
//          ayarlar, NetworkManager, EventSystem) otomatik kurar.
// Neden:   Menüyü her değişiklikte elle yeniden kurmamak ve tüm takımda aynı sahneyi garanti etmek
//          için.
// ============================================================================

#if UNITY_EDITOR
using System.Linq;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// DECKORATE - Menü sahnesini otomatik kuran editör aracı
// Bu dosya MUTLAKA adı "Editor" olan bir klasörde olmalı (ör. Assets/Code/Editor/)
// Kullanım: Menu sahnesini aç -> üst menüden DECKORATE -> Menü Sahnesini Kur
public static class DeckorateMenuKurucu
{
    static readonly Color ArkaPlanRengi = new Color(0.06f, 0.08f, 0.18f);
    static readonly Color KartRengi     = new Color(0.11f, 0.14f, 0.28f);
    static readonly Color SoluYazi      = new Color(0.60f, 0.65f, 0.80f);
    static readonly Color Yesil         = new Color(0.20f, 0.70f, 0.35f);
    static readonly Color Mavi          = new Color(0.20f, 0.45f, 0.90f);
    static readonly Color Turuncu       = new Color(0.95f, 0.55f, 0.15f);
    static readonly Color BilgiRengi    = new Color(1.00f, 0.85f, 0.40f);

    static TMP_DefaultControls.Resources kaynak;
    static int uiLayer;

    [MenuItem("DECKORATE/Menü Sahnesini Kur")]
    static void Kur()
    {
        var sahne = EditorSceneManager.GetActiveScene();

        if (sahne.name != "Menu" &&
            !EditorUtility.DisplayDialog("DECKORATE",
                $"Açık sahne '{sahne.name}'. Menü normalde 'Menu' sahnesine kurulur.\nYine de devam edilsin mi?",
                "Devam", "İptal"))
            return;

        if (!EditorUtility.DisplayDialog("DECKORATE",
                "Sahnedeki eski menü arayüzü silinip yenisi kurulacak.\n(Beğenmezsen Ctrl+Z ile geri alabilirsin)",
                "Kur", "İptal"))
            return;

        Undo.SetCurrentGroupName("DECKORATE Menü Kur");
        int undoGrubu = Undo.GetCurrentGroup();

        kaynak = Kaynaklar();
        uiLayer = LayerMask.NameToLayer("UI");

        EskiArayuzuSil(sahne);
        NetworkManagerHazirla();
        EventSystemHazirla();
        var menu = MenuScriptiHazirla();
        MuzikHazirla(menu.gameObject);

        // ================= CANVAS =================
        var canvasGo = new GameObject("MenuCanvas", typeof(RectTransform), typeof(Canvas),
                                      typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGo, "Menu Canvas");
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var kok = canvasGo.transform;

        // Tam ekran arka plan
        var arka = Kutu("ArkaPlan", kok, Vector2.zero, Vector2.zero, ArkaPlanRengi, null);
        var art = arka.rectTransform;
        art.anchorMin = Vector2.zero;
        art.anchorMax = Vector2.one;
        art.sizeDelta = Vector2.zero;
        arka.raycastTarget = false;

        // Başlık: her harf bir oyuncu renginde
        Yazi("Baslik", kok, RenkliBaslik("DECKORATE"), 150, new Vector2(0, 360), new Vector2(1400, 200), Color.white, true);
        Yazi("Slogan", kok, "@slogan", 36, new Vector2(0, 262), new Vector2(1200, 56), SoluYazi);

        // İsim: oyuncu kendi ismini yazar, oyunda herkes onu görür
        Yazi("IsimEtiket", kok, "@isim", 30, new Vector2(-265, 192), new Vector2(200, 60), Color.white, true);
        var isimInput = Girdi("IsimInput", kok, "@isim_ipucu", new Vector2(40, 192), new Vector2(420, 62), ortala: true);
        isimInput.characterLimit = Profil.MAX_UZUNLUK;
        Undo.AddComponent<IsimKutusu>(isimInput.gameObject);

        // ================= ONLINE KARTI =================
        var online = Kutu("OnlineKart", kok, new Vector2(-330, -105), new Vector2(600, 500), KartRengi, kaynak.standard).transform;
        Yazi("OnlineBaslik", online, "@online_baslik", 44, new Vector2(0, 200), new Vector2(560, 60), Color.white, true);
        Yazi("OnlineAlt", online, "@online_alt", 26, new Vector2(0, 158), new Vector2(560, 40), SoluYazi);

        // Oda kur: ad + açık/özel + kur
        var odaAdiInput = Girdi("OdaAdiInput", online, "@oda_adi_ipucu", new Vector2(0, 92), new Vector2(520, 70));
        odaAdiInput.characterLimit = 24;
        var odaTuruBtn = Buton("OdaTuruButon", online, "AÇIK ODA", new Vector2(-135, 8), new Vector2(250, 72),
                               new Color(0.20f, 0.62f, 0.75f));
        var onlineKurBtn = Buton("OnlineKurButon", online, "@oda_kur", new Vector2(135, 8), new Vector2(250, 72), Yesil);

        // Ayırıcı çizgi
        Kutu("Ayirici", online, new Vector2(0, -50), new Vector2(520, 2), new Color(1f, 1f, 1f, 0.12f), null).raycastTarget = false;

        // Katıl: kodla ya da listeden
        var kodInput = Girdi("KodInput", online, "@kod", new Vector2(-90, -110), new Vector2(340, 70),
                             ortala: true, harfAraligi: 12f);
        kodInput.characterLimit = 12;
        kodInput.characterValidation = TMP_InputField.CharacterValidation.Alphanumeric;
        var kodKatilBtn = Buton("KodlaKatilButon", online, "@katil", new Vector2(175, -110), new Vector2(170, 70), Mavi);
        var odalarBtn = Buton("AcikOdalarButon", online, "@acik_odalari_gor", new Vector2(0, -195), new Vector2(520, 70),
                              new Color(0.45f, 0.35f, 0.85f));

        // ================= LAN KARTI =================
        var lan = Kutu("LanKart", kok, new Vector2(330, -105), new Vector2(600, 500), KartRengi, kaynak.standard).transform;
        Yazi("LanBaslik", lan, "LAN", 44, new Vector2(0, 200), new Vector2(560, 60), Color.white, true);
        Yazi("LanAlt", lan, "@lan_alt", 26, new Vector2(0, 158), new Vector2(560, 40), SoluYazi);
        var ipInput = Girdi("IpInput", lan, "@host_ip_ipucu", new Vector2(0, 60), new Vector2(520, 75));
        var hostBtn = Buton("HostButon", lan, "@host", new Vector2(-133, -50), new Vector2(255, 80), Turuncu);
        var lanKatilBtn = Buton("KatilButon", lan, "@katil", new Vector2(133, -50), new Vector2(255, 80), Mavi);
        Yazi("LanIpucu", lan, "@lan_ipucu", 22, new Vector2(0, -160), new Vector2(560, 40),
             new Color(0.45f, 0.5f, 0.68f));

        // ================= ALT KISIM =================
        var bilgi = Yazi("BilgiText", kok, "", 32, new Vector2(0, -395), new Vector2(1400, 60), BilgiRengi);
        Yazi("Altbilgi", kok, "@altbilgi", 22,
             new Vector2(0, -495), new Vector2(1400, 40), new Color(0.4f, 0.45f, 0.6f));

        // ================= AÇIK ODALAR PANELİ (en üstte, başta kapalı) =================
        var panelArka = Kutu("OdaPaneli", kok, Vector2.zero, Vector2.zero, new Color(0.03f, 0.04f, 0.10f, 0.92f), null);
        var prt = panelArka.rectTransform;
        prt.anchorMin = Vector2.zero;
        prt.anchorMax = Vector2.one;
        prt.sizeDelta = Vector2.zero; // tam ekran: arkadaki butonlara tıklanmasın

        var panelKutu = Kutu("PanelKutu", prt, Vector2.zero, new Vector2(900, 720), KartRengi, kaynak.standard).transform;
        Yazi("PanelBaslik", panelKutu, "@acik_odalar", 48, new Vector2(0, 305), new Vector2(860, 70), Color.white, true);

        var listeGo = new GameObject("ListeIcerik", typeof(RectTransform), typeof(VerticalLayoutGroup));
        var liste = Yerlestir(listeGo, panelKutu, new Vector2(0, 15), new Vector2(820, 470));
        var duzen = listeGo.GetComponent<VerticalLayoutGroup>();
        duzen.spacing = 12f;
        duzen.childAlignment = TextAnchor.UpperCenter;
        duzen.childControlWidth = true;
        duzen.childControlHeight = true;
        duzen.childForceExpandWidth = true;
        duzen.childForceExpandHeight = false;

        var durum = Yazi("DurumText", panelKutu, "@odalar_yukleniyor", 30, new Vector2(0, 15), new Vector2(820, 200), SoluYazi);
        var yenileBtn = Buton("YenileButon", panelKutu, "@yenile", new Vector2(-135, -295), new Vector2(250, 75), Mavi);
        var geriBtn = Buton("GeriButon", panelKutu, "@geri", new Vector2(135, -295), new Vector2(250, 75),
                            new Color(0.35f, 0.38f, 0.50f));

        var odaListesi = Undo.AddComponent<OdaListesi>(panelArka.gameObject);
        var soListe = new SerializedObject(odaListesi);
        soListe.FindProperty("menu").objectReferenceValue = menu;
        soListe.FindProperty("listeIcerik").objectReferenceValue = liste;
        soListe.FindProperty("durumText").objectReferenceValue = durum;
        soListe.ApplyModifiedProperties();

        // ================= KÖŞE BUTONLARI =================
        var ayarlarBtn = Buton("AyarlarButon", kok, "@ayarlar", Vector2.zero, new Vector2(260, 66), new Color(0.30f, 0.34f, 0.55f));
        KoseyeSabitle(ayarlarBtn, new Vector2(1, 1), new Vector2(-40, -40));
        var cikisBtn = Buton("CikisButon", kok, "@cikis", Vector2.zero, new Vector2(200, 66), new Color(0.75f, 0.25f, 0.28f));
        KoseyeSabitle(cikisBtn, new Vector2(0, 1), new Vector2(40, -40));

        // ================= AYARLAR PANELİ (en üstte, başta kapalı) =================
        var ayarArka = Kutu("AyarlarPaneli", kok, Vector2.zero, Vector2.zero, new Color(0.03f, 0.04f, 0.10f, 0.92f), null);
        var aart = ayarArka.rectTransform;
        aart.anchorMin = Vector2.zero;
        aart.anchorMax = Vector2.one;
        aart.sizeDelta = Vector2.zero;

        var ayarKutu = Kutu("AyarKutu", aart, Vector2.zero, new Vector2(920, 780), KartRengi, kaynak.standard).transform;
        Yazi("AyarBaslik", ayarKutu, "@ayarlar", 48, new Vector2(0, 330), new Vector2(860, 70), Color.white, true);

        // Dil
        Yazi("DilBaslik", ayarKutu, "@dil", 30, new Vector2(0, 250), new Vector2(860, 44), SoluYazi, true);
        var trBtn = Buton("DilTR", ayarKutu, "TÜRKÇE", new Vector2(-285, 190), new Vector2(260, 70), Yesil);
        var enBtn = Buton("DilEN", ayarKutu, "ENGLISH", new Vector2(0, 190), new Vector2(260, 70), Yesil);
        var ruBtn = Buton("DilRU", ayarKutu, "РУССКИЙ", new Vector2(285, 190), new Vector2(260, 70), Yesil);

        // Ekran
        Yazi("EkranBaslik", ayarKutu, "@ekran", 30, new Vector2(0, 110), new Vector2(860, 44), SoluYazi, true);
        // Yazısını AyarlarMenusu yönetiyor (tam ekran / pencere), o yüzden "@" yok
        var ekranModBtn = Buton("EkranModuButon", ayarKutu, Dil.T("tam_ekran"), new Vector2(-220, 50), new Vector2(360, 70), Mavi);
        var oncekiBtn = Buton("CozunurlukOnceki", ayarKutu, "<", new Vector2(60, 50), new Vector2(70, 70), new Color(0.22f, 0.27f, 0.45f));
        var cozYazi = Yazi("CozunurlukYazi", ayarKutu, "1920 × 1080", 30, new Vector2(205, 50), new Vector2(210, 70), Color.white, true);
        var sonrakiBtn = Buton("CozunurlukSonraki", ayarKutu, ">", new Vector2(350, 50), new Vector2(70, 70), new Color(0.22f, 0.27f, 0.45f));

        // Ses
        Yazi("SesBaslik", ayarKutu, "@ses", 30, new Vector2(0, -30), new Vector2(860, 44), SoluYazi, true);
        Slider SesSatiri(string ad, string anahtar, float y, out TMP_Text yuzde)
        {
            var etiket = Yazi(ad + "Etiket", ayarKutu, anahtar, 28, new Vector2(-300, y), new Vector2(220, 50), Color.white);
            etiket.alignment = TextAlignmentOptions.MidlineLeft;
            var s = Kaydirici(ad + "Slider", ayarKutu, new Vector2(40, y), new Vector2(420, 28));
            yuzde = Yazi(ad + "Yuzde", ayarKutu, "100%", 28, new Vector2(330, y), new Vector2(120, 50), BilgiRengi, true);
            return s;
        }
        var anaSes = SesSatiri("AnaSes", "@ana_ses", -90, out var anaYuzde);
        var muzik = SesSatiri("Muzik", "@muzik", -155, out var muzikYuzde);
        var efekt = SesSatiri("Efekt", "@efektler", -220, out var efektYuzde);

        var ayarGeriBtn = Buton("AyarGeriButon", ayarKutu, "@geri", new Vector2(0, -320), new Vector2(300, 75), new Color(0.35f, 0.38f, 0.50f));

        var ayarlar = Undo.AddComponent<AyarlarMenusu>(ayarArka.gameObject);
        var soAyar = new SerializedObject(ayarlar);
        var dilDizi = soAyar.FindProperty("dilButonlari");
        dilDizi.arraySize = 3;
        dilDizi.GetArrayElementAtIndex(0).objectReferenceValue = trBtn.GetComponent<Image>();
        dilDizi.GetArrayElementAtIndex(1).objectReferenceValue = enBtn.GetComponent<Image>();
        dilDizi.GetArrayElementAtIndex(2).objectReferenceValue = ruBtn.GetComponent<Image>();
        soAyar.FindProperty("ekranModuYazi").objectReferenceValue = ekranModBtn.GetComponentInChildren<TMP_Text>();
        soAyar.FindProperty("cozunurlukYazi").objectReferenceValue = cozYazi;
        soAyar.FindProperty("anaSesSlider").objectReferenceValue = anaSes;
        soAyar.FindProperty("muzikSlider").objectReferenceValue = muzik;
        soAyar.FindProperty("efektSlider").objectReferenceValue = efekt;
        soAyar.FindProperty("anaSesYuzde").objectReferenceValue = anaYuzde;
        soAyar.FindProperty("muzikYuzde").objectReferenceValue = muzikYuzde;
        soAyar.FindProperty("efektYuzde").objectReferenceValue = efektYuzde;
        soAyar.ApplyModifiedProperties();

        UnityEventTools.AddPersistentListener(ayarlarBtn.onClick, ayarlar.Ac);
        UnityEventTools.AddPersistentListener(cikisBtn.onClick, ayarlar.OyundanCik);
        UnityEventTools.AddIntPersistentListener(trBtn.onClick, ayarlar.DilSec, 0);
        UnityEventTools.AddIntPersistentListener(enBtn.onClick, ayarlar.DilSec, 1);
        UnityEventTools.AddIntPersistentListener(ruBtn.onClick, ayarlar.DilSec, 2);
        UnityEventTools.AddPersistentListener(ekranModBtn.onClick, ayarlar.EkranModuDegistir);
        UnityEventTools.AddPersistentListener(oncekiBtn.onClick, ayarlar.CozunurlukOnceki);
        UnityEventTools.AddPersistentListener(sonrakiBtn.onClick, ayarlar.CozunurlukSonraki);
        UnityEventTools.AddPersistentListener(ayarGeriBtn.onClick, ayarlar.Kapat);

        // ================= ODA KURULUM PANELİ: oyun modu seçimi (en üstte, başta kapalı) =================
        var kurArka = Kutu("OdaKurulumPaneli", kok, Vector2.zero, Vector2.zero, new Color(0.03f, 0.04f, 0.10f, 0.92f), null);
        var kart = kurArka.rectTransform;
        kart.anchorMin = Vector2.zero;
        kart.anchorMax = Vector2.one;
        kart.sizeDelta = Vector2.zero;

        var kurKutu = Kutu("KurulumKutu", kart, Vector2.zero, new Vector2(1420, 640), KartRengi, kaynak.standard).transform;
        Yazi("KurulumBaslik", kurKutu, "@oyun_modu", 48, new Vector2(0, 255), new Vector2(900, 70), Color.white, true);
        var turYazi = Yazi("BaglantiTuru", kurKutu, "ONLINE", 26, new Vector2(0, 205), new Vector2(900, 40), SoluYazi);

        Button ModKarti(string ad, string baslikAnahtar, string aciklamaAnahtar, float x, string ikon, int modNo)
        {
            var b = Buton(ad, kurKutu, baslikAnahtar, new Vector2(x, 20), new Vector2(256, 280), new Color(0.20f, 0.25f, 0.43f));
            var baslik = b.GetComponentInChildren<TextMeshProUGUI>();
            baslik.fontSize = 30;
            baslik.alignment = TextAlignmentOptions.Top;
            baslik.margin = new Vector4(10, 112, 10, 0);

            // Emoji tarzı simge (kartın üstünde)
            var ikonGo = new GameObject(ad + "Ikon", typeof(RectTransform), typeof(Image));
            ikonGo.layer = uiLayer;
            ikonGo.transform.SetParent(b.transform, false);
            var irt = (RectTransform)ikonGo.transform;
            irt.anchoredPosition = new Vector2(0, 86);
            irt.sizeDelta = new Vector2(86, 86);
            ikonGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f); // editörde beyaz kare görünmesin, oyunda ModIkonu doldurur
            var mi = ikonGo.AddComponent<ModIkonu>();
            mi.ikon = ikon;
            mi.mod = modNo;

            var aciklama = Yazi(ad + "Aciklama", b.transform, aciklamaAnahtar, 19, new Vector2(0, -62), new Vector2(236, 130),
                                new Color(0.85f, 0.88f, 0.95f));
            return b;
        }
        var partiBtn = ModKarti("ModParti", "@mod_parti", "@mod_parti_acik", -536, "mod_parti", 4);
        var herkesBtn = ModKarti("ModHerkesTek", "@mod_herkes", "@mod_herkes_acik", -268, "mod_herkes", 0);
        var takimBtn = ModKarti("ModTakim", "@mod_takim", "@mod_takim_acik", 0, "mod_takim", 1);
        var blokBtn = ModKarti("ModBlok", "@mod_blok", "@mod_blok_acik", 268, "mod_blok", 2);
        var blokAlanBtn = ModKarti("ModBlokAlan", "@mod_blok_alan", "@mod_blok_alan_acik", 536, "mod_blok_alan", 3);

        var kurBtn = Buton("KurButon", kurKutu, "@kur", new Vector2(-140, -240), new Vector2(260, 80), Yesil);
        var iptalBtn = Buton("IptalButon", kurKutu, "@iptal", new Vector2(140, -240), new Vector2(260, 80), new Color(0.35f, 0.38f, 0.50f));

        // Blok modlarında: herkes tek / 2v2 takım seçimi (yazısını OdaKurulumPaneli yazar)
        var blokTakimBtn = Buton("BlokTakimButon", kurKutu, "2v2", new Vector2(0, -160), new Vector2(460, 54), new Color(0.20f, 0.25f, 0.43f));
        blokTakimBtn.GetComponentInChildren<TextMeshProUGUI>().fontSize = 26;

        var kurulum = Undo.AddComponent<OdaKurulumPaneli>(kurArka.gameObject);
        var soKur = new SerializedObject(kurulum);
        soKur.FindProperty("menu").objectReferenceValue = menu;
        soKur.FindProperty("herkesTekButon").objectReferenceValue = herkesBtn.GetComponent<Image>();
        soKur.FindProperty("takimButon").objectReferenceValue = takimBtn.GetComponent<Image>();
        soKur.FindProperty("blokButon").objectReferenceValue = blokBtn.GetComponent<Image>();
        soKur.FindProperty("blokAlanButon").objectReferenceValue = blokAlanBtn.GetComponent<Image>();
        soKur.FindProperty("partiButon").objectReferenceValue = partiBtn.GetComponent<Image>();
        soKur.FindProperty("blokTakimButon").objectReferenceValue = blokTakimBtn.GetComponent<Image>();
        soKur.FindProperty("blokTakimYazi").objectReferenceValue = blokTakimBtn.GetComponentInChildren<TMP_Text>();
        soKur.FindProperty("baglantiTuruYazi").objectReferenceValue = turYazi;
        soKur.ApplyModifiedProperties();

        UnityEventTools.AddIntPersistentListener(herkesBtn.onClick, kurulum.ModSec, 0);
        UnityEventTools.AddIntPersistentListener(takimBtn.onClick, kurulum.ModSec, 1);
        UnityEventTools.AddIntPersistentListener(blokBtn.onClick, kurulum.ModSec, 2);
        UnityEventTools.AddIntPersistentListener(blokAlanBtn.onClick, kurulum.ModSec, 3);
        UnityEventTools.AddIntPersistentListener(partiBtn.onClick, kurulum.ModSec, 4);
        UnityEventTools.AddPersistentListener(blokTakimBtn.onClick, kurulum.BlokTakimDegistir);
        UnityEventTools.AddPersistentListener(kurBtn.onClick, kurulum.Kur);
        UnityEventTools.AddPersistentListener(iptalBtn.onClick, kurulum.Kapat);

        KatmaniAyarla(canvasGo);
        panelArka.gameObject.SetActive(false);
        ayarArka.gameObject.SetActive(false);
        kurArka.gameObject.SetActive(false);

        // Hareketli menü: açılış, başlık dalgası, kart yağmuru, buton efektleri
        Undo.AddComponent<MenuAnimasyon>(canvasGo);

        // ================= BAĞLANTILAR =================
        var so = new SerializedObject(menu);
        so.FindProperty("ipInput").objectReferenceValue = ipInput;
        so.FindProperty("kodInput").objectReferenceValue = kodInput;
        so.FindProperty("odaAdiInput").objectReferenceValue = odaAdiInput;
        so.FindProperty("odaTuruYazi").objectReferenceValue = odaTuruBtn.GetComponentInChildren<TMP_Text>();
        so.FindProperty("odaTuruArka").objectReferenceValue = odaTuruBtn.GetComponent<Image>();
        so.FindProperty("bilgiText").objectReferenceValue = bilgi;
        so.ApplyModifiedProperties();

        UnityEventTools.AddPersistentListener(odaTuruBtn.onClick, menu.OdaTuruDegistir);
        UnityEventTools.AddPersistentListener(onlineKurBtn.onClick, kurulum.AcOnline); // önce oyun modu seçilir
        UnityEventTools.AddPersistentListener(kodKatilBtn.onClick, menu.KodlaKatil);
        UnityEventTools.AddPersistentListener(odalarBtn.onClick, odaListesi.Ac);
        UnityEventTools.AddPersistentListener(yenileBtn.onClick, odaListesi.Yenile);
        UnityEventTools.AddPersistentListener(geriBtn.onClick, odaListesi.Kapat);
        UnityEventTools.AddPersistentListener(hostBtn.onClick, kurulum.AcLan);          // önce oyun modu seçilir
        UnityEventTools.AddPersistentListener(lanKatilBtn.onClick, menu.Katil);

        Undo.CollapseUndoOperations(undoGrubu);
        EditorSceneManager.MarkSceneDirty(sahne);
        Selection.activeGameObject = canvasGo;

        EditorUtility.DisplayDialog("DECKORATE", "Menü kuruldu! 🎉\n\nKaydetmeyi unutma: Ctrl+S", "Tamam");
    }

    // ---------------------------------------------------------------------
    static void EskiArayuzuSil(UnityEngine.SceneManagement.Scene sahne)
    {
        var canvaslar = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var c in canvaslar)
        {
            if (c == null || !c.isRootCanvas || c.gameObject.scene != sahne) continue;
            Undo.DestroyObjectImmediate(c.gameObject);
        }
    }

    static void NetworkManagerHazirla()
    {
        var nm = Object.FindFirstObjectByType<NetworkManager>();
        if (nm == null)
        {
            var go = new GameObject("NetworkManager");
            Undo.RegisterCreatedObjectUndo(go, "NetworkManager");
            nm = go.AddComponent<NetworkManager>();
            Debug.LogWarning("[DECKORATE] Yeni NetworkManager oluşturuldu. Network Prefabs Lists alanına " +
                             "DefaultNetworkPrefabs listesini sürüklemeyi unutma!");
        }

        var transport = nm.GetComponent<UnityTransport>();
        if (transport == null) transport = Undo.AddComponent<UnityTransport>(nm.gameObject);

        Undo.RecordObject(nm, "NetworkManager ayarları");
        if (nm.NetworkConfig == null) nm.NetworkConfig = new NetworkConfig();
        nm.NetworkConfig.NetworkTransport = transport;
        nm.NetworkConfig.EnableSceneManagement = true;
        nm.NetworkConfig.PlayerPrefab = null; // oyuncuları OyuncuSpawner oluşturuyor
        EditorUtility.SetDirty(nm);
    }

    static void EventSystemHazirla()
    {
        var es = Object.FindFirstObjectByType<EventSystem>();
        if (es == null)
        {
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(go, "EventSystem");
            return;
        }

        // Eski input modülünü yeni Input System modülüyle değiştir
        var eski = es.GetComponent<StandaloneInputModule>();
        if (eski != null) Undo.DestroyObjectImmediate(eski);
        if (es.GetComponent<InputSystemUIInputModule>() == null)
            Undo.AddComponent<InputSystemUIInputModule>(es.gameObject);
    }

    // Menü müziği: MenuMuzik ekle ve projede "DeckorateMenu" adlı ses dosyası varsa bağla
    static void MuzikHazirla(GameObject hedef)
    {
        var muzik = hedef.GetComponent<MenuMuzik>();
        if (muzik == null) muzik = Undo.AddComponent<MenuMuzik>(hedef);

        var guid = AssetDatabase.FindAssets("DeckorateMenu t:AudioClip").FirstOrDefault();
        if (guid == null)
        {
            Debug.LogWarning("[DECKORATE] DeckorateMenu.ogg bulunamadı. Assets/Audio içine koyup menüyü tekrar kur.");
            return;
        }

        var so = new SerializedObject(muzik);
        so.FindProperty("muzik").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
        so.ApplyModifiedProperties();
    }

    static BaglantiMenusu MenuScriptiHazirla()
    {
        var menu = Object.FindFirstObjectByType<BaglantiMenusu>();
        if (menu != null) return menu;

        var go = new GameObject("MenuYonetici");
        Undo.RegisterCreatedObjectUndo(go, "MenuYonetici");
        return go.AddComponent<BaglantiMenusu>();
    }

    // ---------------------------------------------------------------------
    static TMP_DefaultControls.Resources Kaynaklar()
    {
        var r = new TMP_DefaultControls.Resources();
        r.standard   = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        r.background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        r.inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd");
        r.knob       = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        r.checkmark  = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
        r.dropdown   = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd");
        r.mask       = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd");
        return r;
    }

    static RectTransform Yerlestir(GameObject go, Transform ebeveyn, Vector2 konum, Vector2 boyut)
    {
        go.transform.SetParent(ebeveyn, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = boyut;
        return rt;
    }

    static Image Kutu(string ad, Transform ebeveyn, Vector2 konum, Vector2 boyut, Color renk, Sprite sprite)
    {
        var go = new GameObject(ad, typeof(RectTransform), typeof(Image));
        Yerlestir(go, ebeveyn, konum, boyut);
        var img = go.GetComponent<Image>();
        img.color = renk;
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
        }
        return img;
    }

    static TextMeshProUGUI Yazi(string ad, Transform ebeveyn, string metin, float boyut,
                                Vector2 konum, Vector2 alan, Color renk, bool kalin = false)
    {
        var go = TMP_DefaultControls.CreateText(kaynak);
        go.name = ad;
        Yerlestir(go, ebeveyn, konum, alan);

        var t = go.GetComponent<TextMeshProUGUI>();
        Metin(t, metin);
        t.fontSize = boyut;
        t.alignment = TextAlignmentOptions.Center;
        t.color = renk;
        t.raycastTarget = false;
        if (kalin) t.fontStyle = FontStyles.Bold;
        return t;
    }

    static Button Buton(string ad, Transform ebeveyn, string metin, Vector2 konum, Vector2 boyut, Color renk)
    {
        var go = TMP_DefaultControls.CreateButton(kaynak);
        go.name = ad;
        Yerlestir(go, ebeveyn, konum, boyut);

        go.GetComponent<Image>().color = renk;
        var t = go.GetComponentInChildren<TextMeshProUGUI>();
        Metin(t, metin);
        t.fontSize = 34;
        t.fontStyle = FontStyles.Bold;
        t.color = Color.white;
        return go.GetComponent<Button>();
    }

    static TMP_InputField Girdi(string ad, Transform ebeveyn, string ipucu, Vector2 konum, Vector2 boyut,
                                bool ortala = false, float harfAraligi = 0f)
    {
        var go = TMP_DefaultControls.CreateInputField(kaynak);
        go.name = ad;
        Yerlestir(go, ebeveyn, konum, boyut);

        // Koyu temaya uygun kutu + ince çerçeve
        var arka = go.GetComponent<Image>();
        arka.color = new Color(0.07f, 0.09f, 0.20f);
        var cerceve = go.AddComponent<Outline>();
        cerceve.effectColor = new Color(0.35f, 0.45f, 0.80f, 0.7f);
        cerceve.effectDistance = new Vector2(2f, -2f);

        // Yazı alanının iç boşluğu (kenarlara yapışmasın)
        var yaziAlani = go.transform.Find("Text Area") as RectTransform;
        if (yaziAlani != null)
        {
            yaziAlani.offsetMin = new Vector2(22f, 6f);
            yaziAlani.offsetMax = new Vector2(-22f, -6f);
        }

        var girdi = go.GetComponent<TMP_InputField>();
        girdi.pointSize = 30;

        var hiza = ortala ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;

        // Yazılan yazı: beyaz, dikeyde ortalı
        if (girdi.textComponent != null)
        {
            girdi.textComponent.alignment = hiza;
            girdi.textComponent.color = Color.white;
            girdi.textComponent.characterSpacing = harfAraligi;
        }

        // İpucu yazısı: soluk, eğik değil, dikeyde ortalı
        if (girdi.placeholder is TMP_Text ph)
        {
            Metin(ph, ipucu);
            ph.alignment = hiza;
            ph.fontStyle = FontStyles.Normal;
            ph.color = new Color(0.55f, 0.60f, 0.78f, 0.75f);
            ph.characterSpacing = 0f;
        }

        // İmleç ve seçim rengi
        girdi.customCaretColor = true;
        girdi.caretColor = Color.white;
        girdi.caretWidth = 3;
        girdi.selectionColor = new Color(0.30f, 0.50f, 1.00f, 0.45f);
        return girdi;
    }

    // "@anahtar" ile başlayan yazılar çevrilir ve dil değişince kendiliğinden güncellenir
    static void Metin(TMP_Text t, string metin)
    {
        if (!string.IsNullOrEmpty(metin) && metin.StartsWith("@"))
        {
            string anahtar = metin.Substring(1);
            t.text = Dil.T(anahtar);
            t.gameObject.AddComponent<YerelYazi>().anahtar = anahtar;
        }
        else t.text = metin;
    }

    static Slider Kaydirici(string ad, Transform ebeveyn, Vector2 konum, Vector2 boyut)
    {
        var res = new DefaultControls.Resources
        {
            standard = kaynak.standard,
            background = kaynak.background,
            knob = kaynak.knob
        };
        var go = DefaultControls.CreateSlider(res);
        go.name = ad;
        Yerlestir(go, ebeveyn, konum, boyut);

        var arka = go.transform.Find("Background")?.GetComponent<Image>();
        if (arka != null) arka.color = new Color(0.07f, 0.09f, 0.20f);
        var dolgu = go.transform.Find("Fill Area/Fill")?.GetComponent<Image>();
        if (dolgu != null) dolgu.color = Yesil;
        var tutamac = go.transform.Find("Handle Slide Area/Handle") as RectTransform;
        if (tutamac != null) tutamac.sizeDelta = new Vector2(34f, 0f);

        var s = go.GetComponent<Slider>();
        s.minValue = 0f;
        s.maxValue = 1f;
        s.value = 1f;
        return s;
    }

    static void KoseyeSabitle(Button b, Vector2 kose, Vector2 konum)
    {
        var rt = (RectTransform)b.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = kose;
        rt.anchoredPosition = konum;
    }

    static string RenkliBaslik(string kelime)
    {
        string[] renkler = { "E64549", "3380F2", "40CC59", "F7CC26" };
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < kelime.Length; i++)
            sb.Append($"<color=#{renkler[i % renkler.Length]}>{kelime[i]}</color>");
        return sb.ToString();
    }

    static void KatmaniAyarla(GameObject go)
    {
        if (uiLayer >= 0) go.layer = uiLayer;
        foreach (Transform cocuk in go.transform) KatmaniAyarla(cocuk.gameObject);
    }
}
#endif

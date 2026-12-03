using TMPro;
using UnityEngine;

// DECKORATE - Menüdeki "İSMİN" kutusu: yazdığın isim kaydedilir, oyunda herkes onu görür
[RequireComponent(typeof(TMP_InputField))]
public class IsimKutusu : MonoBehaviour
{
    TMP_InputField girdi;

    void Awake()
    {
        girdi = GetComponent<TMP_InputField>();
        girdi.characterLimit = Profil.MAX_UZUNLUK;
        girdi.text = Profil.Ad;
        girdi.onValueChanged.AddListener(v => Profil.Ad = v);
        girdi.onEndEdit.AddListener(v => girdi.SetTextWithoutNotify(Profil.Ad));
    }
}

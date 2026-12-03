// ============================================================================
// DECKORATE · Dil.cs
// Mekanik: Çeviri sistemi: Türkçe, İngilizce, Rusça; Dil.T("anahtar") ile çağrılır. Türkçe büyük
//          harf (i → İ) ve yüzde işareti kurallarını da düzeltir.
// Neden:   Oyunu farklı ülkelerden arkadaşlarla oynayabilmek için; yeni metin = tabloya yeni satır.
// ============================================================================

using System;
using System.Collections.Generic;
using UnityEngine;

public enum DilSecimi { Turkce = 0, Ingilizce = 1, Rusca = 2 }

// DECKORATE - Basit çeviri sistemi
// Kullanım:  Dil.T("katil")               -> "KATIL" / "JOIN" / "ВОЙТИ"
//            Dil.T("baglaniliyor", ip)    -> "{0}" yerine ip yazılır
// Yeni yazı eklemek için tabloya bir satır ekle: { "anahtar", new[] { "Türkçe", "English", "Русский" } }
public static class Dil
{
    public static event Action Degisti;

    const string KAYIT = "ayar_dil";
    static bool yuklendi;
    static DilSecimi aktif;

    public static DilSecimi Aktif
    {
        get
        {
            if (!yuklendi) { aktif = (DilSecimi)PlayerPrefs.GetInt(KAYIT, 0); yuklendi = true; }
            return aktif;
        }
    }

    public static void Ayarla(DilSecimi yeni)
    {
        aktif = yeni;
        yuklendi = true;
        PlayerPrefs.SetInt(KAYIT, (int)yeni);
        PlayerPrefs.Save();
        Degisti?.Invoke();
    }

    public static string T(string anahtar)
    {
        if (tablo.TryGetValue(anahtar, out var ceviriler))
            return ceviriler[(int)Aktif];
        Debug.LogWarning($"[Dil] Çevirisi olmayan anahtar: {anahtar}");
        return anahtar;
    }

    public static string T(string anahtar, params object[] degerler) => string.Format(T(anahtar), degerler);

    // Büyük harf: Türkçede "i" -> "İ" olsun (Yeşil -> YEŞİL)
    public static string BuyukHarf(string s) => Aktif == DilSecimi.Turkce
        ? s.ToUpper(new System.Globalization.CultureInfo("tr-TR"))
        : s.ToUpperInvariant();

    // Türkçede yüzde işareti önde (%28), İngilizce ve Rusçada sonda (28%)
    public static string Yuzde(int deger) => Aktif == DilSecimi.Turkce ? "%" + deger : deger + "%";

    //                                    TÜRKÇE                                ENGLISH                               РУССКИЙ
    static readonly Dictionary<string, string[]> tablo = new Dictionary<string, string[]>
    {
        // ---------------- Ana menü ----------------
        { "slogan",            new[] { "Kap.  Çal.  Boya.",                     "Grab it.  Steal it.  Paint it.",      "Хватай.  Кради.  Крась." } },
        { "online_baslik",     new[] { "ONLINE",                                "ONLINE",                              "ОНЛАЙН" } },
        { "online_alt",        new[] { "farklı internetlerden",                 "from different networks",             "через интернет" } },
        { "oda_adi_ipucu",     new[] { "Oda adı   (isteğe bağlı)",             "Room name   (optional)",              "Название   (необязательно)" } },
        { "acik_oda",          new[] { "AÇIK ODA",                              "PUBLIC",                              "ОТКРЫТАЯ" } },
        { "ozel_oda",          new[] { "ÖZEL ODA",                              "PRIVATE",                             "ПРИВАТНАЯ" } },
        { "oda_kur",           new[] { "ODA KUR",                               "CREATE ROOM",                         "СОЗДАТЬ" } },
        { "kod",               new[] { "KOD",                                   "CODE",                                "КОД" } },
        { "katil",             new[] { "KATIL",                                 "JOIN",                                "ВОЙТИ" } },
        { "acik_odalari_gor",  new[] { "AÇIK ODALARI GÖR",                      "BROWSE ROOMS",                        "СПИСОК КОМНАТ" } },
        { "lan_alt",           new[] { "aynı Wi-Fi / hotspot",                  "same Wi-Fi / hotspot",                "одна Wi-Fi сеть / хотспот" } },
        { "host_ip_ipucu",     new[] { "Host IP   (boş = bu bilgisayar)",       "Host IP   (empty = this PC)",         "IP хоста   (пусто = этот ПК)" } },
        { "host",              new[] { "HOST",                                  "HOST",                                "ХОСТ" } },
        { "lan_ipucu",         new[] { "Host'un IP'si bekleme odasında görünür","The host's IP is shown in the lobby", "IP хоста виден в лобби" } },
        { "altbilgi",          new[] { "2–4 oyuncu   •   [R] hazır   •   [F] it   •   [G] tut / fırlat",
                                       "2–4 players   •   [R] ready   •   [F] push   •   [G] grab / throw",
                                       "2–4 игрока   •   [R] готов   •   [F] толкнуть   •   [G] схватить / бросить" } },
        { "ayarlar",           new[] { "AYARLAR",                               "SETTINGS",                            "НАСТРОЙКИ" } },
        { "cikis",             new[] { "ÇIKIŞ",                                 "QUIT",                                "ВЫХОД" } },

        // ---------------- Menü mesajları ----------------
        { "host_baslatilamadi",new[] { "Host başlatılamadı (port dolu olabilir)","Couldn't start host (port may be busy)","Не удалось запустить хост (порт занят?)" } },
        { "baglaniliyor",      new[] { "Bağlanılıyor: {0} ...",                 "Connecting: {0} ...",                 "Подключение: {0} ..." } },
        { "acik_kuruluyor",    new[] { "Açık oda kuruluyor...",                 "Creating public room...",             "Создание открытой комнаты..." } },
        { "ozel_kuruluyor",    new[] { "Özel oda kuruluyor...",                 "Creating private room...",            "Создание приватной комнаты..." } },
        { "oda_varsayilan",    new[] { "DECKORATE Odası #{0}",                  "DECKORATE Room #{0}",                 "Комната DECKORATE #{0}" } },
        { "oda_kurulamadi",    new[] { "Oda kurulamadı: {0}",                   "Couldn't create room: {0}",           "Не удалось создать комнату: {0}" } },
        { "host_yok",          new[] { "Host başlatılamadı",                    "Couldn't start host",                 "Не удалось запустить хост" } },
        { "kod_yaz",           new[] { "Önce katılma kodunu yaz",               "Enter a join code first",             "Сначала введите код" } },
        { "odaya_baglaniliyor",new[] { "Odaya bağlanılıyor: {0} ...",           "Joining room: {0} ...",               "Вход в комнату: {0} ..." } },
        { "kod_hatali",        new[] { "Katılamadın: kod yanlış ya da oda dolu","Couldn't join: wrong code or room full","Не удалось войти: неверный код или комната полна" } },
        { "oda_kapandi",       new[] { "Katılamadın: oda dolmuş ya da kapanmış olabilir","Couldn't join: room is full or closed","Не удалось войти: комната полна или закрыта" } },
        { "baglanamadi",       new[] { "Bağlanamadı: {0}",                      "Connection failed: {0}",              "Ошибка подключения: {0}" } },
        { "host_bulunamadi",   new[] { "Host bulunamadı",                       "Host not found",                      "Хост не найден" } },
        { "oda_dolu",          new[] { "Oda dolu (4/4)",                        "Room is full (4/4)",                  "Комната полна (4/4)" } },
        { "oyun_basladi",      new[] { "Oyun başladı, sonraki maçı bekle",      "Match already started",               "Матч уже начался" } },

        // ---------------- Açık odalar paneli ----------------
        { "acik_odalar",       new[] { "AÇIK ODALAR",                           "PUBLIC ROOMS",                        "ОТКРЫТЫЕ КОМНАТЫ" } },
        { "yenile",            new[] { "YENİLE",                                "REFRESH",                             "ОБНОВИТЬ" } },
        { "geri",              new[] { "GERİ",                                  "BACK",                                "НАЗАД" } },
        { "odalar_yukleniyor", new[] { "Odalar yükleniyor...",                  "Loading rooms...",                    "Загрузка комнат..." } },
        { "acik_oda_yok",      new[] { "Şu an açık oda yok.\nSen bir tane kur, arkadaşların buradan girsin!",
                                       "No public rooms right now.\nCreate one and let your friends join!",
                                       "Сейчас нет открытых комнат.\nСоздайте свою, и друзья смогут войти!" } },
        { "odalar_alinamadi",  new[] { "Odalar alınamadı, internetini kontrol et","Couldn't load rooms, check your connection","Не удалось загрузить комнаты, проверьте интернет" } },
        { "isimsiz_oda",       new[] { "İsimsiz oda",                           "Unnamed room",                        "Без названия" } },
        { "oyuncu_sayisi",     new[] { "{0}/{1} oyuncu",                        "{0}/{1} players",                     "{0}/{1} игроков" } },

        // ---------------- Ayarlar ----------------
        { "dil",               new[] { "DİL",                                   "LANGUAGE",                            "ЯЗЫК" } },
        { "ekran",             new[] { "EKRAN",                                 "DISPLAY",                             "ЭКРАН" } },
        { "cozunurluk",        new[] { "Çözünürlük",                            "Resolution",                          "Разрешение" } },
        { "tam_ekran",         new[] { "TAM EKRAN",                             "FULLSCREEN",                          "ПОЛНЫЙ ЭКРАН" } },
        { "pencere",           new[] { "PENCERE",                               "WINDOWED",                            "В ОКНЕ" } },
        { "ses",               new[] { "SES",                                   "AUDIO",                               "ЗВУК" } },
        { "ana_ses",           new[] { "Ana ses",                               "Master",                              "Общая" } },
        { "muzik",             new[] { "Müzik",                                 "Music",                               "Музыка" } },
        { "efektler",          new[] { "Efektler",                              "Effects",                             "Эффекты" } },

        // ---------------- Oyun modu ----------------
        { "oyun_modu",         new[] { "OYUN MODU",                             "GAME MODE",                           "РЕЖИМ ИГРЫ" } },
        { "lan_baslik",        new[] { "LAN",                                   "LAN",                                 "LAN" } },
        { "mod_herkes",        new[] { "HERKES TEK",                            "FREE FOR ALL",                        "КАЖДЫЙ ЗА СЕБЯ" } },
        { "mod_herkes_acik",   new[] { "Herkes kendi renginde.\n2–4 oyuncu, en çok boyayan kazanır.",
                                       "Everyone has their own color.\n2–4 players, most paint wins.",
                                       "У каждого свой цвет.\n2–4 игрока, побеждает тот, кто закрасит больше." } },
        { "mod_takim",         new[] { "2v2 TAKIM",                             "2v2 TEAMS",                           "2 НА 2" } },
        { "mod_takim_acik",    new[] { "Kırmızı takım vs Mavi takım.\nTakım arkadaşını itemez, atamazsın.",
                                       "Red team vs Blue team.\nYou can't push or throw teammates.",
                                       "Красные против синих.\nСоюзника нельзя толкнуть или бросить." } },
        { "mod_blok",          new[] { "BLOK PUAN",                             "BLOCK SCORE",                         "БЛОЧНЫЕ ОЧКИ" } },
        { "mod_blok_acik",     new[] { "Sırayı doldur, patlat!\nPatlatan 100 alır, sırada\nkaresi olanlar 75/50/25.",
                                       "Fill a row, blow it up!\nThe finisher gets 100, others\nwith tiles in it 75/50/25.",
                                       "Заполни ряд — взорви!\nВзорвавший получает 100,\nостальные в ряду 75/50/25." } },
        { "mod_blok_alan",     new[] { "BLOK ALAN",                             "BLOCK AREA",                          "БЛОЧНАЯ ЗОНА" } },
        { "mod_blok_alan_acik",new[] { "Blok oyunu, patlama yok!\nParçalarla tahtayı boya,\nen çok alanı kapan kazanır.",
                                       "Block game, no explosions!\nPaint the board with pieces,\nmost area wins.",
                                       "Блоки без взрывов!\nКрась поле фигурами,\nпобеждает большая площадь." } },
        { "blok_ipucu_alan",   new[] { "[1] [2] [3] kart seç  •  [R] / sağ tık döndür  •  sol tık: koy  •  En çok alanı boyayan kazanır  •  Özel kartlar: Hayalet, Bomba, Buz, Lazer",
                                       "[1] [2] [3] pick  •  [R] / right click rotate  •  left click: place  •  Most painted area wins  •  Specials: Ghost, Bomb, Freeze, Laser",
                                       "[1] [2] [3] выбор  •  [R] / ПКМ поворот  •  ЛКМ: поставить  •  Побеждает большая площадь  •  Особые: Призрак, Бомба, Лёд, Лазер" } },
        { "mod_blok_2v2",      new[] { "BLOK PUAN 2v2",                         "BLOCK SCORE 2v2",                     "БЛОЧНЫЕ ОЧКИ 2x2" } },
        { "mod_blok_alan_2v2", new[] { "BLOK ALAN 2v2",                         "BLOCK AREA 2v2",                      "БЛОЧНАЯ ЗОНА 2x2" } },
        { "blok_oyuncu_tek",   new[] { "OYUNCULAR:  HERKES TEK",                "PLAYERS:  FREE FOR ALL",              "ИГРОКИ:  КАЖДЫЙ САМ" } },
        { "blok_oyuncu_2v2",   new[] { "OYUNCULAR:  2v2 TAKIM",                 "PLAYERS:  2v2 TEAMS",                 "ИГРОКИ:  2 НА 2" } },
        { "blok_bomba",        new[] { "BOMBA",                                 "BOMB",                                "БОМБА" } },
        { "blok_buz",          new[] { "BUZ",                                   "FREEZE",                              "ЛЁД" } },
        { "blok_lazer",        new[] { "LAZER",                                 "LASER",                               "ЛАЗЕР" } },
        { "acik_hayalet",      new[] { "HAYALET: 3x3 alandaki rakip karelerini senin rengine çevirir",
                                       "GHOST: turns enemy tiles in a 3x3 area into your color",
                                       "ПРИЗРАК: перекрашивает клетки соперника 3x3 в твой цвет" } },
        { "acik_bomba",        new[] { "BOMBA: 3x3 alandaki BÜTÜN kareleri siler, seninkiler dahil!",
                                       "BOMB: clears ALL tiles in a 3x3 area, yours too!",
                                       "БОМБА: стирает ВСЕ клетки 3x3, даже твои!" } },
        { "acik_buz",          new[] { "BUZ: rakiplerin enerjisi 5 saniye dolmaz (tahtada herhangi bir yere bırak)",
                                       "FREEZE: enemies' energy stops for 5 seconds (drop it anywhere)",
                                       "ЛЁД: энергия соперников стоит 5 секунд (бросай куда угодно)" } },
        { "acik_lazer",        new[] { "LAZER: 8 karelik çizgideki BOŞ kareleri boyar, sıra tamamlamak için birebir",
                                       "LASER: paints EMPTY tiles in an 8-tile line, perfect to finish a row",
                                       "ЛАЗЕР: красит ПУСТЫЕ клетки в линии из 8, идеально для ряда" } },
        { "dondun",            new[] { "DONDUN!  {0}",                          "FROZEN!  {0}",                        "ЗАМОРОЖЕН!  {0}" } },
        { "ef_bum",            new[] { "BUM!",                                  "BOOM!",                               "БУМ!" } },
        { "ef_dondu",          new[] { "DONDU!",                                "FROZEN!",                             "ЗАМОРОЗКА!" } },
        { "ef_lazer",          new[] { "LAZER!",                                "LASER!",                              "ЛАЗЕР!" } },
        { "takim_arkadasi",    new[] { "TAKIM",                                 "TEAM",                                "СОЮЗ" } },
        { "isim",              new[] { "İSMİN",                                 "NAME",                                "ИМЯ" } },
        { "isim_ipucu",        new[] { "İsmini yaz...",                         "Type your name...",                   "Введи имя..." } },
        { "mod_parti",         new[] { "PARTİ",                                 "PARTY",                               "ВЕЧЕРИНКА" } },
        { "mod_parti_acik",    new[] { "Bütün modlar art arda!\nHer turda sıralamaya\ngöre puan, sonunda\nşampiyon belli olur.",
                                       "All modes in a row!\nEarn points by placing\neach round, crown\nthe champion.",
                                       "Все режимы подряд!\nОчки за место\nв каждом раунде,\nв конце — чемпион." } },
        { "tur_kisa",          new[] { "TUR {0}/{1}",                           "ROUND {0}/{1}",                       "РАУНД {0}/{1}" } },
        { "tur_bitti",         new[] { "TUR {0}/{1} BİTTİ  •  {2}",             "ROUND {0}/{1} OVER  •  {2}",          "РАУНД {0}/{1} ОКОНЧЕН  •  {2}" } },
        { "tur_siran",         new[] { "Bu turda {0}. oldun  +{1} puan",        "You placed #{0} this round  +{1} pts","В раунде ты {0}-й  +{1} очк." } },
        { "sonraki_tur",       new[] { "SONRAKİ TUR: {0}  •  {1}",              "NEXT ROUND: {0}  •  {1}",             "ДАЛЕЕ: {0}  •  {1}" } },
        { "parti_bitti",       new[] { "PARTİ BİTTİ!",                          "PARTY OVER!",                         "ВЕЧЕРИНКА ОКОНЧЕНА!" } },
        { "sampiyon",          new[] { "ŞAMPİYON: {0}",                         "CHAMPION: {0}",                       "ЧЕМПИОН: {0}" } },
        { "sampiyon_sensin",   new[] { "ŞAMPİYON SENSİN!",                      "YOU ARE THE CHAMPION!",               "ТЫ ЧЕМПИОН!" } },
        { "parti_siran",       new[] { "Partide {0}. oldun",                    "You finished #{0}",                   "Ты занял {0}-е место" } },
        { "logo_sec",          new[] { "LOGONU SEÇ",                            "PICK YOUR LOGO",                      "ВЫБЕРИ ЛОГО" } },
        { "logo_degistir",     new[] { "DEĞİŞTİR",                              "CHANGE",                              "СМЕНИТЬ" } },
        { "logo_tamam",        new[] { "TAMAM",                                 "OK",                                  "ОК" } },
        { "puan",              new[] { "{0} PUAN",                              "{0} PTS",                             "{0} ОЧК." } },
        { "kombo",             new[] { "KOMBO x{0}!",                           "COMBO x{0}!",                         "КОМБО x{0}!" } },
        { "blok_siradaki",     new[] { "SIRADAKİ",                              "NEXT",                                "ДАЛЕЕ" } },
        { "blok_hayalet",      new[] { "HAYALET",                               "GHOST",                               "ПРИЗРАК" } },
        { "blok_ipucu",        new[] { "[1] [2] [3] kart seç  •  [R] / sağ tık döndür  •  sol tık: koy  •  Sırayı patlatan +100, sırada karesi olanlar 75/50/25  •  Özel kartlar: Hayalet, Bomba, Buz, Lazer",
                                       "[1] [2] [3] pick  •  [R] / right click rotate  •  left click: place  •  Row finisher +100, others in the row 75/50/25  •  Specials: Ghost, Bomb, Freeze, Laser",
                                       "[1] [2] [3] выбор  •  [R] / ПКМ поворот  •  ЛКМ: поставить  •  Взорвавший ряд +100, остальные 75/50/25  •  Особые: Призрак, Бомба, Лёд, Лазер" } },
        { "sure",              new[] { "SÜRE  {0}",                             "TIME  {0}",                           "ВРЕМЯ  {0}" } },
        { "mac_bitti",         new[] { "MAÇ BİTTİ",                             "MATCH OVER",                          "МАТЧ ОКОНЧЕН" } },
        { "kazandi",           new[] { "{0} KAZANDI!",                          "{0} WINS!",                           "{0} ПОБЕДИЛ!" } },
        { "berabere",          new[] { "BERABERE!",                             "DRAW!",                               "НИЧЬЯ!" } },
        { "kazandin",          new[] { "TEBRİKLER, KAZANDIN!",                  "YOU WON!",                            "ТЫ ПОБЕДИЛ!" } },
        { "kaybettin",         new[] { "Bir dahakine!",                         "Next time!",                          "В следующий раз!" } },
        { "menuye_don_btn",    new[] { "MENÜYE DÖN",                            "BACK TO MENU",                        "В МЕНЮ" } },
        { "kur",               new[] { "KUR",                                   "CREATE",                              "СОЗДАТЬ" } },
        { "iptal",             new[] { "İPTAL",                                 "CANCEL",                              "ОТМЕНА" } },
        { "mod_satiri",        new[] { "Mod: {0}",                              "Mode: {0}",                           "Режим: {0}" } },
        { "takim_kirmizi",     new[] { "KIRMIZI TAKIM",                         "RED TEAM",                            "КРАСНЫЕ" } },
        { "takim_mavi",        new[] { "MAVİ TAKIM",                            "BLUE TEAM",                           "СИНИЕ" } },
        { "oyuncu_n",          new[] { "Oyuncu {0}",                            "Player {0}",                          "Игрок {0}" } },
        { "takim_degistir",    new[] { "[T] Takım değiştir",                    "[T] Switch team",                     "[T] Сменить команду" } },
        { "takimlar_esit",     new[] { "Takımlar eşit olmalı (1v1 ya da 2v2)",  "Teams must be even (1v1 or 2v2)",     "Команды должны быть равны (1 на 1 или 2 на 2)" } },

        // ---------------- Oyun içi: renkler ----------------
        { "renk_0",            new[] { "Boş",                                   "Empty",                               "Пусто" } },
        { "renk_1",            new[] { "Kırmızı",                               "Red",                                 "Красный" } },
        { "renk_2",            new[] { "Mavi",                                  "Blue",                                "Синий" } },
        { "renk_3",            new[] { "Yeşil",                                 "Green",                               "Зелёный" } },
        { "renk_4",            new[] { "Sarı",                                  "Yellow",                              "Жёлтый" } },
        { "renk_5",            new[] { "Altın",                                 "Gold",                                "Золото" } },

        // ---------------- Oyun içi: bekleme odası ----------------
        { "oyuncular_bekleniyor", new[] { "OYUNCULAR BEKLENİYOR  ({0}/{1})",    "WAITING FOR PLAYERS  ({0}/{1})",      "ОЖИДАНИЕ ИГРОКОВ  ({0}/{1})" } },
        { "hazir",             new[] { "HAZIR",                                 "READY",                               "ГОТОВ" } },
        { "bekliyor",          new[] { "bekliyor...",                           "waiting...",                          "ждёт..." } },
        { "sen",               new[] { "(sen)",                                 "(you)",                               "(вы)" } },
        { "bos_yer",           new[] { "boş yer",                               "empty slot",                          "свободно" } },
        { "min_oyuncu",        new[] { "Başlamak için en az {0} oyuncu gerekli","At least {0} players needed to start","Нужно минимум {0} игрока" } },
        { "hazir_iptal",       new[] { "[R] Hazırı iptal et",                   "[R] Cancel ready",                    "[R] Отменить готовность" } },
        { "hazir_ol",          new[] { "[R] HAZIR OL",                          "[R] READY UP",                        "[R] ГОТОВ" } },
        { "menuye_don",        new[] { "[ESC] Menüye dön",                      "[ESC] Back to menu",                  "[ESC] В меню" } },
        { "kopyalandi",        new[] { "✓ Kopyalandı!",                         "✓ Copied!",                           "✓ Скопировано!" } },
        { "katilma_kodu",      new[] { "Katılma Kodu:",                         "Join Code:",                          "Код входа:" } },
        { "host_ip",           new[] { "Host IP:",                              "Host IP:",                            "IP хоста:" } },
        { "kopyala_ipucu",     new[] { "(kopyalamak için tıkla)",               "(click to copy)",                     "(нажмите, чтобы скопировать)" } },

        // ---------------- Oyun içi: maç ----------------
        { "basla",             new[] { "BAŞLA!",                                "GO!",                                 "СТАРТ!" } },
        { "durdurma_oylamasi", new[] { "Durdurma oylaması: <b>{0}/{1}</b>   —   katılmak/iptal için [ESC]",
                                       "Pause vote: <b>{0}/{1}</b>   —   [ESC] to vote / cancel",
                                       "Голосование за паузу: <b>{0}/{1}</b>   —   [ESC] голосовать / отменить" } },
        { "oyun_durduruldu",   new[] { "OYUN DURDURULDU",                       "GAME PAUSED",                         "ИГРА НА ПАУЗЕ" } },
        { "boyama_durumu",     new[] { "BOYAMA DURUMU",                         "PAINT STATUS",                        "ПОКРАСКА" } },
        { "oy_devam_etiket",   new[] { "▶ devam",                               "▶ resume",                            "▶ продолжить" } },
        { "oy_cikis_etiket",   new[] { "✖ çıkış",                               "✖ quit",                              "✖ выход" } },
        { "karo",              new[] { "({0} karo)",                            "({0} tiles)",                         "({0} клеток)" } },
        { "bos_alan",          new[] { "Boş alan: {0}",                         "Unpainted: {0}",                      "Не закрашено: {0}" } },
        { "devam_icin",        new[] { "Devam etmek için herkes <b>[ESC]</b>   ({0}/{1})",
                                       "Everyone press <b>[ESC]</b> to resume   ({0}/{1})",
                                       "Все нажмите <b>[ESC]</b>, чтобы продолжить   ({0}/{1})" } },
        { "cikmak_icin",       new[] { "Oyundan çıkmak için herkes <b>[Q]</b>   ({0}/{1})",
                                       "Everyone press <b>[Q]</b> to quit   ({0}/{1})",
                                       "Все нажмите <b>[Q]</b>, чтобы выйти   ({0}/{1})" } },
        { "senin_oyun",        new[] { "Senin oyun: {0}",                       "Your vote: {0}",                      "Ваш голос: {0}" } },
        { "oy_devam",          new[] { "devam",                                 "resume",                              "продолжить" } },
        { "oy_cikis",          new[] { "çıkış",                                 "quit",                                "выход" } },
        { "oy_yok",            new[] { "henüz oy vermedin",                     "not voted yet",                       "ещё не голосовали" } },
        { "hud_it",            new[] { "[F]  İT",                               "[F]  PUSH",                           "[F]  ТОЛКНУТЬ" } },
        { "hud_tut",           new[] { "[G]  TUT",                              "[G]  GRAB",                           "[G]  СХВАТИТЬ" } },
        { "hud_boya",          new[] { "[Space] boya",                          "[Space] paint",                       "[Space] красить" } },
        { "hud_altin",         new[] { "[E] altınla boya",                      "[E] gold paint",                      "[E] золотом" } },
        { "sen_etiket",        new[] { "SEN",                                   "YOU",                                 "ВЫ" } },
        { "lobi_hazir_ol",     new[] { "[R]  HAZIR OL",                         "[R]  READY",                          "[R]  ГОТОВ" } },
        { "lobi_hazir_iptal",  new[] { "[R]  İPTAL",                            "[R]  CANCEL",                         "[R]  ОТМЕНА" } },
        { "lobi_takim",        new[] { "[T]  TAKIM DEĞİŞTİR",                   "[T]  SWITCH TEAM",                    "[T]  СМЕНИТЬ" } },
        { "lobi_menu",         new[] { "[ESC]  MENÜ",                           "[ESC]  MENU",                         "[ESC]  МЕНЮ" } },
        { "hud_it_etiket",     new[] { "İT",                                    "PUSH",                                "ТОЛКНУТЬ" } },
        { "hud_tut_etiket",    new[] { "TUT",                                   "GRAB",                                "СХВАТИТЬ" } },
        { "hud_atil_etiket",   new[] { "ATIL",                                  "DASH",                                "РЫВОК" } },
        { "hud_kalkan_etiket", new[] { "KALKAN",                                "SHIELD",                              "ЩИТ" } },
        { "hud_sok_etiket",    new[] { "ŞOK",                                   "SLAM",                                "УДАР" } },
        { "hud_firlat_etiket", new[] { "FIRLAT!",                               "THROW!",                              "БРОСАЙ!" } },
        { "hud_devam",         new[] { "[ESC]  DEVAM",                          "[ESC]  RESUME",                       "[ESC]  ПРОДОЛЖИТЬ" } },
        { "hud_cikis",         new[] { "[Q]  ÇIKIŞ",                            "[Q]  QUIT",                           "[Q]  ВЫЙТИ" } },
        { "hud_duraklat",      new[] { "[ESC] Duraklat",                        "[ESC] Pause",                         "[ESC] Пауза" } },
        { "esc_ipucu",         new[] { "ESC: durdurma oylaması",                "ESC: pause vote",                     "ESC: голосование за паузу" } },
        { "kart_bilgi",        new[] { "{0} | Kart: {1}   Altın: {2}   [Space] boya  [E] altınla boya",
                                       "{0} | Cards: {1}   Gold: {2}   [Space] paint  [E] gold paint",
                                       "{0} | Карты: {1}   Золото: {2}   [Space] красить  [E] золотом" } },
        { "tutuldun",          new[] { "TUTULDUN!",                             "YOU'VE BEEN GRABBED!",                "ТЕБЯ СХВАТИЛИ!" } },
        { "firlat",            new[] { "[G] FIRLAT!",                           "[G] THROW!",                          "[G] БРОСАЙ!" } },
        { "birini_tutuyorsun", new[] { "(birini tutuyorsun)",                   "(holding someone)",                   "(вы кого-то держите)" } },
        { "sersemledin",       new[] { "sersemledin...",                        "stunned...",                          "оглушён..." } },
        { "it_tut",            new[] { "[F] it   [G] tut",                      "[F] push   [G] grab",                 "[F] толкнуть   [G] схватить" } },
        { "dustun",            new[] { "DÜŞTÜN!",                               "YOU FELL!",                           "ТЫ УПАЛ!" } },
        { "yeniden_doguyorsun",new[] { "yeniden doğuyorsun... {0}",             "respawning... {0}",                   "возрождение... {0}" } },
    };
}

# [18] Handle AFK & Shutdown

GitHub: https://github.com/melihcelenk/TaskTimerWidget/issues/18

## Task Definition

### Mevcut Durum

- Sayaç saniyede bir artan bir zamanlayıcıyla sayıyor (`MainViewModel.UpdateActiveTaskTimer`: her tıkta `+1`) ve her
  saniye bütün görevleri `tasks.json`'a yazıyor.
- Bilgisayar başında olunmadığını anlayan bir şey yok; sayaç kullanıcı yokken de sayıyor.
- Ayar düğmesi ve ayar dosyası yok.

### Koddan çıkan kapanma / uyku sorunları (issue'nun 2. maddesi)

1. **Kapanmada veri bozulabiliyor:** `StorageService.SaveTasksAsync` dosyayı `File.WriteAllText` ile doğrudan
   üstüne yazıyor ve bunu her saniye yapıyor. Bilgisayar tam yazma sırasında kapanırsa (güç kesilmesi, zorla
   kapatma) `tasks.json` yarım kalabilir. Açılışta dosya okunamazsa boş liste dönülüyor; bir sonraki saniyedeki kayıt
   boş listeyi yazıyor ve **bütün görevler kayboluyor**.
2. **"Çalışıyor" işareti açılışta yarım kalıyor:** Kapanırken çalışan görev dosyada `isRunning: true` kalıyor.
   Açılışta görev duraklamış gösteriliyor ama dosyada çalışıyor işaretli (6.7 denemesinde "Acıbadem AutoQR" böyleydi).
3. **Süre tık sayarak tutuluyor:** Uygulama meşgulken ya da Windows zamanlayıcıyı geciktirdiğinde tıklar kaçar ve
   süre eksik sayılır. Uykuda tık gelmediği için uyku süresi sayılmıyor (bu doğru ama tesadüf).

### İstenen

- Gereksinim (T60): Issue #18 çözülür: kapanma ve uykuda sayaç doğru davranır, veri kaybolmaz.
- Gereksinim (T60): MEW'deki gibi bir ayarlar düğmesi eklenir.
- Gereksinim (T60): "Şu kadar süre bilgisayar başında değilsem görevi durdur" ayarı eklenir. Kötü amaçlı yazılım
  (keylogger) gibi görünmeyecek şekilde, en iyi uygulamalara göre yapılır.

### Bilgisayar başında olmamayı algılama — en iyi uygulama

- **Teams nasıl yapıyor:** Bilgisayar birkaç dakika (yaklaşık 5) kullanılmazsa ya da kilitlenirse "Dışarıda", uykuya
  geçince "Çevrimdışı" oluyor. Kaynak: Microsoft, "User presence in Teams" ve "Why does Teams say I'm away".
- **Doğru yöntem: `GetLastInputInfo`** (user32). Windows'a "son klavye/fare girişi ne zamandı" diye sorulur; yalnız
  bir zaman damgası döner, hangi tuşa basıldığı ya da farenin nerede olduğu öğrenilmez. Belirli aralıklarla (ör. 15
  saniyede bir) sorulur. Microsoft bu işlev için "input idle detection" kullanımını öneriyor.
- **Yapılmayacak:** Klavye/fare kancası (`SetWindowsHookEx`, `WH_KEYBOARD_LL`). Kanca bütün tuş basışlarını görür;
  keylogger'ların kullandığı yöntemdir ve güvenlik yazılımları tarafından işaretlenebilir.
- **Ek sinyaller (kanca değil, Windows bildirimleri):** ekran kilidi (`WTSRegisterSessionNotification` /
  oturum değişikliği), uyku-uyanma (`PowerModeChanged` / askıya alma bildirimi) ve kapanma (`SessionEnding`).
- Bu bilgiler cihazdan çıkmaz; gizlilik politikası değişmez ("hiçbir veri toplanmaz").

## Solution (öneri — onay bekliyor)

1. **Kapanma / uyku (karar gerektirmeyen kısım):**
   - Kayıt atomik olur: önce geçici dosyaya yazılır, sonra yerine konur (`File.Replace`); okunamayan dosya boş liste
     yerine yedekten okunur ve üstüne boş liste yazılmaz.
   - Süre tıkla değil saatle hesaplanır (başlangıç anı + geçen süre); tık yalnız ekranı günceller.
   - Kapanırken ve uykuya geçerken çalışan görev durdurulup kaydedilir; açılışta `isRunning` işareti temizlenir.
2. **Ayarlar düğmesi:** Alttaki `?` `+` `i` sırasına bir dişli düğmesi; açılan kutuda ayarlar. Ayarlar ayrı bir
   `settings.json`'da.
3. **Uzaklaşınca durdur:** Ayarlarda aç/kapa ve dakika.
   Karar (S11 → B): görev uzaklaşma algılandığı anda durdurulur; o ana kadar sayılan süre görevde kalır.
   Karar (S12 → A): dönüşte ya da uyanınca görev kendiliğinden başlamaz; kartta "Uzaklaştığınız için durduruldu"
   notu görünür, kullanıcı başlatınca kalkar.
   Karar (S13 → A): ayar ilk kurulumda kapalı; açılınca eşik 5 dakika (değiştirilebilir); ayar açıkken ekran kilidi
   görevi hemen durdurur. Uyku ve kapanma ayardan bağımsız her zaman durdurur. Davranış ayrıntıları MyEverythingWidget `docs/tasks/MEW-5/questions/` S11–S13 kartlarında (kartlar orada, panoda görünsün diye).

## Phase Breakdown

Gereksinim (T62): Plan onaylandı ("Başla"); üç faz yapılır, ekran görüntüleri orantı ve UI standartları için incelenir.

| Faz | İş | Durum |
|-----|----|-------|
| 1 | Atomik kayıt, saatle sayma, kapanma/uyku'da durdurma | 🟢 Tamamlandı |
| 2 | Ayarlar düğmesi ve `settings.json` | 🟢 Tamamlandı |
| 3 | Uzaklaşınca durdur (`GetLastInputInfo` + kilit/uyku bildirimleri) | 🟢 Tamamlandı |

Branch: `feature/TTW-18-afk-shutdown` (`feature/TTW-about-links-empty-state`'ten; master'a dokunulmaz).

### Faz 1 — Kapanma ve uyku

- `Services/AtomicFile.cs`: kayıt önce `tasks.json.tmp`'ye yazılır, diske boşaltılır (`Flush(true)`), sonra
  `File.Replace` ile yerine konur; önceki sürüm `tasks.json.bak` olarak kalır. `Replace` desteklenmezse yedek kopyalanıp
  yeni dosya taşınır.
- `StorageService.LoadTasksAsync`: `tasks.json` boş, yarım ya da bozuksa `tasks.json.bak` okunur. İkisi de
  okunamazsa dosya `tasks.unreadable-<zaman>.json` adıyla kenara alınır (sonraki kayıt üstüne yazamaz); kenara da
  alınamazsa o çalışmada kayıt durdurulur.
- `TaskService.InitializeAsync`: dosyada "çalışıyor" kalmış görev duraklatılır ve kaydedilir.
- `Timing/RunMonitor.cs`: süre saatten sayılır (tıklar kaçsa da kayıp yok). Uyku bildirimi (`PBT_APMSUSPEND`,
  modern standby için `RegisterSuspendResumeNotification`) görevi durdurur; bildirim kaçarsa iki tık arası 30 saniyeyi
  geçince uyku sayılır ve görev son tıkta durur. Saat geri alınırsa sayım yeni saatten sürer.
- `Interop/SessionEvents.cs`: pencereye gelen `WM_QUERYENDSESSION`/`WM_ENDSESSION`, `WM_POWERBROADCAST` ve
  `WM_WTSSESSION_CHANGE` mesajları (Windows'un kendi bildirimleri; kanca yok).
- Kapanırken (kapat düğmesi, Windows kapanması/oturum kapatma) çalışan görev o ana kadarki süreyle duraklatılıp
  kaydedilir. Çalışırken kayıt 10 saniyede bir yapılır (önce her saniyeydi); durdurma, kapanma ve uyku anında kaydeder.

### Faz 2 — Ayarlar

- Dişli düğmesi başlık çubuğunda, küçült düğmesinin solunda (Sticky Notes gibi). İlk denemede alt sırada `i`'nin
  yanındaydı; ekran görüntüsünde `+`'ya yapışık ve sağa yığılmış göründüğü için başlığa alındı, alt sıra `?` `+` `i`
  olarak simetrik kaldı.
- Ayarlar kutusu diğer kutularla aynı açık yeşil biçimde; içindeki denetimler Windows koyu temadayken de okunsun diye
  açık temada. Aç/kapa düğmesi "On/Off" yazar (Windows dili değil; uygulama İngilizce).
- `Settings/AppSettings.cs`, `Settings/SettingsStore.cs`: `settings.json`, `tasks.json` ile aynı klasörde, atomik
  kayıt; okunamazsa varsayılanlar.

### Faz 3 — Uzaklaşınca durdur

- `Timing/LastInputIdleClock.cs`: `GetLastInputInfo`; yalnız son girişin zamanı okunur, yalnız görev çalışırken ve ayar
  açıkken (her saniyelik tıkta). Klavye/fare kancası yok.
- S11 B: eşik dolunca görev o anda durur, o ana kadarki süre kalır. S12 A: kendiliğinden devam etmez; kartta
  "Paused while you were away" / "Paused when the PC was locked" / "Paused when the PC went to sleep" notu, görev
  başlatılınca kalkar. S13 A: varsayılan kapalı, 5 dakika (1–240), ayar açıkken kilit hemen durdurur.
- Gizlilik politikası ve README güncellendi (yalnız son giriş zamanı, cihazdan çıkmaz).

### Testler

- Birim: `tests/TaskTimerWidget.Tests/Storage`, `Timing`, `Settings` (yarım dosya, yedekten okuma, kenara alma,
  çalışıyor işareti, saatle sayma, uyku boşluğu, saat geri alma, uzaklaşma eşiği, kilit, uyku, ayar kaydı).
- Sandbox: ayar açılıp 1 dakikaya çekildi, görev başlatıldı, girdi kesildi; görev 60. saniyede durdu ve not göründü.
  Ekran görüntüleri: MyEverythingWidget `docs/tasks/MEW-5/screens/ttw18-*.png`.
- Doğrulanmayan: gerçek uyku, kilit ve Windows kapanması Sandbox'ta denenemedi (birim testleri ve kod yolu var);
  kullanıcının bilgisayarında denenecek.

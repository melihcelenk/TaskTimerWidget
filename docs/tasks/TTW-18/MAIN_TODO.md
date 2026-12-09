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

## Phase Breakdown (onaydan sonra)

| Faz | İş | Durum |
|-----|----|-------|
| 1 | Atomik kayıt, saatle sayma, kapanma/uyku'da durdurma (testlerle) | ⏳ Plan onayı bekliyor |
| 2 | Ayarlar düğmesi ve `settings.json` | ⏳ Plan onayı bekliyor |
| 3 | Uzaklaşınca durdur (`GetLastInputInfo` + kilit/uyku bildirimleri) | ⏳ Plan onayı bekliyor (S11–S13 cevaplandı) |

Branch: `feature/TTW-18-afk-shutdown` (`feature/TTW-about-links-empty-state`'ten; master'a dokunulmaz).

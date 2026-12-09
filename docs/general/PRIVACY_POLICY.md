# Privacy Policy for TaskTimerWidget

**Last Updated: December 10, 2026**

## Overview

TaskTimerWidget ("the App") is a simple task timer application for Windows. This Privacy Policy describes how the App handles your information.

## Information Collection and Use

**TaskTimerWidget does NOT collect, transmit, or share any personal data.**

### Local Data Storage

The App stores the following information **locally on your device only**:

- **Task Names**: The names you give to your tasks
- **Time Tracking Data**: Elapsed time for each task
- **Task Settings**: Order and state of your tasks
- **App Settings**: Whether "Pause when I'm away" is on and after how many minutes

All data is stored in a local JSON file at:
```
%LOCALAPPDATA%\TaskTimerWidget\Data\tasks.json
```

This data **never leaves your device** and is **not transmitted to any servers**.

### Away Pause (optional, off by default)

When you turn on "Pause when I'm away" in Settings, the App asks Windows how long ago the last keyboard or mouse input
was (the Windows `GetLastInputInfo` function) while a task is running, and it is told when the PC is locked. It does
not see which keys are pressed or where the mouse is, does not hook keyboard or mouse input, and does not store or send
any of this; it only pauses the running task.

### No Internet Connection Required

TaskTimerWidget operates entirely offline and does not:
- Connect to the internet
- Collect analytics or telemetry
- Track user behavior
- Share data with third parties
- Use cookies or similar tracking technologies

### Data Control

You have complete control over your data:
- All data is stored locally on your device
- You can delete all data by uninstalling the application
- You can manually access and modify the data file if needed

## Children's Privacy

TaskTimerWidget does not collect any personal information from anyone, including children under the age of 13.

## Changes to This Privacy Policy

We may update this Privacy Policy from time to time. Any changes will be posted on this page with an updated "Last Updated" date.

## Contact

If you have any questions about this Privacy Policy, please create an issue on our GitHub repository:
https://github.com/melihcelenk/TaskTimerWidget

## Consent

By using TaskTimerWidget, you consent to this Privacy Policy.

---

## Gizlilik Politikası (Türkçe)

**Son Güncelleme: 30 Ekim 2025**

## Genel Bakış

TaskTimerWidget ("Uygulama") Windows için basit bir görev zamanlayıcı uygulamasıdır. Bu Gizlilik Politikası, Uygulamanın bilgilerinizi nasıl işlediğini açıklar.

## Bilgi Toplama ve Kullanım

**TaskTimerWidget hiçbir kişisel veri toplamaz, iletmez veya paylaşmaz.**

### Yerel Veri Depolama

Uygulama aşağıdaki bilgileri **yalnızca cihazınızda yerel olarak** saklar:

- **Görev Adları**: Görevlerinize verdiğiniz isimler
- **Zaman Takip Verileri**: Her görev için geçen süre
- **Görev Ayarları**: Görevlerinizin sırası ve durumu

Tüm veriler yerel bir JSON dosyasında saklanır:
```
%LOCALAPPDATA%\TaskTimerWidget\Data\tasks.json
```

Bu veriler **asla cihazınızdan ayrılmaz** ve **hiçbir sunucuya iletilmez**.

### İnternet Bağlantısı Gerektirmez

TaskTimerWidget tamamen çevrimdışı çalışır ve:
- İnternete bağlanmaz
- Analitik veya telemetri toplamaz
- Kullanıcı davranışını takip etmez
- Üçüncü taraflarla veri paylaşmaz
- Çerez veya benzeri takip teknolojileri kullanmaz

### Veri Kontrolü

Verileriniz üzerinde tam kontrole sahipsiniz:
- Tüm veriler cihazınızda yerel olarak saklanır
- Uygulamayı kaldırarak tüm verileri silebilirsiniz
- Gerekirse veri dosyasına manuel olarak erişebilir ve değiştirebilirsiniz

## Çocukların Gizliliği

TaskTimerWidget, 13 yaşın altındaki çocuklar dahil olmak üzere kimseden kişisel bilgi toplamaz.

## Gizlilik Politikası Değişiklikleri

Bu Gizlilik Politikasını zaman zaman güncelleyebiliriz. Değişiklikler bu sayfada güncellenmiş "Son Güncelleme" tarihi ile yayınlanacaktır.

## İletişim

Bu Gizlilik Politikası hakkında sorularınız varsa, lütfen GitHub depomuzda bir issue oluşturun:
https://github.com/melihcelenk/TaskTimerWidget

## Onay

TaskTimerWidget'ı kullanarak bu Gizlilik Politikasını kabul etmiş olursunuz.

using Microsoft.Win32;

namespace HwidChanger;

internal static class L
{
	private const string REG_PATH = "Software\\HwidChanger";

	public static readonly string[] Supported = new string[12]
	{
		"en", "uk", "de", "fr", "es", "pt", "it", "pl", "tr", "ko",
		"ja", "ru"
	};

	public static string Lang = "en";

	public static string CurrentHwid => T("CURRENT HWID", "ТЕКУЩИЙ HWID", "ПОТОЧНИЙ HWID", "AKTUELLE HWID", "MEVCUT HWID", "AKTUALNY HWID", "HWID ACTUEL", "HWID ACTUAL", "HWID ATUAL", "현재 HWID", "HWID ATTUALE", "現在のHWID");

	public static string BuySubscription => T("Subscription", "Подписка", "Підписка", "Abonnement", "Abonelik", "Subskrypcja", "Abonnement", "Suscripción", "Assinatura", "구독", "Abbonamento", "サブスクリプション");

	public static string ChangeHwid => T("Change HWID", "Сменить HWID", "Змінити HWID", "HWID ändern", "HWID Değiştir", "Zmień HWID", "Changer HWID", "Cambiar HWID", "Mudar HWID", "HWID 변경", "Cambia HWID", "HWIDを変更");

	public static string Restore => T("Restore", "Восстановить", "Відновити", "Wiederherstellen", "Geri Yükle", "Przywróć", "Restaurer", "Restaurar", "Restaurar", "복원", "Ripristina", "復元");

	public static string BackupCreated => T("✓ Backup created", "✓ Резервная копия создана", "✓ Резервну копію створено", "✓ Backup erstellt", "✓ Yedek oluşturuldu", "✓ Utworzono kopię", "✓ Sauvegarde créée", "✓ Respaldo creado", "✓ Backup criado", "✓ 백업 생성됨", "✓ Backup creato", "✓ バックアップ作成済み");

	public static string AdminRunAs => T("Run as administrator", "Запустите от имени администратора", "Запустіть від імені адміністратора", "Als Administrator ausführen", "Yönetici olarak çalıştırın", "Uruchom jako administrator", "Exécuter en administrateur", "Ejecutar como administrador", "Executar como administrador", "관리자 권한으로 실행", "Esegui come amministratore", "管理者として実行");

	public static string AdminRequired => T("Administrator rights required", "Нужны права администратора", "Потрібні права адміністратора", "Administratorrechte erforderlich", "Yönetici hakları gerekli", "Wymagane uprawnienia administratora", "Droits administrateur requis", "Se requieren permisos de administrador", "Permissões de administrador necessárias", "관리자 권한이 필요합니다", "Richiesti privilegi di amministratore", "管理者権限が必要です");

	public static string HwidChanged => T("HWID changed — reboot your PC to apply", "HWID изменён — перезагрузите ПК", "HWID змінено — перезавантажте ПК", "HWID geändert — PC neu starten", "HWID değiştirildi — PC'yi yeniden başlatın", "HWID zmieniony — uruchom ponownie PC", "HWID modifié — redémarrez votre PC", "HWID cambiado — reinicia tu PC", "HWID alterado — reinicie o PC", "HWID 변경 완료 — PC를 재부팅하세요", "HWID modificato — riavvia il PC", "HWIDを変更しました — PCを再起動してください");

	public static string SelectedChanged => T("Selected fields changed — reboot your PC", "Выбранные поля изменены — перезагрузите ПК", "Вибрані поля змінено — перезавантажте ПК", "Ausgewählte Felder geändert — PC neu starten", "Seçili alanlar değiştirildi — PC'yi yeniden başlatın", "Wybrane pola zmienione — uruchom ponownie PC", "Champs modifiés — redémarrez votre PC", "Campos cambiados — reinicia tu PC", "Campos alterados — reinicie o PC", "선택 항목 변경됨 — PC를 재부팅하세요", "Campi modificati — riavvia il PC", "選択項目を変更しました — PCを再起動してください");

	public static string RestoredFrom => T("Restored (reboot PC): ", "Восстановлено (перезагрузите ПК): ", "Відновлено (перезавантажте ПК): ", "Wiederhergestellt (PC neu starten): ", "Geri yüklendi (PC'yi yeniden başlatın): ", "Przywrócono (restart PC): ", "Restauré (redémarrez le PC) : ", "Restaurado (reinicia el PC): ", "Restaurado (reinicie o PC): ", "복원 완료 (PC 재부팅): ", "Ripristinato (riavvia il PC): ", "復元完了（PC再起動）: ");

	public static string NoBackups => T("No backups", "Нет бэкапов", "Немає бекапів", "Keine Backups", "Yedek yok", "Brak kopii", "Aucune sauvegarde", "Sin respaldos", "Sem backups", "백업 없음", "Nessun backup", "バックアップなし");

	public static string LoadingBackups => T("Loading backups...", "Загрузка бэкапов...", "Завантаження бекапів...", "Backups werden geladen...", "Yedekler yükleniyor...", "Ładowanie kopii...", "Chargement des sauvegardes...", "Cargando respaldos...", "Carregando backups...", "백업 불러오는 중...", "Caricamento backup...", "バックアップを読み込み中...");

	public static string NothingSelected => T("Nothing selected", "Ничего не выбрано", "Нічого не вибрано", "Nichts ausgewählt", "Hiçbir şey seçilmedi", "Nic nie wybrano", "Rien sélectionné", "Nada seleccionado", "Nada selecionado", "선택된 항목 없음", "Nulla selezionato", "項目が選択されていません");

	public static string ReadError => T("Read error: ", "Ошибка чтения: ", "Помилка читання: ", "Lesefehler: ", "Okuma hatası: ", "Błąd odczytu: ", "Erreur de lecture : ", "Error de lectura: ", "Erro de leitura: ", "읽기 오류: ", "Errore di lettura: ", "読み込みエラー: ");

	public static string Error => T("Error: ", "Ошибка: ", "Помилка: ", "Fehler: ", "Hata: ", "Błąd: ", "Erreur : ", "Error: ", "Erro: ", "오류: ", "Errore: ", "エラー: ");

	public static string DlgTitle => T("What to change?", "Что менять?", "Що змінювати?", "Was soll geändert werden?", "Ne değiştirilsin?", "Co zmienić?", "Que modifier ?", "¿Qué cambiar?", "O que alterar?", "무엇을 변경할까요?", "Cosa modificare?", "何を変更しますか？");

	public static string DlgSub => T("Pick components to change — current values are saved to backup.", "Выберите компоненты — текущие значения сохранятся в бэкап.", "Виберіть компоненти — поточні значення збережуться в бекап.", "Wählen Sie Komponenten — aktuelle Werte werden gesichert.", "Değiştirilecek bileşenleri seçin — mevcut değerler yedeklenir.", "Wybierz komponenty — obecne wartości zostaną zapisane w kopii.", "Choisissez les composants — les valeurs actuelles seront sauvegardées.", "Elige los componentes — los valores actuales se guardarán en respaldo.", "Escolha os componentes — os valores atuais serão salvos no backup.", "변경할 항목을 선택하세요 — 현재 값은 백업에 저장됩니다.", "Scegli i componenti — i valori attuali verranno salvati nel backup.", "変更する項目を選択してください — 現在の値はバックアップされます。");

	public static string DlgSelectAll => T("Select all", "Выбрать всё", "Вибрати все", "Alle auswählen", "Tümünü seç", "Zaznacz wszystko", "Tout sélectionner", "Seleccionar todo", "Selecionar tudo", "모두 선택", "Seleziona tutto", "すべて選択");

	public static string DlgChange => T("Change", "Сменить", "Змінити", "Ändern", "Değiştir", "Zmień", "Modifier", "Cambiar", "Alterar", "변경", "Cambia", "変更");

	public static string DlgChangeAll => T("Change all", "Сменить всё", "Змінити все", "Alle ändern", "Tümünü değiştir", "Zmień wszystko", "Tout modifier", "Cambiar todo", "Alterar tudo", "모두 변경", "Cambia tutto", "すべて変更");

	public static string DlgCancel => T("Cancel", "Отмена", "Скасувати", "Abbrechen", "İptal", "Anuluj", "Annuler", "Cancelar", "Cancelar", "취소", "Annulla", "キャンセル");

	public static string DlgComputerName => T("Computer name", "Имя компьютера", "Ім'я комп'ютера", "Computername", "Bilgisayar adı", "Nazwa komputera", "Nom de l'ordinateur", "Nombre del equipo", "Nome do computador", "컴퓨터 이름", "Nome computer", "コンピューター名");

	public static string DlgMacAddresses => T("MAC addresses", "MAC-адреса", "MAC-адреси", "MAC-Adressen", "MAC adresleri", "Adresy MAC", "Adresses MAC", "Direcciones MAC", "Endereços MAC", "MAC 주소", "Indirizzi MAC", "MACアドレス");

	public static string DlgDiskSerials => T("Disk serials", "Серийники дисков", "Серійники дисків", "Datenträger-Seriennummern", "Disk seri numaraları", "Numery seryjne woluminów", "Numéros de série des disques", "Series de discos", "Seriais dos discos", "디스크 시리얼", "Seriali dischi", "ディスクシリアル");

	public static string DlgDiskId => T("Disk ID (MBR/GPT)", "ID диска (MBR/GPT)", "ID диска (MBR/GPT)", "Datenträger-ID (MBR/GPT)", "Disk Kimliği (MBR/GPT)", "ID dysku (MBR/GPT)", "ID de disque (MBR/GPT)", "ID de disco (MBR/GPT)", "ID do disco (MBR/GPT)", "디스크 ID (MBR/GPT)", "ID disco (MBR/GPT)", "ディスクID (MBR/GPT)");

	public static string DlgDiskIdHint => T("non-system data disks only", "только несистемные data-диски", "лише несистемні data-диски", "nur Nicht-System-Datenlaufwerke", "yalnızca sistem dışı veri diskleri", "tylko niesystemowe dyski danych", "disques de données non système uniquement", "solo discos de datos no del sistema", "apenas discos de dados não do sistema", "비시스템 데이터 디스크 전용", "solo dischi dati non di sistema", "非システムデータディスクのみ");

	public static string DlgDiskIdChecking => T("checking disks...", "проверка дисков...", "перевірка дисків...", "Laufwerke werden geprüft...", "diskler kontrol ediliyor...", "sprawdzanie dysków...", "vérification des disques...", "comprobando discos...", "verificando discos...", "디스크 확인 중...", "controllo dischi...", "ディスクを確認中...");

	public static string DlgDiskIdNone => T("system disk only (protected)", "только системный диск (защищён)", "лише системний диск (захищено)", "nur Systemlaufwerk (geschützt)", "yalnızca sistem diski (korumalı)", "tylko dysk systemowy (chroniony)", "disque système uniquement (protégé)", "solo disco del sistema (protegido)", "apenas disco do sistema (protegido)", "시스템 디스크만 있음 (보호됨)", "solo disco di sistema (protetto)", "システムディスクのみ（保護）");

	public static string DlgDiskIdBitlocker => T("skipped (BitLocker / protected)", "пропущено (BitLocker / защищено)", "пропущено (BitLocker / захищено)", "übersprungen (BitLocker / geschützt)", "atlandı (BitLocker / korumalı)", "pominięto (BitLocker / chronione)", "ignoré (BitLocker / protégé)", "omitido (BitLocker / protegido)", "ignorado (BitLocker / protegido)", "건너뜀 (BitLocker / 보호됨)", "ignorato (BitLocker / protetto)", "スキップ（BitLocker／保護）");

	public static string DlgDiskIdReadyFmt => T("{0} data disk(s) (safe)", "несистемных дисков: {0} (безопасно)", "несистемних дисків: {0} (безпечно)", "{0} Datenlaufwerk(e) (sicher)", "{0} veri diski (güvenli)", "dyski danych: {0} (bezpieczne)", "{0} disque(s) de données (sûr)", "{0} disco(s) de datos (seguro)", "{0} disco(s) de dados (seguro)", "데이터 디스크 {0}개 (안전)", "{0} disco/i dati (sicuro)", "データディスク {0}台（安全）");

	public static string DlgMacHint => T("NetworkAddress on every physical NIC", "NetworkAddress всех физических NIC", "NetworkAddress усіх фізичних NIC", "NetworkAddress aller physischen NICs", "Tüm fiziksel ağ kartları", "NetworkAddress fizycznych kart NIC", "NetworkAddress de chaque carte réseau physique", "NetworkAddress en cada tarjeta física", "NetworkAddress em cada placa de rede física", "모든 물리적 네트워크 어댑터", "NetworkAddress su ogni scheda fisica", "全物理NICのNetworkAddress");

	public static string DlgRestartNet => T("Restart network adapters", "Перезапустить сетевые адаптеры", "Перезапустити мережеві адаптери", "Netzwerkadapter neu starten", "Ağ bağdaştırıcılarını yeniden başlat", "Uruchom ponownie karty sieciowe", "Redémarrer les cartes réseau", "Reiniciar adaptadores de red", "Reiniciar adaptadores de rede", "네트워크 어댑터 재시작", "Riavvia schede di rete", "ネットワークアダプターを再起動");

	public static string DlgRestartNetHint => T("Required for new MACs to take effect", "Нужно чтобы новые MAC применились", "Потрібно для застосування нових MAC", "Erforderlich für neue MAC-Adressen", "Yeni MAC adresleri için gerekli", "Wymagane do zastosowania MAC", "Requis pour appliquer les nouvelles adresses MAC", "Necesario para aplicar las nuevas MAC", "Necessário para aplicar os novos MACs", "새 MAC 주소 적용에 필요", "Necessario per applicare i nuovi MAC", "新しいMACの適用に必要");

	public static string DiskIdVerifyFailed => T("Disk ID change could not be verified and was rolled back. Other components were updated.", "Смена ID диска не прошла проверку и была откачена. Остальные компоненты обновлены.", "Зміна ID диска не пройшла перевірку і була відкочена. Інші компоненти оновлено.", "Datenträger-ID konnte nicht bestätigt werden und wurde zurückgesetzt. Andere Felder aktualisiert.", "Disk kimliği doğrulanamadı ve geri alındı. Diğer bileşenler güncellendi.", "Nie udało się zweryfikować ID dysku — cofnięto. Pozostałe komponenty zaktualizowano.", "L'ID de disque n'a pas pu être vérifié et a été annulé. Les autres composants ont été mis à jour.", "No se pudo verificar el ID del disco y se revirtió. Los demás componentes se actualizaron.", "O ID do disco não pôde ser verificado e foi revertido. Os demais componentes foram atualizados.", "디스크 ID 변경을 확인할 수 없어 롤백되었습니다. 다른 항목은 업데이트되었습니다.", "Impossibile verificare l'ID disco; ripristinato. Gli altri componenti sono stati aggiornati.", "ディスクIDの変更を確認できずロールバックしました。他の項目は更新済みです。");

	public static string DiagSaveHint => T("You are offline. Save the diagnostics report and send it to support so we can help.", "Нет связи с сервером. Сохраните отчёт диагностики и отправьте в поддержку.", "Немає зв'язку з сервером. Збережіть звіт діагностики та надішліть у підтримку.", "Offline. Speichern Sie den Diagnosebericht und senden Sie ihn an den Support.", "Çevrimdışısınız. Tanı raporunu kaydedip desteğe gönderin.", "Brak połączenia. Zapisz raport diagnostyczny i wyślij do wsparcia.", "Vous êtes hors ligne. Enregistrez le rapport de diagnostic et envoyez-le au support.", "Sin conexión. Guarda el informe de diagnóstico y envíalo al soporte.", "Você está offline. Salve o relatório de diagnóstico e envie ao suporte.", "오프라인 상태입니다. 진단 리포트를 저장해 고객지원에 보내주세요.", "Sei offline. Salva il report diagnostico e invialo al supporto.", "オフラインです。診断レポートを保存してサポートに送信してください。");

	public static string DiskRiskCancel => T("Cancel", "Отмена", "Скасувати", "Abbrechen", "İptal", "Anuluj", "Annuler", "Cancelar", "Cancelar", "취소", "Annulla", "キャンセル");

	public static string DiskRiskDeclined => T("Disk ID change cancelled", "Смена ID диска отменена", "Зміну ID диска скасовано", "Änderung abgebrochen", "Disk kimliği değişikliği iptal edildi", "Zmiana ID dysku anulowana", "Modification de l'ID disque annulée", "Cambio de ID de disco cancelado", "Alteração do ID do disco cancelada", "디스크 ID 변경 취소됨", "Modifica ID disco annullata", "ディスクIDの変更をキャンセルしました");

	public static string RestoreNewerTitle => T("Older app version", "Устаревшая версия приложения", "Застаріла версія застосунку", "Ältere App-Version", "Eski uygulama sürümü", "Starsza wersja aplikacji", "Version plus ancienne", "Versión antigua", "Versão mais antiga", "이전 앱 버전", "Versione app precedente", "古いアプリバージョン");

	public static string CommonContinue => T("Continue", "Продолжить", "Продовжити", "Fortfahren", "Devam et", "Kontynuuj", "Continuer", "Continuar", "Continuar", "계속", "Continua", "続行");

	public static string RestoreNewerSchema => T("This backup was created by a newer version of the app. Some items may not be fully restored. Update the app for a complete restore.\r\n\r\nContinue anyway?", "Этот бэкап создан более новой версией приложения. Часть параметров может быть восстановлена не полностью. Обновите приложение для полного отката.\r\n\r\nВсё равно продолжить?", "Цей бекап створено новішою версією застосунку. Частина параметрів може відновитися не повністю. Оновіть застосунок.\r\n\r\nУсе одно продовжити?", "Dieses Backup wurde von einer neueren Version erstellt. Einige Werte werden ggf. nicht vollständig wiederhergestellt.\r\n\r\nTrotzdem fortfahren?", "Bu yedek daha yeni bir sürümle oluşturuldu. Bazı ayarlar tam geri yüklenmeyebilir.\r\n\r\nYine de devam edilsin mi?", "Ta kopia została utworzona przez nowszą wersję aplikacji. Część parametrów może nie zostać w pełni przywrócona.\r\n\r\nKontynuować mimo to?", "Cette sauvegarde a été créée par une version plus récente. Certains éléments risquent de ne pas être restaurés entièrement.\r\n\r\nContinuer quand même ?", "Este respaldo fue creado con una versión más reciente. Es posible que algunos elementos no se restauren por completo.\r\n\r\n¿Continuar de todos modos?", "Este backup foi criado por uma versão mais recente. Alguns itens podem não ser restaurados completamente.\r\n\r\nContinuar mesmo assim?", "이 백업은 더 최신 버전에서 생성되었습니다. 일부 항목이 완전히 복원되지 않을 수 있습니다.\r\n\r\n계속 진행하시겠습니까?", "Questo backup è stato creato con una versione più recente. Alcuni elementi potrebbero non essere ripristinati completamente.\r\n\r\nContinuare comunque?", "このバックアップは新しいバージョンで作成されました。一部項目が完全に復元されない場合があります。\r\n\r\nこのまま続行しますか？");

	public static string ProgressReading => T("Reading state...", "Чтение состояния...", "Читання стану...", "Status wird gelesen...", "Durum okunuyor...", "Odczytywanie stanu...", "Lecture de l'état...", "Leyendo estado...", "Lendo estado...", "상태 읽는 중...", "Lettura stato...", "状態を読み込み中...");

	public static string ProgressGenerating => T("Generating new IDs...", "Генерация новых ID...", "Генерація нових ID...", "Neue IDs werden erzeugt...", "Yeni kimlikler üretiliyor...", "Generowanie nowych ID...", "Génération des nouveaux ID...", "Generando nuevos ID...", "Gerando novos IDs...", "새 ID 생성 중...", "Generazione nuovi ID...", "新しいIDを生成中...");

	public static string ProgressWriting => T("Writing:", "Запись:", "Запис:", "Schreiben:", "Yazılıyor:", "Zapisywanie:", "Écriture :", "Escribiendo:", "Gravando:", "기록 중:", "Scrittura:", "書き込み中:");

	public static string ProgressRestartingNet => T("Restarting network...", "Перезапуск сети...", "Перезапуск мережі...", "Netzwerk wird neu gestartet...", "Ağ yeniden başlatılıyor...", "Restartowanie sieci...", "Redémarrage réseau...", "Reiniciando red...", "Reiniciando rede...", "네트워크 재시작 중...", "Riavvio rete...", "ネットワーク再起動中...");

	public static string ProgressRefreshing => T("Refreshing...", "Обновление данных...", "Оновлення даних...", "Aktualisierung...", "Yenileniyor...", "Odświeżanie...", "Actualisation...", "Actualizando...", "Atualizando...", "새로 고치는 중...", "Aggiornamento...", "更新中...");

	public static string ProgressDone => T("Done", "Готово", "Готово", "Fertig", "Tamamlandı", "Gotowe", "Terminé", "Listo", "Concluído", "완료", "Fatto", "完了");

	public static string ProgressContactingServer => T("Contacting server...", "Связь с сервером...", "Зв'язок із сервером...", "Verbindung zum Server...", "Sunucuya bağlanılıyor...", "Łączenie z serwerem...", "Connexion au serveur...", "Contactando servidor...", "Conectando ao servidor...", "서버 연결 중...", "Contatto server...", "サーバーに接続中...");

	public static string NeedsPayment => T("Out of changes — please top up your balance", "Закончились смены — пополните баланс", "Закінчилися зміни — поповніть баланс", "Keine Änderungen übrig — bitte Guthaben aufladen", "Değişiklik hakkı bitti — bakiye yükleyin", "Brak zmian — doładuj konto", "Plus de changements — rechargez votre solde", "Sin cambios disponibles — recarga tu saldo", "Sem alterações restantes — recarregue seu saldo", "변경 횟수 소진 — 잔액을 충전하세요", "Modifiche esaurite — ricarica il saldo", "変更回数がありません — 残高を追加してください");

	public static string RestoreDlgTitle => T("Pick a snapshot to restore", "Выберите состояние для восстановления", "Виберіть стан для відновлення", "Snapshot zum Wiederherstellen wählen", "Geri yüklenecek yedeği seçin", "Wybierz kopię do przywrócenia", "Choisir une sauvegarde à restaurer", "Elige un respaldo para restaurar", "Escolha um backup para restaurar", "복원할 스냅샷을 선택하세요", "Scegli uno snapshot da ripristinare", "復元するスナップショットを選択");

	public static string RestoreDlgSub => T("ORIGIN is your initial state. Other rows are pre-change snapshots.", "ORIGIN — исходное состояние. Остальные — снэпшоты до каждой смены.", "ORIGIN — початковий стан. Інші — знімки до кожної зміни.", "ORIGIN ist der Ausgangszustand. Weitere Zeilen sind Snapshots vor jeder Änderung.", "ORIGIN ilk durumunuzdur. Diğer satırlar her değişiklik öncesi yedeklerdir.", "ORIGIN to stan początkowy. Pozostałe to kopie przed każdą zmianą.", "ORIGIN est votre état initial. Les autres lignes sont des sauvegardes avant changement.", "ORIGIN es tu estado inicial. Las demás filas son respaldos previos a cada cambio.", "ORIGIN é o estado inicial. As outras linhas são backups antes de cada alteração.", "ORIGIN은 초기 상태입니다. 나머지 항목은 각 변경 전 백업입니다.", "ORIGIN è lo stato iniziale. Le altre righe sono backup precedenti a ogni modifica.", "ORIGINは初期状態です。その他は変更前のスナップショットです。");

	public static string RestoreClickToApply => T("click to restore", "клик для восстановления", "клік для відновлення", "Klick zum Wiederherstellen", "geri yüklemek için tıklayın", "kliknij, aby przywrócić", "cliquer pour restaurer", "clic para restaurar", "clique para restaurar", "클릭하여 복원", "clicca per ripristinare", "クリックして復元");

	public static string RestoreEmpty => T("no data", "нет данных", "немає даних", "keine Daten", "veri yok", "brak danych", "aucune donnée", "sin datos", "sem dados", "데이터 없음", "nessun dato", "データなし");

	public static string Loading => T("Loading...", "Загрузка...", "Завантаження...", "Wird geladen...", "Yükleniyor...", "Ładowanie...", "Chargement...", "Cargando...", "Carregando...", "불러오는 중...", "Caricamento...", "読み込み中...");

	public static string PagePrev => T("Prev", "Назад", "Назад", "Zurück", "Önceki", "Wstecz", "Préc.", "Ant.", "Ant.", "이전", "Prec.", "前へ");

	public static string PageNext => T("Next", "Далее", "Далі", "Weiter", "Sonraki", "Dalej", "Suiv.", "Sig.", "Próx.", "다음", "Succ.", "次へ");

	public static string Connecting => T("Connecting", "Соединение", "З'єднання", "Verbinden", "Bağlanıyor", "Łączenie", "Connexion", "Conectando", "Conectando", "연결 중", "Connessione", "接続中");

	public static string UidLabel => "UID:";

	public static string UidCopied => T("UID copied", "UID скопирован", "UID скопійовано", "UID kopiert", "UID kopyalandı", "Skopiowano UID", "UID copié", "UID copiado", "UID copiado", "UID 복사됨", "UID copiato", "UIDをコピーしました");

	public static string HwidCopied => T("HWID copied", "HWID скопирован", "HWID скопійовано", "HWID kopiert", "HWID kopyalandı", "Skopiowano HWID", "HWID copié", "HWID copiado", "HWID copiado", "HWID 복사됨", "HWID copiato", "HWIDをコピーしました");

	public static string AvailableChanges => T("Changes available:", "Доступно замен:", "Доступно замін:", "Verfügbare Änderungen:", "Kalan değişiklik:", "Dostępne zmiany:", "Changements dispo :", "Cambios disponibles:", "Alterações disponíveis:", "남은 변경 횟수:", "Modifiche disponibili:", "利用可能な変更回数:");

	public static string AvailableUnlimited => T("Available: ∞", "Доступно: ∞", "Доступно: ∞", "Verfügbar: ∞", "Kalan: ∞", "Dostępne: ∞", "Disponible : ∞", "Disponible: ∞", "Disponível: ∞", "사용 가능: ∞", "Disponibili: ∞", "利用可能: ∞");

	public static string SubscriptionUntil => T("until", "до", "до", "bis", "bitiş", "do", "jusqu'au", "hasta", "até", "만료:", "fino al", "期限:");

	public static string UnlimitedSymbol => "∞";

	public static string UpdateAvailableFmt => T("Version {0} available", "Доступна версия {0}", "Доступна версія {0}", "Version {0} verfügbar", "Sürüm {0} mevcut", "Dostępna wersja {0}", "Version {0} disponible", "Versión {0} disponible", "Versão {0} disponível", "버전 {0} 사용 가능", "Versione {0} disponibile", "バージョン {0} が利用可能");

	public static string UpdateAvailShortFmt => T("v{0} available", "Доступна v{0}", "Доступна v{0}", "v{0} verfügbar", "v{0} mevcut", "Dostępna v{0}", "v{0} dispo", "v{0} disponible", "v{0} disponível", "v{0} 사용 가능", "v{0} disponibile", "v{0} 利用可能");

	public static string UpdateAction => T("Update", "Обновить", "Оновити", "Aktualisieren", "Güncelle", "Aktualizuj", "Mettre à jour", "Actualizar", "Atualizar", "업데이트", "Aggiorna", "更新");

	public static string NoInternet => T("No internet connection — check your network or VPN", "Нет подключения к интернету — проверьте сеть или VPN", "Немає підключення до інтернету — перевірте мережу або VPN", "Keine Internetverbindung — Netzwerk oder VPN prüfen", "İnternet bağlantısı yok — ağ veya VPN kontrol edin", "Brak połączenia z internetem — sprawdź sieć lub VPN", "Pas de connexion Internet — vérifiez le réseau ou le VPN", "Sin conexión a Internet — comprueba tu red o VPN", "Sem conexão com a internet — verifique a rede ou VPN", "인터넷 연결 없음 — 네트워크 또는 VPN을 확인하세요", "Nessuna connessione Internet — controlla rete o VPN", "インターネット未接続 — ネットワークまたはVPNを確認してください");

	public static string DiagTitle => T("Diagnostics", "Диагностика", "Діагностика", "Diagnose", "Tanılama", "Diagnostyka", "Diagnostic", "Diagnóstico", "Diagnóstico", "진단", "Diagnostica", "診断");

	public static string DiagReportLink => T("Report", "Отчёт", "Звіт", "Bericht", "Rapor", "Raport", "Rapport", "Informe", "Relatório", "리포트", "Report", "レポート");

	public static string DiagIntro => T("Error & connection report for support. Send directly, or copy/save and send manually if there is no connection.", "Отчёт об ошибке и подключении для поддержки. Отправьте напрямую, либо скопируйте/сохраните и отправьте вручную, если нет связи.", "Звіт про помилку та підключення для підтримки. Надішліть напряму або скопіюйте/збережіть і надішліть вручну.", "Fehler- und Verbindungsbericht für den Support. Direkt senden oder kopieren/speichern und manuell senden.", "Destek için hata ve bağlantı raporu. Doğrudan gönderin veya bağlantı yoksa kopyalayıp/kaydedip manuel gönderin.", "Raport błędu i połączenia dla wsparcia. Wyślij bezpośrednio lub skopiuj/zapisz i wyślij ręcznie.", "Rapport d'erreur et de connexion pour le support. Envoyez-le directement, ou copiez/enregistrez-le hors ligne.", "Informe de error y conexión para soporte. Envíalo directamente o cópialo/guárdalo si no hay conexión.", "Relatório de erro e conexão para o suporte. Envie diretamente ou copie/salve caso esteja sem conexão.", "고객지원용 오류 및 연결 리포트입니다. 직접 전송하거나 오프라인인 경우 복사/저장해 수동으로 보내세요.", "Report di errore e connessione per il supporto. Invialo direttamente oppure copialo/salvalo se sei offline.", "サポート用のエラー・接続レポートです。直接送信するか、オフライン時はコピー／保存して手動でお送りください。");

	public static string DiagCollecting => T("Collecting diagnostics — Copy/Save already available...", "Сбор диагностики — Копировать/Сохранить уже доступны...", "Збір діагностики — Копіювати/Зберегти вже доступні...", "Diagnose läuft — Kopieren/Speichern bereits verfügbar...", "Tanılama toplanıyor — Kopyala/Kaydet hazır...", "Zbieranie diagnostyki — Kopiuj/Zapisz już dostępne...", "Collecte du diagnostic — Copier/Enregistrer déjà disponibles...", "Recopilando diagnóstico — Copiar/Guardar ya disponibles...", "Coletando diagnóstico — Copiar/Salvar já disponíveis...", "진단 수집 중 — 복사/저장은 이미 사용 가능합니다...", "Raccolta diagnostica — Copia/Salva già disponibili...", "診断情報を収集中 — コピー／保存はすぐ利用できます...");

	public static string DiagReady => T("Diagnostics collected", "Диагностика собрана", "Діагностику зібрано", "Diagnose abgeschlossen", "Tanılama tamamlandı", "Diagnostyka zebrana", "Diagnostic collecté", "Diagnóstico recopilado", "Diagnóstico coletado", "진단 수집 완료", "Diagnostica raccolta", "診断情報の収集完了");

	public static string DiagCopy => T("Copy", "Копировать", "Копіювати", "Kopieren", "Kopyala", "Kopiuj", "Copier", "Copiar", "Copiar", "복사", "Copia", "コピー");

	public static string DiagSave => T("Save...", "Сохранить...", "Зберегти...", "Speichern...", "Kaydet...", "Zapisz...", "Enregistrer...", "Guardar...", "Salvar...", "저장...", "Salva...", "保存...");

	public static string DiagSend => T("Send to support", "Отправить в поддержку", "Надіслати в підтримку", "An Support senden", "Desteğe gönder", "Wyślij do wsparcia", "Envoyer au support", "Enviar a soporte", "Enviar ao suporte", "지원팀에 전송", "Invia al supporto", "サポートへ送信");

	public static string DiagClose => T("Close", "Закрыть", "Закрити", "Schließen", "Kapat", "Zamknij", "Fermer", "Cerrar", "Fechar", "닫기", "Chiudi", "閉じる");

	public static string DiagCopied => T("Log copied to clipboard", "Журнал скопирован в буфер обмена", "Журнал скопійовано в буфер обміну", "Protokoll in Zwischenablage kopiert", "Günlük panoya kopyalandı", "Skopiowano log do schowka", "Journal copié dans le presse-papiers", "Registro copiado al portapapeles", "Log copiado para a área de transferência", "로그가 클립보드에 복사됨", "Log copiato negli appunti", "ログをクリップボードにコピーしました");

	public static string DiagCopyFailed => T("Clipboard busy — use Save... instead", "Буфер обмена занят — используйте «Сохранить...»", "Буфер обміну зайнятий — використайте «Зберегти...»", "Zwischenablage belegt — bitte «Speichern...» nutzen", "Pano meşgul — «Kaydet...» kullanın", "Schowek zajęty — użyj «Zapisz...»", "Presse-papiers occupé — utilisez « Enregistrer... »", "Portapapeles ocupado — usa «Guardar...»", "Área de transferência ocupada — use «Salvar...»", "클립보드 사용 중 — «저장...»을 사용하세요", "Appunti occupati — usa «Salva...»", "クリップボード使用中 — 「保存...」を使用してください");

	public static string DiagSaved => T("Log saved", "Журнал сохранён", "Журнал збережено", "Protokoll gespeichert", "Günlük kaydedildi", "Zapisano log", "Journal enregistré", "Registro guardado", "Log salvo", "로그 저장됨", "Log salvato", "ログを保存しました");

	public static string DiagSaveFailed => T("Failed to save file: ", "Не удалось сохранить файл: ", "Не вдалося зберегти файл: ", "Speichern fehlgeschlagen: ", "Dosya kaydedilemedi: ", "Nie udało się zapisać pliku: ", "Échec de l'enregistrement : ", "Error al guardar el archivo: ", "Falha ao salvar arquivo: ", "파일 저장 실패: ", "Impossibile salvare il file: ", "ファイルの保存に失敗: ");

	public static string DiagSending => T("Sending...", "Отправка...", "Надсилання...", "Wird gesendet...", "Gönderiliyor...", "Wysyłanie...", "Envoi...", "Enviando...", "Enviando...", "전송 중...", "Invio...", "送信中...");

	public static string DiagSent => T("Sent to support", "Отправлено в поддержку", "Надіслано в підтримку", "An Support gesendet", "Desteğe gönderildi", "Wysłano do wsparcia", "Envoyé au support", "Enviado a soporte", "Enviado ao suporte", "지원팀에 전송 완료", "Inviato al supporto", "サポートへ送信しました");

	public static string DiagSendFailed => T("Couldn't send ({0}). Copy or save the report and send it to support manually.", "Не удалось отправить ({0}). Скопируйте или сохраните отчёт и отправьте в поддержку вручную.", "Не вдалося надіслати ({0}). Скопіюйте або збережіть звіт і надішліть у підтримку вручну.", "Senden fehlgeschlagen ({0}). Bericht kopieren oder speichern und manuell senden.", "Gönderilemedi ({0}). Raporu kopyalayıp veya kaydedip desteğe manuel gönderin.", "Nie udało się wysłać ({0}). Skopiuj lub zapisz raport i wyślij do wsparcia ręcznie.", "Échec de l'envoi ({0}). Copiez ou enregistrez le rapport et envoyez-le manuellement au support.", "No se pudo enviar ({0}). Copia o guarda el informe y envíalo manualmente a soporte.", "Não foi possível enviar ({0}). Copie ou salve o relatório e envie manualmente ao suporte.", "전송 실패 ({0}). 리포트를 복사하거나 저장해 지원팀에 직접 보내주세요.", "Invio non riuscito ({0}). Copia o salva il report e invialo manualmente al supporto.", "送信できませんでした ({0})。レポートをコピーまたは保存してサポートへ手動で送信してください。");

	public static string UpdateRequired => T("Update required for correct operation", "Обновление обязательно для корректной работы", "Оновлення обов'язкове для коректної роботи", "Update für den Betrieb erforderlich", "Doğru çalışma için güncelleme gerekli", "Aktualizacja wymagana do działania", "Mise à jour requise pour continuer", "Actualización requerida para funcionar", "Atualização obrigatória para continuar", "정상 작동을 위해 업데이트가 필요합니다", "Aggiornamento richiesto per continuare", "正常に動作させるには更新が必要です");

	public static string UpdateNow => T("Update now", "Обновить сейчас", "Оновити зараз", "Jetzt aktualisieren", "Şimdi güncelle", "Aktualizuj teraz", "Mettre à jour", "Actualizar ahora", "Atualizar agora", "지금 업데이트", "Aggiorna ora", "今すぐ更新");

	public static string UpdateRequiredStatus => T("Update required to continue", "Требуется обновление приложения", "Потрібне оновлення застосунку", "App-Update erforderlich", "Devam etmek için güncelleme gerekli", "Wymagana aktualizacja aplikacji", "Mise à jour de l'application requise", "Se requiere actualizar la aplicación", "Atualização do aplicativo necessária", "앱 업데이트가 필요합니다", "Aggiornamento app richiesto", "アプリの更新が必要です");

	public static string UpdateDownloading => T("Downloading update", "Загрузка обновления", "Завантаження оновлення", "Update wird heruntergeladen", "Güncelleme indiriliyor", "Pobieranie aktualizacji", "Téléchargement de la mise à jour", "Descargando actualización", "Baixando atualização", "업데이트 다운로드 중", "Download aggiornamento", "アップデートをダウンロード中");

	public static string UpdateLink => "UPDATE";

	public static string Exit => T("Exit", "Выйти", "Вийти", "Beenden", "Çıkış", "Wyjdź", "Quitter", "Salir", "Sair", "종료", "Esci", "終了");

	public static string EulaTitle => T("License Agreement", "Лицензионное соглашение", "Ліцензійна угода", "Lizenzvereinbarung", "Lisans Sözleşmesi", "Umowa licencyjna", "Contrat de licence", "Acuerdo de licencia", "Contrato de licença", "라이선스 동의서", "Contratto di licenza", "使用許諾契約書");

	public static string EulaSub => T("Please read and accept before changing HWID", "Прочитайте и примите перед сменой HWID", "Прочитайте та прийміть перед зміною HWID", "Bitte vor dem Ändern der HWID lesen und akzeptieren", "HWID değiştirmeden önce okuyup kabul edin", "Przeczytaj i zaakceptuj przed zmianą HWID", "Veuillez lire et accepter avant de changer le HWID", "Léelo y acéptalo antes de cambiar el HWID", "Leia e aceite antes de alterar o HWID", "HWID 변경 전에 읽고 동의해 주세요", "Leggi e accetta prima di modificare l'HWID", "HWIDを変更する前にお読みのうえ同意してください");

	public static string EulaCheckbox => T("I have read and accept the License Agreement", "Я прочитал(а) и принимаю Лицензионное соглашение", "Я прочитав(ла) і приймаю Ліцензійну угоду", "Ich habe die Lizenzvereinbarung gelesen und akzeptiere sie", "Lisans Sözleşmesini okudum ve kabul ediyorum", "Przeczytałem(-am) i akceptuję Umowę licencyjną", "J'ai lu et j'accepte le Contrat de licence", "He leído y acepto el Acuerdo de licencia", "Li e aceito o Contrato de licença", "라이선스 동의서를 읽었으며 이에 동의합니다", "Ho letto e accetto il Contratto di licenza", "使用許諾契約書を読み、同意します");

	public static string EulaFullLink => T("Read the full agreement on the website", "Полный текст соглашения на сайте", "Повний текст угоди на сайті", "Vollständige Vereinbarung auf der Website lesen", "Sözleşmenin tamamını web sitesinde okuyun", "Przeczytaj pełną umowę na stronie", "Lire le contrat complet sur le site", "Leer el acuerdo completo en el sitio web", "Ler o contrato completo no site", "웹사이트에서 전체 약관 읽기", "Leggi il contratto completo sul sito", "ウェブサイトで全文を読む");

	public static string EulaAccept => T("Accept and continue", "Принять и продолжить", "Прийняти і продовжити", "Akzeptieren und fortfahren", "Kabul et ve devam et", "Akceptuj i kontynuuj", "Accepter et continuer", "Aceptar y continuar", "Aceitar e continuar", "동의하고 계속", "Accetta e continua", "同意して続行");

	public static string EulaDecline => T("Decline", "Отклонить", "Відхилити", "Ablehnen", "Reddet", "Odrzuć", "Refuser", "Rechazar", "Recusar", "거부", "Rifiuta", "同意しない");

	public static string EulaDeclined => T("You must accept the agreement to change HWID", "Для смены HWID необходимо принять соглашение", "Для зміни HWID необхідно прийняти угоду", "Sie müssen der Vereinbarung zustimmen", "HWID değiştirmek için sözleşmeyi kabul etmelisiniz", "Musisz zaakceptować umowę, aby zmienić HWID", "Vous devez accepter le contrat pour changer le HWID", "Debes aceptar el acuerdo para cambiar el HWID", "Você precisa aceitar o contrato para alterar o HWID", "HWID를 변경하려면 약관에 동의해야 합니다", "Devi accettare il contratto per modificare l'HWID", "HWIDを変更するには契約に同意する必要があります");

	public static string DisplayName(string code)
	{
		return code switch
		{
			"uk" => "Українська", 
			"de" => "Deutsch", 
			"pl" => "Polski", 
			"tr" => "Türkçe", 
			"ru" => "Русский", 
			"fr" => "Français", 
			"es" => "Español", 
			"pt" => "Português", 
			"ko" => "한국어", 
			"it" => "Italiano", 
			"ja" => "日本語", 
			_ => "English", 
		};
	}

	public static bool IsSupported(string code)
	{
		if (string.IsNullOrEmpty(code))
		{
			return false;
		}
		for (int i = 0; i < Supported.Length; i++)
		{
			if (Supported[i] == code)
			{
				return true;
			}
		}
		return false;
	}

	public static void Load()
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\HwidChanger");
			if (registryKey != null)
			{
				string text = registryKey.GetValue("Language") as string;
				if (IsSupported(text))
				{
					Lang = text;
					return;
				}
			}
		}
		catch
		{
		}
		Lang = "en";
	}

	public static void Save()
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\HwidChanger");
			registryKey?.SetValue("Language", Lang, RegistryValueKind.String);
		}
		catch
		{
		}
	}

	private static string T(string en, string ru, string uk, string de, string tr, string pl, string fr, string es, string pt, string ko, string it, string ja)
	{
		return Lang switch
		{
			"ru" => ru, 
			"uk" => uk, 
			"de" => de, 
			"tr" => tr, 
			"pl" => pl, 
			"fr" => fr, 
			"es" => es, 
			"pt" => pt, 
			"ko" => ko, 
			"it" => it, 
			"ja" => ja, 
			_ => en, 
		};
	}
}

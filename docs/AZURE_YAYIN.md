# KampüsBul – Azure for Students ile yayın

Bu kılavuz uygulamayı **tek bir Azure App Service** (API + ön yüz) ve **Azure SQL Database** ile HTTPS üzerinden yayınlar.

- Adres: `https://<uygulama-adi>.azurewebsites.net`.
- TLS sertifikası Azure tarafından otomatik sağlanır.
- Ön yüz ve API aynı adreste çalıştığı için CORS ayarı gerekmez.

> Komutlar Azure CLI (`az`) ile yazılmıştır. Aynı adımlar Azure Portal'dan da yapılabilir.
> Aşağıdaki `<...>` alanlarını kendi değerlerinizle değiştirin. **Şifre ve anahtarları bu dosyaya yazmayın.**

## Maliyet (Azure for Students, 100 $ kredi)

| Kaynak | Seçim | Yaklaşık maliyet |
|---|---|---|
| Azure SQL Database | Serverless, **ücretsiz teklif** (`--use-free-limit`) | 0 $ (aylık ücretsiz kotada) |
| App Service planı | Linux **B1** | ~13 $/ay |
| App Service planı (alternatif) | Linux **F1** (ücretsiz) | 0 $. Ancak "Always On" yoktur: uygulama boştayken uyur. 60 gün kontrolü ve e-posta kuyruğu uygulama uyanınca çalışır. Pilot için B1 önerilir. |

Pilot bitince kaynak grubunu silerek maliyeti sıfırlayın (son bölüme bakın).

### Bu projedeki kurulum (27 Kasım 2026)

| | |
|---|---|
| Adres | https://kampusbul.azurewebsites.net |
| Kaynak grubu | `kampusbul-rg` |
| Bölge | Austria East (`austriaeast`) |
| Veritabanı | Azure SQL **Basic** (5 DTU, 2 GB), ~5 $/ay |
| Uygulama | Linux **B1**, .NET 10, ~13 $/ay |

Notlar:
- **Bölge:** Azure for Students aboneliği yalnızca beş bölgeye izin veriyordu (Germany West Central, Poland Central, Austria East, Switzerland North, Denmark East). Germany West Central, Poland Central ve Switzerland North o tarihte yeni SQL sunucusu kabul etmiyordu.
- **Veritabanı:** Ücretsiz SQL teklifi (`--use-free-limit`) Austria East ve Denmark East'te verilmiyordu, bu yüzden Basic katmanı seçildi.
- **Sunucusuz SQL kullanılmadı:** Uygulamanın arka plan görevleri veritabanına sık eriştiği için sunucusuz veritabanı hiç duraklamaz ve Basic'ten pahalıya gelir.
- **Basic katmanı komutu:** `az sql db create ... --edition Basic --capacity 5 --max-size 2GB --backup-storage-redundancy Local`

## 0. Hazırlık

```powershell
az login
az account show --query name           # "Azure for Students" görünmeli
$RG    = "kampusbul-rg"
$KONUM = "<izinli-bolge>"               # ör. westeurope, northeurope, germanywestcentral; öğrenci aboneliğinde izinli bölgeyi seçin
$SQL   = "kampusbul-sql-<benzersiz>"    # küresel olarak benzersiz olmalı
$DB    = "KampusBulDb"
$PLAN  = "kampusbul-plan"
$APP   = "kampusbul-<benzersiz>"        # adres: https://$APP.azurewebsites.net
az group create -n $RG -l $KONUM
```

## 1. Azure SQL Database

```powershell
$SQL_KULLANICI = "kampusbuladmin"
$SQL_SIFRE = Read-Host "SQL yönetici şifresi (güçlü)" -MaskInput

az sql server create -g $RG -n $SQL -l $KONUM --admin-user $SQL_KULLANICI --admin-password $SQL_SIFRE
# Yalnızca Azure hizmetlerinin (App Service) bağlanmasına izin ver:
az sql server firewall-rule create -g $RG -s $SQL -n AzureHizmetleri --start-ip-address 0.0.0.0 --end-ip-address 0.0.0.0

az sql db create -g $RG -s $SQL -n $DB `
  --edition GeneralPurpose --compute-model Serverless --family Gen5 --capacity 1 `
  --use-free-limit --free-limit-exhaustion-behavior AutoPause
```

## 2. App Service

```powershell
az appservice plan create -g $RG -n $PLAN --is-linux --sku B1
az webapp create -g $RG -p $PLAN -n $APP --runtime "DOTNETCORE:10.0"
az webapp update -g $RG -n $APP --https-only true
az webapp config set -g $RG -n $APP --startup-file "dotnet KampusBul.API.dll" --health-check-path "/saglik" --always-on true --ftps-state Disabled --min-tls-version 1.2
```

> F1 planında `--always-on true` desteklenmez; o parametreyi çıkarın.

## 3. Bağlantı dizesi ve uygulama ayarları

```powershell
$BAGLANTI = "Server=tcp:$SQL.database.windows.net,1433;Database=$DB;User ID=$SQL_KULLANICI;Password=$SQL_SIFRE;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60"
az webapp config connection-string set -g $RG -n $APP -t SQLAzure --settings Varsayilan=$BAGLANTI

$JWT = [Convert]::ToBase64String((1..48 | ForEach-Object { Get-Random -Maximum 256 }))
$YON_SIFRE = Read-Host "İlk yönetici şifresi" -MaskInput

az webapp config appsettings set -g $RG -n $APP --settings `
  ASPNETCORE_ENVIRONMENT=Production `
  Jwt__Anahtar=$JWT `
  Uygulama__OnYuzAdresi="https://$APP.azurewebsites.net" `
  Veritabani__OtomatikMigration=true `
  Https__Yonlendir=false `
  TersVekil__Guven=true `
  Depolama__Klasor=/home/kampusbul/yuklemeler `
  VeriKoruma__Klasor=/home/kampusbul/anahtarlar `
  YoneticiTohum__Eposta="<ekipten-birinin>@ogr.selcuk.edu.tr" `
  YoneticiTohum__Sifre=$YON_SIFRE `
  YoneticiTohum__Ad="<Ad>" YoneticiTohum__Soyad="<Soyad>" YoneticiTohum__OgrenciNo="<numara>" `
  Eposta__Etkin=true `
  Eposta__SmtpSunucu="<smtp-sunucu>" Eposta__Port=587 Eposta__Guvenlik=StartTls `
  Eposta__KullaniciAdi="<smtp-kullanici>" Eposta__Sifre="<smtp-sifre>" `
  Eposta__GonderenAdres="<gonderen-adres>"
```

| Ayar | Neden |
|---|---|
| `Https__Yonlendir=false` | HTTPS yönlendirmesini App Service'in "HTTPS Only" ayarı yapar. |
| `TersVekil__Guven=true` | Uygulamaya yalnızca Azure ön uç sunucusu üzerinden erişilir. İstemci IP'si (hız sınırı için) `X-Forwarded-For` başlığından okunur. |
| `/home/...` klasörleri | App Service (Linux) üzerinde kalıcı depolamadır. Fotoğraflar ve veri koruma anahtarları yeniden başlatmada silinmez. |
| `SQLAzure` bağlantı dizesi | Uygulamaya `ConnectionStrings:Varsayilan` olarak ulaşır. |

Ayarlar Azure'da şifreli saklanır. Daha sıkı güvenlik için Key Vault başvuruları kullanılabilir (isteğe bağlı).

## 4. Paketi oluşturup yükleme

```powershell
pwsh ./scripts/azure-paket.ps1                    # ön yüz + testler + API → ./yayin/kampusbul.zip
az webapp deploy -g $RG -n $APP --src-path ./yayin/kampusbul.zip --type zip
```

İlk açılışta migration'lar uygulanır ve yönetici hesabı oluşturulur. Kontrol için:

```powershell
curl https://$APP.azurewebsites.net/saglik        # {"durum":"ayakta"}
az webapp log tail -g $RG -n $APP                 # canlı günlük
```

Yönetici hesabıyla giriş yapabildiğinizi doğruladıktan sonra ilk yönetici şifresini ayarlardan silin. Hesap veritabanında kalır; şifrenin uygulama ayarlarında açık metin olarak durmasına gerek yoktur:

```powershell
az webapp config appsettings delete -g $RG -n $APP --setting-names YoneticiTohum__Sifre
```

## 5. Yayın sonrası kontrol listesi

- [ ] `https://$APP.azurewebsites.net` açılıyor, `http://` adresi HTTPS'e yönleniyor.
- [ ] Bir öğrenci e-postasıyla kayıt olunuyor ve doğrulama e-postası geliyor.
- [ ] Fotoğraflı bulunan ilanı veriliyor; uygulama yeniden başlatıldıktan sonra fotoğraf hâlâ görünüyor.
- [ ] Yönetici hesabıyla giriş yapılınca "Yönetici" menüsü görünüyor.
- [x] Konum listesi gerçek alanlarla güncellendi (`GercekKonumListesi` migration'ı). Yerinde doğrulama soruları: [KONUMLAR.md](KONUMLAR.md#pilot-öncesi-yerinde-doğrulama).
- [ ] KVKK metni danışman onayından geçti.
- [ ] QR kodlu duyuru bu adresi gösteriyor.

## 6. Güncelleme

Kodda değişiklik yaptıktan sonra 4. adımı tekrarlayın. Yeni migration'lar açılışta otomatik uygulanır.

## 7. Proje sonu: verileri silme

Rehber gereği test ve pilot verileri proje sonunda silinir:

```powershell
az group delete -n $RG --yes      # App Service, SQL ve tüm veriler kalıcı olarak silinir
```

## 8. GitHub Actions ile yayın (isteğe bağlı)

`.github/workflows/ci.yml` içindeki `azure-yayin` işi, testlerden geçen paketi Azure'a yükler. Yalnızca Actions sekmesinden **Run workflow** seçilip **Azure App Service'e yayınla** kutusu işaretlenince çalışır; her push'ta yayın yapılmaz.

Bir kez kurulum (depo yöneticisi, `gh` ve `az` ile oturum açıkken):

```powershell
# Azure, yeni uygulamalarda publish profile için gereken temel kimlik doğrulamayı kapalı açar.
az resource update -g $RG --namespace Microsoft.Web --resource-type basicPublishingCredentialsPolicies `
  --parent sites/$APP --name scm --set properties.allow=true

az webapp deployment list-publishing-profiles -g $RG -n $APP --xml > profil.xml
gh secret set AZURE_WEBAPP_PUBLISH_PROFILE < profil.xml
Remove-Item profil.xml                       # içinde yayın şifresi var: diske bırakmayın, depoya eklemeyin
gh variable set AZURE_WEBAPP_NAME --body $APP
```

- İş, GitHub'da `uretim` adlı ortamı (environment) kullanır. İsterseniz **Settings → Environments → uretim** altında onay zorunluluğu ekleyin.
- Publish profile sızarsa Azure Portal'da **Reset publish profile** ile geçersiz kılın ve gizli değeri yeniden kaydedin.
- Elle yayın (4. bölüm) her zaman çalışır; bu bölüm yalnızca kolaylıktır.

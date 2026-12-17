# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** B241210091
- **Adı Soyadı:** Bedriye Nazife HARPUTLUOĞLU
- **Ders Grubu:** 1. Öğretim B Grubu
- **GitHub Bağlantısı:** [Nazife-Harputluoglu/VeterinerKlinigi](https://github.com/Nazife-Harputluoglu/VeterinerKlinigi)

## Proje Açıklaması

Bu proje, 2026–2027 Güz Dönemi Web Programlama dersi kapsamında bireysel olarak geliştirildi.

Uygulama, tek bir veteriner kliniğinde hizmet, veteriner müsaitliği, evcil hayvan, aşı ve randevu kayıtlarını bir arada yönetir. Hayvan sahipleri uygun bir saat seçerek randevu alabilir ve kendi hayvanlarının sağlık geçmişini takip edebilir. REST API ve MCP araçları, MVC ekranlarıyla aynı servis katmanını kullanır.

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10)
- C#
- SQLite
- Entity Framework Core
- ASP.NET Core Identity
- LINQ
- Bootstrap 5
- HTML, CSS, JavaScript, jQuery
- Model Context Protocol (MCP)

## Kullanıcı Rolleri ve Yetkileri

| Rol | Yetkiler |
|---|---|
| Admin | Yönetim panelinde klinik, çalışma saatleri, hizmet, veteriner, uzmanlık, müsaitlik ve aşı kayıtlarını yönetir. Randevuları görüntüleyebilir, uygun bir randevu oluşturabilir, bekleyen randevuları onaylayabilir veya reddedebilir. Üyeler ve Evcil Hayvanlar bölümlerinde liste, filtre ve detay ekranlarını salt okunur kullanır. |
| Veteriner | Aktif veteriner hesabıyla kendi paneline erişir. Yalnızca kendisine ait randevuları ve muayene kayıtlarını görür. Uygun randevuları onaylar veya reddeder, bitiş saati geçmiş onaylı randevuları muayene notuyla tamamlar ve kendi tamamlanmış kayıtlarının notlarını günceller. Profil bilgilerini salt okunur görüntüler. |
| Üye | Kendi evcil hayvanlarını yönetir, aşı geçmişini görüntüler ve uygun hizmet, veteriner ve saat seçerek randevu oluşturur. Gelecekteki bekleyen randevularını düzenleyebilir veya silebilir. |

Ziyaretçiler giriş yapmadan aktif hizmetleri, veterinerleri ve kliniğin çalışma saatlerini görebilir.

## Projenin İşlevleri ve Modülleri

- **Klinik ve hizmet yönetimi.** Haftalık çalışma aralıkları, hizmet süreleri ve ücretler yönetilir. Veterinerlere hizmet, uzmanlık ve tarihe özel müsaitlik atanabilir.
- **Evcil hayvan ve aşı takibi.** Üye hayvanın adını, türünü, ırkını, doğum tarihini ve ağırlığını kaydeder. Admin aşı adı, uygulama tarihi ve sonraki doz tarihini yönetir. Üye kendi hayvanlarının aşı geçmişini ve doz durumunu izler.
- **Randevu ve muayene.** Randevular bekliyor durumunda açılır. Hizmet süresi, klinik saatleri, veteriner müsaitliği ve mevcut randevular birlikte değerlendirilir. Tamamlanan randevunun muayene notu detay ekranında görüntülenir.
- **Admin genel bakışı ve kayıt inceleme.** Panel özet sayaçları ve son randevuları gösterir. Üyeler, e-posta ve hayvan sayısıyla listelenir. Evcil Hayvanlar bölümünde ad, tür ve sahip bilgisine göre filtreleme yapılır. Hayvan detayında aşı ve randevu kayıtları yer alır.

## Veritabanı Modeli

![Veteriner kliniği veritabanı ER diyagramı](docs/er-diagram.svg)

Diyagram, migration’ların boş bir SQLite veritabanına uygulanmasıyla oluşan şemayı gösterir. Bu şemada 11 uygulama ve 7 ASP.NET Core Identity tablosu, toplam 88 sütun ve 20 yabancı anahtar vardır. `INTEGER` ve `TEXT` SQLite sütun tipleridir. `NULL` ile işaretlenen sütunlar boş değer alabilir. Bir tabloda birden fazla `PK` etiketi varsa bu sütunlar birlikte birincil anahtarı oluşturur. İlişki etiketleri bağımlı tablodaki yabancı anahtar sütunlarını gösterir.

- **Klinik ve çalışma saatleri.** Uygulama, kimliği `1` olan tek klinik için çalışır. Klinik, haftanın günlerine göre birden çok çalışma aralığına, hizmete ve veterinere sahip olabilir. Veteriner müsaitlikleri ise belirli tarihlere bağlıdır. Saatler gün başından itibaren dakika olarak saklanır.
- **Veteriner, hizmet ve uzmanlık.** Her veterinerin bir Identity hesabı vardır. Benzersiz `Veterinerler.KullaniciId` alanı sayesinde bir Identity hesabına en fazla bir veteriner profili bağlanabilir. `VeterinerHizmetleri` ve `VeterinerUzmanliklari`, çoka çok atamaları bileşik birincil anahtarlarla saklar.
- **Evcil hayvan ve sağlık kayıtları.** Bir Identity hesabına birden çok evcil hayvan bağlanabilir. Her evcil hayvan tek bir sahibe aittir ve sıfır veya daha fazla aşı ve randevu kaydı olabilir. Aşıda uygulama ve sonraki doz tarihleri tutulur.
- **Randevu.** Her kayıt tek bir evcil hayvanı, veterineri ve hizmeti bağlar. Başlangıç ve bitiş, karşılaştırma için UTC tick olarak saklanır. Hizmet süresi ve ücretin randevuya kaydedilen kopyaları, hizmet sonradan güncellense de korunur. Ücret kuruş, hayvan ağırlığı gram cinsindendir. Muayene notu randevu kaydında tutulur.
- **Identity.** Kullanıcılar ve roller, bileşik anahtarlı `AspNetUserRoles` üzerinden çoka çok bağlanır. Kullanıcı ve rol talepleri ile harici oturum bağlantıları ayrı tablolardadır. `AspNetUserTokens`, belirteçleri `UserId`, `LoginProvider` ve `Name` bileşik anahtarıyla tutar.

### Migration ile şema karşılaştırması

Migration ve ModelSnapshot, `AspNetUserTokens.UserId → AspNetUsers.Id` ilişkisini zorunlu ve `ON DELETE CASCADE` olarak tanımlar. Boş SQLite veritabanında oluşturulan şema bu kısıtı içerir.

Yerel çalışma dosyasında bu kısıt eksiktir ve bazı Identity sütunlarının fiziksel sırası farklıdır. Çalışma dosyasının migration geçmişinde ilk Identity migration’ı `1.0.2` ürün sürümüyle kayıtlıdır. Bu kayıt, dosyanın daha eski bir Identity şemasından gelmiş olabileceğini gösterir. Belirli oluşturma veya aktarım adımı mevcut kayıtlardan doğrulanamadı.

EF Core’un `__EFMigrationsHistory` ve `__EFMigrationsLock` tabloları ile SQLite’ın `sqlite_sequence` tablosu altyapı amaçlıdır. Bu tabloların uygulama veya Identity tablolarına yabancı anahtar bağlantısı yoktur.

## Projenin Kurulumu ve Çalıştırılması

.NET 10 SDK ve Git gerekir. Komutları proje klasöründe çalıştırın.

```bash
git clone https://github.com/Nazife-Harputluoglu/VeterinerKlinigi.git
cd VeterinerKlinigi
dotnet restore
dotnet tool install --global dotnet-ef --version 10.0.16
dotnet ef database update
```

`dotnet-ef` uyumlu sürümde zaten kuruluysa kurulum komutunu atlayın. Migration’lar yerel `app.db` dosyasını oluşturur. Klinik kaydı başlangıç verisi olarak gelir. Hizmet, veteriner, müsaitlik ve örnek randevu kayıtlarını ilgili ekranlardan oluşturabilirsiniz. [EF Core komut satırı araçları](https://learn.microsoft.com/en-us/ef/core/cli/dotnet)

İlk çalıştırmadan önce Admin e-postasını ve başlangıç parolasını yerel User Secrets alanına girin. Aşağıdaki yer tutucuları öğrenci numaranız ve ödev yönergesindeki başlangıç parolasıyla değiştirin.

```bash
dotnet user-secrets set "BaslangicAdmin:Eposta" "<ogrenci-numarasi>@sakarya.edu.tr"
dotnet user-secrets set "BaslangicAdmin:Parola" "<baslangic-parolasi>"
dotnet dev-certs https --trust
dotnet run --launch-profile https
```

Başlangıç işlemi gerekli rollerin varlığını kontrol eder ve iki ayar sağlandığında Admin hesabını oluşturur. Mevcut Admin hesabının parolası başlangıçta sıfırlanmaz. Uygulamayı `https://localhost:7002` adresinden, yönetim panelini `https://localhost:7002/Admin` adresinden açabilirsiniz. [ASP.NET Core User Secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets?view=aspnetcore-10.0)

## REST API Uçları ve Örnek İstekler

API, oturum açmış kullanıcıya rol ve kayıt sahipliği kapsamında JSON DTO’lar döndürür. Admin tüm randevuları, aktif veteriner kendi randevularını, üye kendi hayvanlarının randevularını okuyabilir. Uygunluk sorguları ve randevu oluşturma yalnızca üye oturumuna açıktır.

| Yöntem ve uç | Parametreler | Başarılı yanıt |
|---|---|---|
| `GET /api/randevular` | İsteğe bağlı sorgu parametreleri `hayvanId`, `hizmetId`, `veterinerId`, `durum`, `baslangicTarihi`, `bitisTarihi` | `200 OK` ve randevu listesi |
| `GET /api/randevular/{id}` | Rota parametresi olarak randevu kimliği `id` | `200 OK` ve randevu detayı |
| `GET /api/randevular/uygun-veterinerler` | Zorunlu sorgu parametresi `hizmetId` | `200 OK` ve `id`, `ad` alanlarını içeren veteriner listesi |
| `GET /api/randevular/uygun-saatler` | Zorunlu sorgu parametreleri `hayvanId`, `hizmetId`, `veterinerId`, `tarih` | `200 OK` ve `dakika`, `saat` alanlarını içeren uygun saat listesi |
| `POST /api/randevular` | JSON gövdesinde `hayvanId`, `hizmetId`, `veterinerId`, `tarih`, `baslangicSaati` | `201 Created`, detay adresini taşıyan `Location` başlığı ve `id`, `durum` alanları |

Tarih biçimi `yyyy-MM-dd`, saat biçimi `HH:mm` olup Türkiye yerel saati kullanılır. `durum` değerleri `0` Bekliyor, `1` Onaylandı, `2` Reddedildi ve `3` Tamamlandı anlamına gelir. Hatalı isteklerde `400`, oturumsuz erişimde `401`, yetkisiz rolde `403`, bulunamayan veya erişilemeyen kayıtta `404` ve çakışan randevu oluşturma isteğinde `409` döner. Uygunluk sorgusu çakışma nedeniyle saat sunamıyorsa boş liste dönebilir.

### Uygun saat sorgulama

Örnekteki kimlikler ve tarih, kurulumdaki kayıt ve müsaitliğe göre değiştirilmelidir.

```http
GET /api/randevular/uygun-saatler?hayvanId=1&hizmetId=2&veterinerId=3&tarih=2026-12-21
```

```json
[
  { "dakika": 600, "saat": "10:00" },
  { "dakika": 615, "saat": "10:15" }
]
```

### Randevu oluşturma

POST isteği, üye oturumu ve uygulamanın CSRF doğrulamasıyla gönderilir. Örnek, yalnızca istek gövdesini gösterir.

```http
POST /api/randevular
Content-Type: application/json

{
  "hayvanId": 1,
  "hizmetId": 2,
  "veterinerId": 3,
  "tarih": "2026-12-21",
  "baslangicSaati": "10:00"
}
```

```http
HTTP/1.1 201 Created
Location: /api/randevular/12
Content-Type: application/json

{ "id": 12, "durum": 0 }
```

<details>
<summary>REST API ekran görüntüleri</summary>

![GET isteğiyle randevu listesinin JSON çıktısı](docs/screenshots/rest_api_get.png)

![POST isteğiyle oluşturulan randevunun sonucu](docs/screenshots/rest_api_post.png)

</details>

## MCP Sunucusu ve Araçları

MCP sunucusu `/mcp` adresinde Streamable HTTP kullanır. Taşıma katmanı protokol oturumu saklamaz. Sunucu, yerel `Host` adresi ve geçerli üye oturumu arar. `Origin` iletildiğinde istek adresiyle eşleşmesi gerekir. POST isteklerinde CSRF doğrulaması yapılır. İstemci yapılandırılırken doğrulama bilgileri yerel tutulmalı ve ayrı bildirim akışı açılmamalıdır.

| Araç | Parametreler | Görev |
|---|---|---|
| `uygun_saatler` | `hizmetId`, `tarih`; isteğe bağlı `hayvanId` | Aktif hizmet için uygun veterinerleri ve yerel başlangıç saatlerini listeler. Hayvan kimliği verilirse sahipliği ve hayvanın randevu çakışmalarını da kontrol eder. |
| `asi_takvimi` | `hayvanAdi`; isteğe bağlı `hayvanId` | Üyenin kendi hayvanının aşı geçmişini ve sonraki doz tarihlerini getirir. Aynı adlı hayvanlar varsa seçim için yalnızca üyeye ait eşleşmeleri döndürür. |
| `randevu_olustur` | `hayvanId`, `hizmetId`, `veterinerId`, `tarih`, `baslangicSaati` | Kullanıcının ayrıntıları onaylamasından sonra çağrılan yazma aracıdır. Uygunluk kontrolleri başarılıysa Bekliyor durumunda randevu oluşturur. |

Araçlar pozitif kayıt kimlikleri, Türkiye yerel tarihi için `yyyy-MM-dd` ve başlangıç saati için `HH:mm` kullanır.

<details>
<summary>MCP araçları ve örnek çağrı sonuçları</summary>

![MCP istemcisinde üç aracın listesi](docs/screenshots/mcp_araclar.png)

![Uygun saatler aracı sonucu](docs/screenshots/mcp_uygunsaatler.png)

![Aşı takvimi aracı sonucu](docs/screenshots/mcp_asitakvimi.png)

![Randevu oluşturma aracı sonucu](docs/screenshots/mcp_randevuolusturma.png)

</details>

## Uygulama Ekran Görüntüleri

### Ana sayfa ve hesap ekranları

![Veteriner kliniği ana sayfası](docs/screenshots/anasayfa_1.png)

<details>
<summary>Hizmetler, veterinerler, çalışma saatleri ve hesap ekranları</summary>

![Aktif hizmetler, süreler ve ücretler](docs/screenshots/anasayfa_2.png)

![Veteriner hekimler, uzmanlıklar ve klinik çalışma saatleri](docs/screenshots/anasayfa_3.png)

![Evcil hayvan takibi, aşı geçmişi ve randevu yönetimi tanıtımı](docs/screenshots/anasayfa_4.png)

![Giriş yap ekranı](docs/screenshots/girisyap.png)

![Kayıt ol ekranı](docs/screenshots/kayitol.png)

</details>

### Üye ekranları

<details>
<summary>Evcil hayvanlar, aşı geçmişi ve randevular</summary>

![Üyenin evcil hayvan kartları](docs/screenshots/uye_evcilhayvanlarim.png)

![Üyenin aşı geçmişi](docs/screenshots/uye_asigecmisi.png)

![Üyenin randevu listesi](docs/screenshots/uye_randevularim.png)

</details>

### Veteriner paneli

<details>
<summary>Genel bakış, randevu yönetimi, muayene kayıtları ve profil</summary>

![Veteriner paneli genel bakış ekranı](docs/screenshots/veteriner_genelbakis.png)

![Veteriner randevu yönetimi](docs/screenshots/veteriner_randevuyonetimi.png)

![Veteriner muayene kayıtları](docs/screenshots/veteriner_muayenekayitlari.png)

![Veterinerin salt okunur profil bilgileri](docs/screenshots/veteriner_profilbilgileri.png)

</details>

### Admin paneli

<details>
<summary>Admin paneli ekran görüntüleri</summary>

#### Genel Bakış

![Admin paneli Genel Bakış ekranı](docs/screenshots/admin_genelbakis.png)

#### Klinik Yönetimi

![Admin paneli Klinik Yönetimi ekranı](docs/screenshots/admin_klinikyonetimi.png)

#### Hizmetler

![Admin paneli Hizmetler ekranı](docs/screenshots/admin_hizmetler.png)

#### Veterinerler

![Admin paneli Veterinerler ekranı](docs/screenshots/admin_veterinerler.png)

#### Uzmanlık Alanları

![Admin paneli Uzmanlık Alanları ekranı](docs/screenshots/admin_uzmanlikalanlari.png)

#### Veteriner Müsaitlikleri

![Admin paneli Veteriner Müsaitlikleri ekranı](docs/screenshots/admin_veterinermusaitlikleri.png)

#### Aşı Kayıtları

![Admin paneli Aşı Kayıtları ekranı](docs/screenshots/admin_asikayitlari.png)

#### Randevular

![Admin paneli Randevular ekranı](docs/screenshots/admin_randevular.png)

#### Üyeler

![Admin paneli Üyeler ekranı](docs/screenshots/admin_uyeler.png)

#### Evcil Hayvanlar

![Admin paneli Evcil Hayvanlar ekranı](docs/screenshots/admin_evcilhayvanlar.png)

</details>

## Güvenlik ve Doğrulama Mekanizmaları

- **Kimlik ve erişim.** ASP.NET Core Identity oturum açmayı ve parola özetlerini yönetir. Rol politikaları ve sahiplik kontrolleri sunucuda uygulanır. Veteriner işlemlerinde hesabın aktif olması da denetlenir.
- **CSRF ve yönlendirme.** Veri değiştiren MVC formları ve REST API randevu isteği CSRF koruması kullanır. MCP POST isteklerinde ayrıca kaynak ve yerel ana makine denetimleri uygulanır. Giriş yönlendirmelerinde yalnızca yerel dönüş adresleri kullanılır.
- **Girdi doğrulama.** Formlar istemci ve sunucuda doğrulanır. Servisler tarih ve saat aralıklarını, çakışmaları, aşı tarihlerini ve muayene notunun boş olmamasını denetler. Yazma işlemleri ilgili kuralların kontrolüyle birlikte SQLite transaction’ı içinde yürütülür.
- **Yerel yapılandırma.** Başlangıç hesabı bilgileri User Secrets ile tutulur. Çalışma veritabanı ve yerel gizli ayarlar Git dışında tutulur. Admin üye listesi ve detay sorguları yalnızca ekranda kullanılan alanları seçer.

# 🔐 JWT Yönetim Paneli

[![CI](https://github.com/tubanurbirgul/jwt-yonetim-paneli/actions/workflows/ci.yml/badge.svg)](https://github.com/tubanurbirgul/jwt-yonetim-paneli/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
![EF Core](https://img.shields.io/badge/EF%20Core-10-512BD4)
![SQL Server](https://img.shields.io/badge/SQL%20Server-CC2927?logo=microsoftsqlserver&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-hazır-2496ED?logo=docker&logoColor=white)
![Testler](https://img.shields.io/badge/testler-89%20ge%C3%A7ti-success)
![Lisans](https://img.shields.io/badge/lisans-MIT-green)

ASP.NET Core MVC (.NET 10) ile yazılmış, **rol tabanlı yetkilendirmeli** bir ürün / kategori / kullanıcı yönetim paneli ve aynı kimlik altyapısını kullanan bir **REST API**.

![Dashboard](docs/ekran-goruntuleri/dashboard-acik.png)

Projenin asıl odağı kimlik doğrulama: "giriş yapınca token ver" seviyesinin ötesine geçip, gerçek bir üretim sisteminde karşılaşılan sorunlara cevap veriyor — **token çalınırsa ne olur, kullanıcı silinince açık token'lar ne olur, şifre denemesi nasıl yavaşlatılır?**

---

## ✨ Öne çıkanlar

| Konu | Ne yapıldı |
|---|---|
| **Kısa ömürlü erişim token'ı** | JWT 15 dakika geçerli; çalınsa bile zarar penceresi küçük |
| **Refresh token rotasyonu** | Her yenilemede yeni token üretilir, eskisi iptal edilir |
| **Çalıntı token tespiti** | Kullanılmış bir refresh token tekrar gelirse **tüm oturum ailesi** iptal edilir |
| **Anında iptal (güvenlik damgası)** | "Tüm oturumları kapat" veya kullanıcı silme, süresi dolmamış JWT'leri de anında geçersiz kılar |
| **Token'lar hash'li saklanır** | Veritabanında refresh token'ın yalnızca SHA-256 özeti var; DB sızsa da token'lar kullanılamaz |
| **Brute-force koruması** | IP başına hız sınırı (429) + 5 hatalı denemede 15 dk hesap kilidi |
| **Timing attack koruması** | Kayıtlı olmayan e-postada da aynı maliyetli hash doğrulaması yapılır |
| **XSS / CSRF** | Token'lar `HttpOnly` + `SameSite=Strict` çerezde; tüm formlarda anti-forgery; API çerez kabul etmez |
| **Güvenlik başlıkları** | Yalnızca `'self'`'e izin veren CSP (CDN yok, satır içi script/stil yok), `X-Frame-Options`, `nosniff`, `Referrer-Policy`… |
| **Open redirect koruması** | Girişten sonra yalnızca site içi adreslere dönülür |
| **Oturum yönetimi ekranı** | Kullanıcı açık oturumlarını (cihaz, IP, tarih) görür ve tek tek kapatabilir |
| **Secure by default** | Global yetkilendirme politikası: `[AllowAnonymous]` olmayan her uç giriş ister |
| **Modern arayüz** | Açık/koyu tema, grafikli dashboard, sıralanabilir ve sayfalı tablolar, mobil uyumlu menü |
| **Test** | Birim + uçtan uca entegrasyon testleri (WebApplicationFactory, gerçek pipeline) |
| **DevOps** | Docker, docker-compose (SQL Server dahil), GitHub Actions CI (test + migration uyumu + güvenlik açığı taraması), Dependabot, sağlık kontrolü |
| **Kod kalitesi** | Merkezi paket yönetimi (`Directory.Packages.props`), uyarılar hata sayılır, sıfır uyarıyla derlenir |

---

## 🖼️ Ekran görüntüleri

| Giriş | Ürünler |
|---|---|
| ![Giriş ekranı](docs/ekran-goruntuleri/giris.png) | ![Ürün listesi](docs/ekran-goruntuleri/urunler.png) |
| **Koyu tema** | **Kategoriler** |
| ![Koyu tema dashboard](docs/ekran-goruntuleri/dashboard-koyu.png) | ![Kategoriler](docs/ekran-goruntuleri/kategoriler.png) |
| **Kullanıcılar ve oturum durumu** | **Mobil** |
| ![Kullanıcılar](docs/ekran-goruntuleri/kullanicilar-koyu.png) | ![Mobil görünüm](docs/ekran-goruntuleri/mobil.png) |

### Arayüz özellikleri

- **Açık / koyu tema** — sistem tercihine göre başlar, seçim hatırlanır; sayfa yüklenirken "beyaz flaş" olmaz.
- **Dashboard** — KPI kartları, kategori bazlı stok değeri grafiği, stok durumu halka grafiği (Chart.js), kritik stok listesi.
- **Ürün listesi** — arama (`/` kısayolu), kategori ve stok filtresi, sütuna tıklayarak sıralama, sayfalama; filtreler adres çubuğunda tutulur, bağlantı paylaşılabilir.
- **Kullanıcılar** — çevrim içi / kilitli durumu ve açık oturum sayısı; tek tıkla tüm oturumları sonlandırma.
- **Oturumlarım** — cihaz türü, IP ve tarihlerle açık oturumlar; "bu cihaz" vurgusu.
- **Giriş ekranı** — şifre göster/gizle, Caps Lock uyarısı, demo hesabıyla tek tıkla doldurma.
- **Erişilebilirlik** — klavyeyle gezinme, `aria` etiketleri, `prefers-reduced-motion` desteği.
- **Bağımlılıksız ön yüz** — Bootstrap, Bootstrap Icons, Chart.js ve Inter yazı tipi `wwwroot/lib` altında; harici CDN çağrısı yapılmaz.

---

## 🏗️ Mimari

```mermaid
flowchart LR
    T[Tarayıcı<br/>MVC] -- HttpOnly çerez --> M
    A[Mobil / SPA<br/>API istemcisi] -- Authorization: Bearer --> M
    subgraph Uygulama[ASP.NET Core]
        M[Middleware zinciri<br/>Güvenlik başlıkları → Hız sınırı →<br/>Sessiz yenileme → JWT doğrulama] --> C[Controller'lar<br/>MVC + /api]
        C --> S[KimlikServisi<br/>TokenServisi<br/>OturumDogrulayici]
    end
    S --> D[(SQL Server / SQLite<br/>EF Core)]
```

**İki istemci tipi, tek kimlik altyapısı:**

- **MVC (tarayıcı):** Token'lar JavaScript'in okuyamadığı çerezlerde. Erişim token'ı dolunca `TokenYenilemeMiddleware` kullanıcıyı giriş sayfasına atmadan arka planda yeniler.
- **REST API:** Token'lar JSON olarak döner, istemci `Authorization: Bearer` başlığıyla gönderir. API çerezdeki token'ı **bilerek kabul etmez** — böylece API'de CSRF yüzeyi oluşmaz.

### Giriş ve token yenileme akışı

```mermaid
sequenceDiagram
    autonumber
    participant İ as İstemci
    participant U as Uygulama
    participant DB as Veritabanı

    İ->>U: POST /api/auth/giris (e-posta, şifre)
    U->>DB: Kullanıcıyı bul, PBKDF2 hash doğrula
    U->>DB: Refresh token'ın SHA-256 özetini kaydet (AileId = yeni)
    U-->>İ: erişim token'ı (15 dk) + refresh token (7 gün)

    Note over İ,U: ...15 dakika sonra erişim token'ı dolar...

    İ->>U: POST /api/auth/yenile (refresh token R1)
    U->>DB: R1 aktif mi? → Koşullu UPDATE ile iptal et
    U->>DB: R2'yi aynı AileId ile kaydet
    U-->>İ: yeni erişim token'ı + R2
```

### Çalıntı refresh token senaryosu

```mermaid
sequenceDiagram
    participant K as Meşru kullanıcı
    participant S as Saldırgan
    participant U as Uygulama

    Note over K,S: Saldırgan R1'i bir şekilde ele geçirdi
    K->>U: yenile(R1)
    U-->>K: R2 ✅ (R1 artık "Yenilendi")
    S->>U: yenile(R1)
    U->>U: R1 daha önce kullanılmış → TEKRAR KULLANIM!
    U->>U: Bütün aileyi (R2 dahil) iptal et
    U-->>S: 401 ❌
    K->>U: yenile(R2)
    U-->>K: 401 ❌ → yeniden giriş yapmalı
```

Kimin saldırgan olduğu bilinemediği için en güvenli seçenek ikisini birden dışarıda bırakmaktır. Aynı token ile birkaç milisaniye arayla gelen eş zamanlı istekler (iki sekme) yanlış alarm vermesin diye kısa bir **tolerans süresi** vardır (`Guvenlik:YenilemeToleransiSaniye`). Aynı token'ı iki isteğin birden döndürmesi ise koşullu `UPDATE ... WHERE IptalTarihi IS NULL` ile engellenir.

---

## 🚀 Çalıştırma

### 1) En hızlısı — SQL Server gerekmez (SQLite)

```bash
git clone https://github.com/tubanurbirgul/jwt-yonetim-paneli.git
cd jwt-yonetim-paneli
dotnet run --project src/YonetimPaneli --launch-profile sqlite
```

https://localhost:7150 adresini açın.

### 2) Docker ile (SQL Server dahil)

```bash
docker compose up --build
```

http://localhost:8080 — veritabanı hazır olunca uygulama migration'ları kendisi uygular.

Varsayılan şifre ve anahtarlar yalnızca yerel deneme içindir. Kendi değerlerinizi kullanmak için `.env.example` dosyasını `.env` olarak kopyalayıp düzenleyin.

### 3) Visual Studio + LocalDB

1. `YonetimPaneli.sln` dosyasını açın.
2. **F5**. Migration'lar ve demo verisi açılışta otomatik uygulanır.

### Demo hesapları

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | `admin@panel.com` | `Admin123!` |
| Kullanıcı | `kullanici@panel.com` | `Kullanici123!` |

*Kullanıcı* rolü yalnızca Dashboard'u ve ürün listesini görür. Kategoriler, kullanıcılar ve ürün ekleme / düzenleme / silme Admin'e özeldir.

---

## 🔑 Yapılandırma ve gizli bilgiler

`appsettings.json` içinde **gizli bilgi yoktur**; `Jwt:Key` boştur. Uygulama açılırken ayarları doğrular (`ValidateOnStart`) — anahtar eksik veya 32 karakterden kısaysa hiç ayağa kalkmaz.

| Ortam | Anahtar nereden gelir? |
|---|---|
| Development | `appsettings.Development.json` (yalnızca yerel geliştirme anahtarı) veya `dotnet user-secrets` |
| Production / Docker | Ortam değişkeni: `Jwt__Key` |

```bash
# Geliştirmede kendi anahtarınızı kullanmak için
dotnet user-secrets set "Jwt:Key" "$(openssl rand -base64 48)" --project src/YonetimPaneli
```

Üretimde demo verisi kapalıdır (`Seed:DemoVerisi=false`). İlk admin hesabı ortam değişkenleriyle oluşturulur: `Seed__AdminEmail`, `Seed__AdminSifre`.

| Ayar | Varsayılan | Açıklama |
|---|---|---|
| `Jwt:ErisimTokenSuresiDakika` | 15 | Erişim token'ı ömrü |
| `Jwt:YenilemeTokenSuresiGun` | 7 | Refresh token ömrü (her yenilemede uzar) |
| `Guvenlik:MaksimumBasarisizGiris` | 5 | Kilitlenmeden önceki hatalı deneme sayısı |
| `Guvenlik:KilitSuresiDakika` | 15 | Hesap kilidi süresi |
| `Guvenlik:GirisIstekSiniriDakikaBasina` | 10 | IP başına giriş/yenileme isteği limiti |
| `Guvenlik:YenilemeToleransiSaniye` | 10 | Eş zamanlı yenileme toleransı |
| `Veritabani:Saglayici` | `SqlServer` | `SqlServer` veya `Sqlite` |

---

## 📡 REST API

| Metot | Uç | Yetki | Açıklama |
|---|---|---|---|
| `POST` | `/api/auth/giris` | Anonim | Token çifti döner (`401` hatalı, `423` kilitli, `429` hız sınırı) |
| `POST` | `/api/auth/yenile` | Anonim | Refresh token rotasyonu |
| `POST` | `/api/auth/cikis` | Anonim | Refresh token ailesini iptal eder |
| `POST` | `/api/auth/tum-oturumlari-kapat` | Giriş | Tüm cihazlardan çıkış |
| `GET` | `/api/auth/ben` | Giriş | Token'daki kullanıcı bilgisi |
| `GET` | `/api/urunler?arama=&kategoriId=&sayfa=&sayfaBoyutu=` | Giriş | Sayfalı ürün listesi |
| `GET` | `/api/urunler/{id}` | Giriş | Ürün detayı |
| `POST` | `/api/urunler` | Admin | Ürün ekle (`201 Created`) |
| `PUT` | `/api/urunler/{id}` | Admin | Ürün güncelle |
| `DELETE` | `/api/urunler/{id}` | Admin | Ürün sil |
| `GET` | `/saglik` | Anonim | Sağlık kontrolü (veritabanı bağlantısı dahil) |

Hatalar [RFC 9457 ProblemDetails](https://www.rfc-editor.org/rfc/rfc9457) formatında döner. Geliştirme ortamında OpenAPI dokümanı: `/openapi/v1.json`.

```bash
# Giriş
curl -s -X POST https://localhost:7150/api/auth/giris \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@panel.com","sifre":"Admin123!"}'

# Token ile istek
curl -s https://localhost:7150/api/urunler -H "Authorization: Bearer <erisimTokeni>"
```

Visual Studio kullanıyorsanız [`YonetimPaneli.http`](src/YonetimPaneli/YonetimPaneli.http) dosyasındaki istekleri tek tıkla çalıştırabilirsiniz.

---

## 🧪 Testler

```bash
dotnet test
```

- **Birim testleri** — `KimlikServisi` gerçek (bellek içi) SQLite veritabanı ve **ileri sarılabilen sahte saat** (`TimeProvider`) ile test edilir: kilit süresinin dolması, token süresinin bitmesi, tolerans penceresi gibi zamana bağlı kurallar beklemeden doğrulanır.
- **Entegrasyon testleri** — `WebApplicationFactory` ile uygulamanın tamamı (middleware, JWT, rate limiter, MVC, anti-forgery) bellekte çalıştırılır. Örnekler:
  - Kullanılmış refresh token tekrar gelince bütün ailenin iptal edilmesi
  - "Tüm oturumları kapat" sonrası süresi dolmamış JWT'nin reddedilmesi
  - Rol bazlı `403`, hız sınırında `429`, kilitli hesapta `423`
  - Erişim çerezi yokken refresh çereziyle sessiz yenileme
  - Anti-forgery token'sız formun reddi, open redirect engeli, güvenlik başlıkları

CI'da ayrıca `dotnet ef migrations has-pending-model-changes` çalışır: model değişip migration unutulursa build kırılır.

---

## 📁 Proje yapısı

```
├── src/YonetimPaneli
│   ├── Altyapi/            Middleware'ler, DI kayıtları, çerez yönetimi, talep (claim) adları
│   ├── Ayarlar/            Doğrulanan, tip güvenli ayar sınıfları (Options pattern)
│   ├── Contracts/          API istek / yanıt DTO'ları
│   ├── Controllers/        MVC controller'ları
│   │   └── Api/            REST API controller'ları
│   ├── Data/               DbContext, başlangıç verisi
│   ├── Migrations/         EF Core migration'ları
│   ├── Models/             Entity'ler ve ViewModel'ler
│   ├── Services/           TokenServisi, KimlikServisi, OturumDogrulayici
│   └── Views/              Razor sayfaları
├── tests/YonetimPaneli.Tests
│   ├── Birim/
│   ├── Entegrasyon/
│   └── Yardimcilar/        Test fabrikası, sahte saat
├── docs/ekran-goruntuleri/
├── .github/workflows/ci.yml
├── Dockerfile
└── docker-compose.yml
```

---

## 🧭 Tasarım kararları

**Neden JWT'yi çerezde tutuyorum, `localStorage`'da değil?**
`localStorage`'daki token'ı sayfaya enjekte edilen herhangi bir script okuyabilir. `HttpOnly` çerezi JavaScript hiç göremez. `SameSite=Strict` ve anti-forgery token'ları da CSRF'i kapatır.

**JWT zaten "stateless" değil miydi, neden veritabanına bakıyorsun?**
Saf stateless JWT, süresi dolana kadar geri alınamaz. Burada bilinçli bir hibrit kullanılıyor: imza ve süre kontrolü stateless, ama her token'da bir **güvenlik damgası** var ve bu damga 30 saniyelik önbellekle doğrulanıyor. Maliyeti çok düşük; karşılığında "bu kullanıcıyı şimdi dışarı at" yapılabiliyor.

**Refresh token neden JWT değil de rastgele bir dize?**
Refresh token'ın içinde taşınacak bilgi yok; tek görevi veritabanındaki bir kaydı işaret etmek. 512 bit rastgele değer tahmin edilemez, yalnızca özeti saklandığı için de veritabanı sızıntısında işe yaramaz.

**Bilinen ödünleşimler**
- Tek bir oturumu kapatmak o cihazdaki erişim token'ını hemen öldürmez (en fazla 15 dk yaşar); "tüm oturumları kapat" ise anında etkilidir.
- Hız sınırı uygulama belleğinde tutulur; birden çok sunucuya ölçeklenirken Redis gibi paylaşımlı bir depo gerekir. Ters proxy arkasında `ForwardedHeaders` ayarlanmalıdır.
- Güvenlik damgası önbelleği tek sunucu içindir; çok sunucuda dağıtık önbellek gerekir.

---

## 🗺️ Yol haritası

- [ ] Şifre değiştirme / sıfırlama (damga yenilemesiyle)
- [ ] İki adımlı doğrulama (TOTP)
- [ ] Denetim kaydı (audit log) ekranı
- [ ] Dağıtık önbellek ve rate limit (Redis)
- [ ] Asimetrik imza (RS256) + JWKS ucu

---

## 📄 Lisans

[MIT](LICENSE)

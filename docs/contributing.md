# Katkı ve Git Çalışma Düzeni

Durum: Ekip için kesinleşen Git çalışma düzeni. Bu belgedeki GitHub dal koruma kuralları hedeftir; GitHub'da etkin olup olmadıkları bu belgede doğrulanmış değildir (bkz. Bölüm 7).

## 1. Dallar

| Dal | Amaç |
|---|---|
| `main` | Onaylanmış ve kararlı sürüm. |
| `dev` | Ekip çalışmalarının birleştiği geliştirme dalı. |
| `feature/...` | Güncel `dev` üzerinden açılan çalışma dalları. |

Geliştirme dalının adı `dev`'dir. Yeniden adlandırılmaz ve `develop` adında dal oluşturulmaz. `main` ve `dev` dallarına günlük çalışma commit'leri doğrudan gönderilmez.

## 2. Akış

1. Güncel `dev` üzerinden feature dalı açılır.
2. İş ilgili feature dalında yapılır.
3. Feature dalı GitHub'a gönderilir.
4. `feature → dev` Pull Request açılır.
5. En az bir diğer ekip üyesi inceler.
6. İlgili kontroller tamamlanınca PR üzerinden birleştirilir.
7. Sürüm hazır olduğunda `dev → main` için ayrı PR açılır.

Örnek komutlar:

```text
git switch dev
git pull
git switch -c feature/dashboard
git push -u origin feature/dashboard
```

### Örnek çalışma dalları

| Sorumlu | Dal örneği |
|---|---|
| Mehmet Ali | `feature/login` |
| Mehmet Ali | `feature/statistics` |
| Onur Kaan | `feature/management` |
| Batuhan | `feature/dashboard` |
| Batuhan | `feature/movement-dialog` |
| Hüseyin | `feature/database` |
| Hüseyin | `feature/firmware` |

Bunlar örneklerdir. Ayrı iş veya sonraki değişiklik için açıklayıcı yeni dal adları kullanılabilir.

## 3. İnceleme ve kontroller

- PR yazarı kendi PR'ının tek inceleyicisi olamaz.
- Kod değişikliklerinde ilgili Debug derlemesi ve davranış kontrolleri yapılır.
- SQL değişikliklerinde uygulanabilirlik, veri bütünlüğü ve script çalıştırma sırası incelenir.
- Firmware değişikliklerinde derleme sonucu ve varsa donanım testi raporlanır.
- Belge değişikliklerinde bağlantılar ve içerik tutarlılığı kontrol edilir.
- Yapılmayan test yapılmış gibi yazılmaz.
- Ortak sözleşmeler (bkz. [team.md](team.md) Bölüm 4) değişiyorsa etkilenen ekip üyeleriyle koordine edilir.

Şu anda repoda otomatik derleme, test, SQL veya firmware kontrolü (CI) tanımlı değildir; kontroller elle yapılır ve PR açıklamasında raporlanır.

## 4. Pull Request

PR açıklaması [.github/pull_request_template.md](../.github/pull_request_template.md) şablonunu izler: amaç, ilgili görev/ekran, etkilenen dosyalar, yapılan ve yapılmayan kontroller, koordinasyon ihtiyacı, varsa ekran görüntüsü ve bilinen eksikler.

## 5. Commit

- Commit author adı kişinin kendi adı olmalıdır.
- Commit mesajları kısa ve açıklayıcı olmalıdır.
- Commit mesajlarına yazar dışında AI/model atfı veya `Co-Authored-By` satırı eklenmez.
- Gönderilmiş commit'ler amend edilmez, force push yapılmaz.

## 6. Dal koruma hedefleri

`main` ve `dev` için hedef kurallar:

- Doğrudan değil, PR ile değişiklik.
- En az bir başka ekip üyesinin onayı.
- Yeni commit gönderildiğinde eski onayın geçersiz olması.
- İnceleme konuşmalarının çözülmesi.
- Force push ve dal silmenin engellenmesi.

## 7. GitHub'da doğrulanan durum

Bu kuralların GitHub deposunda gerçekten etkin olduğu doğrulanmamıştır. Depo ayarlarına bu belgeyi hazırlarken erişilemedi ve depo ayarları değiştirilmedi. Etkinleştirmek depo yöneticisinin işidir (Settings → Branches / Rulesets).

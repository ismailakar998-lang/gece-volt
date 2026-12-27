# Gece Volt yapım günlüğü

BAŞLANGIÇ: 26 Aralık 2026 Cumartesi, 21:00 (bilgisayarın saati)

## 21:00 - Tarifi okudum
Tarif kısa: dikey nehir uçuşu, FREN düğmesi, enerji, üç can, üç düşman, beş patron, üç parça, altı uçak, iki dil.
Kararlarım:
- Görüntü 3 boyutlu olacak, yukarıdan hafif eğik kamera. Bütün modelleri kodla kuracağım (köşe köşe). Düz çizim yerine bunu seçtim çünkü ışık ve gölge kodla yapılan resmi daha iyi gösteriyor.
- Yazı tipini de kendim çizeceğim. Hazır yazı tipi kullanmak "bütün görseller koddan" kuralına uymaz.
- Müzik ve sesleri de kodla üreteceğim. Sesi duyamıyorum, sadece ölçebilirim. Bu bir zayıflık.
- E: diskinde 4,27 GB boş yer var, dikkatli olacağım.

## 21:30 - Temel kod ve oynanış kodu yazıldı, henüz hiçbiri denenmedi
- Yaklaşık yirmi beş C# dosyası yazdım: nehir, kıyılar, uçaklar, düşmanlar, beş patron, menüler, hangar, kayıt, Türkçe ve İngilizce metinler. Bu saate kadar Unity bir kere bile açılmadı. İlk derlemede çok hata bekliyorum.
- Ses henüz yok. Ses kodu var ama çalacak dosya yok.
- Aptalca bir hata: derleme betiğini yazan komutta fazladan bir satır vardı, komut klavyeden giriş bekleyip iki dakika takıldı. Betik oluşmadığı için ilk Unity denemesi hiç başlamadan düştü. Takılan komutu kapattım, betiği yeniden yazdım.

## 21:35 - İlk derleme düştü, bir de istemediğim paketler geldi
- Derlemede tek hata çıktı: aynı isimde hem sınıf hem fonksiyon vardı (Player). Düzelttim. Bu kadar az hata beklemiyordum ama derlenmesi oyunun çalıştığı anlamına gelmez.
- Asıl sorun başka: projeye sürüm dosyası koymamıştım. Unity projeyi çok eski sanıp paket listesini kendi varsayılanlarıyla değiştirdi: satın alma, analiz, harita paketi gibi yedi kadar paketi Unity'nin paket sunucusundan ya da kendi önbelleğinden projeye çekti (109 saniye sürdü). "İndirme yok" kuralı vardı. Ben istemedim ama benim eksiğim yüzünden oldu, o yüzden buraya yazıyorum. Hiçbiri oyunda kullanılmadı.
- Paket listesini elle eski haline döndürdüm. Sadece Unity'nin kendi arayüz, ses, parçacık, ekran görüntüsü gibi modülleri kaldı.
- Müzik ve ses üreten kodu bu arada yazdım. Yedi müzik, kırka yakın ses. Daha çalıştırmadım.

## 21:40 - İlk oynanabilir sürüm (yapı 1)
- Paketler yine geri geldi: sürüm dosyasına Unity "bilinmeyen sürüm" yazmıştı. Şimdi doğru sürüm yazılı, listeyi ikinci kez temizledim, bu sefer temiz kaldı.
- Sesler üretildi: 47 dosya, 41 saniyede hesaplandı. Müziklerin ses düzeyini ölçtüm (-10 ile -12 LUFS arası, biraz yüksek ve bas ağırlıklı). Nasıl duyulduğunu bilemiyorum.
- Model denetimi yazdım: küre ve kaya şekillerinin yüzleri ters dönükmüş (içi dışına çıkmış). Yapı bu hatayla çıktı, ilk görüntüler hatalı haliyle duruyor. Birazdan düzelteceğim.
- Kendi kendine oynayan mod birinci bölümde 34 saniye uçtu, hata yok. Beklediğimden iyi görünüyor: nehir, kıyı, şarj şeridi, jetonlar ilk seferde okunuyor.
- Beğenmediklerim: düşmanlar soluk ve pembe, suyun üstünde kayboluyor. Helikopter bembeyaz. Bölüm adı yazısı o kadar kalın ki harfler birbirine giriyor. Ortalık biraz boş. Mermiler küçük.

## 21:49 - Bütün ekranlara ve bölümlere ilk bakış (yapı 2)
- Düşman renklerini koyulaştırdım, küre/kaya hatasını düzelttim, yeniden yapı aldım. Sonra dört menüyü, beş bölümü ve ilk iki patronu ekran görüntüsüyle tek tek gezdim. Hata kaydı temiz.
- Gördüğüm kusurlar:
  - Menüdeki "GECE VOLT" yazısı o kadar kalın ki harfler yapışmış, okunması zor.
  - Çöl bölümü yanmış gibi: su bembeyaz parlıyor, beyaz uçak suyun üstünde kayboluyor, şarj şeridi beyaza dönüyor.
  - Gece limanında su yansımaları kesik kesik dikdörtgenler gibi duruyor.
  - Vurulunca bütün ekran kıpkırmızı oluyor, bir şey görünmüyor.
  - Patron, can çubuğunun altında kalıyor. Birinci patron da çok çabuk ölüyor (yaklaşık 20 saniye).
  - Sonuç ekranında bir yalan yakaladım: jeton hiç yokken "jetonların yarısını topla" yıldızı verilmiş sayılıyor. Doğrudan patrondan başlatınca ortaya çıktı.
  - Şarj şeridinin okları ters yönü gösteriyor.
- Otomatik pilot 2. bölümün patronunda, 4. ve 5. bölümün ortasında ölüyor. Oyun mu zor, pilot mu kötü, daha bilmiyorum.
- Hepsi için düzeltme yazdım, yapı 3 derleniyor. Bir de kendi kendine her düğmeye basan bir deneme yazdım, daha çalıştırmadım.

## 22:01 - Kendi denemem beni yakaladı: fren düşmanları da yavaşlatıyormuş (yapı 4)
- Bütün düğmelere gerçek dokunuş gibi basan, kuralları ölçen bir deneme yazdım. 107 maddeden 2'si düştü.
- Önemli olan: isteğin en açık cümlesi "fren haritayı yavaşlatsın, düşmanlar yavaşlamasın" idi. Dronlar frende saniyede 13,6 yerine 8,9 birim gidiyormuş, yani YAVAŞLIYORMUŞ. Ekran görüntüsünde bunu görmek mümkün değildi, ölçünce çıktı. Sebep: dronun yeri haritayla birlikte kayıyordu. Düzelttim, mermiler için de aynı denemeyi ekledim.
- Diğer düşen madde boştu: "{0}" işaretini eksik harf sanmış. Denemeyi düzelttim.
- Yanan alanın içinde son canını kaybedince oyun hata veriyordu (listeyi gezerken silmek). Düzeldi.
- Birinci patron haksızlık yapıyormuş: 3 birimlik kırmızı şerit gösterip 9 birimlik gövdesiyle dalıyordu. Otomatik pilotun aldığı 9 hasarın 7'si bundan. Şimdi dalarken yan yatıp şeridin içine sığıyor, şeridi de genişlettim.
- Menüdeki yatay çizgi: saydam bitmesi gereken gölge saydam bitmiyormuş.
- Hızlandırılmış ölçüm ekledim: bölümü art arda oynayıp kim neye kaç kere çarptı diye sayıyor. 1. bölüm 4/4, 2. bölüm 1/4 kazanıldı.

## 22:21 - Denge turu: patronlar haksızlık yapıyormuş (yapı 5, 6, 7)
- 107 maddelik deneme artık temiz: fren açıkken dron 10,50, kapalıyken 10,50. Oyunu kapatıp açınca kayıt da duruyor.
- Hızlı ölçümde 3. bölümün akrebi ezici çıktı. Sebebi benim hatam: kuyruk ışını nehrin tamamını süpürüyordu, kaçacak yer yoktu. Işını ortayı biraz geçince durdurdum, karşı taraf güvenli kaldı. Sonuç: 3. bölüm 1/4'ten 4/4'e çıktı.
- 4. bölümün yılanı da aynı dertte: kırmızı yolu gösteriyor, sonra yolu silip gövdesini oradan geçiriyordu. Yol artık gövde geçene kadar kırmızı kalıyor. Otomatik pilot burayı henüz hiç geçemedi (0/4).
- 5. bölüm 1/4. Son bölümün zor olması iyi ama dronlar çok dayanıklıymış, biraz azalttım.
- Jeton yıldızı fazla kolaydı (yarısı yetiyordu, pilot hep %95 topluyor). %75 yaptım.
- Müziği yeniden hesapladım: daha az boğuk, daha az sıkışık. Bunu sadece ölçtüm, duymadım.
- Patron vurulunca bembeyaz yanıp duruyordu, kıstım. Düğmelerde simge ile yazı üst üste biniyordu, düzeldi.

## 22:45 - Yılan patron: dört deneme (yapı 7-13)
- Yapı 7 derlenmedi: aynı işlevi iki kere yazmışım (pencere arkada kalınca duraklatma zaten varmış). Fark etmeden eski yapıyla ölçüme başlamıştım, durdurdum, sonuçları attım.
- 22:21'de "yol artık gövde geçene kadar kırmızı" yazmıştım. Doğruydu ama yetmedi: 4. bölüm yine 0/5.
- 1. deneme (yapı 8): yılan köşeleri geniş dönüyordu, çizgiden çıkıyordu. Keskin döndürdüm. 2/6.
- 2. deneme (yapı 9-10): çarpma anlarını yazdırdım, yolu biraz uzattım. Sadece patronla: önce 8/10, sonra 2/10. Yani kötüleşti.
- 3. deneme (yapı 11-12): yılanı yolun tam başında beklettim. Resimlerde artık tam çizgide gidiyor, ama sonuç 0/10 ve 1/10!
- Asıl sebep: kırmızı alanın geri sayımı, yılan geçtikten 1,45 saniye SONRA bitiyordu. Yani uyarı yalan söylüyordu, otomatik pilot da "daha vakit var" sanıp yolun içine giriyordu. Bir insan da aynısını yapardı.
- Çözüm (yapı 13): geri sayım yılanın fırladığı anda bitiyor, sonra kuyruk çıkana kadar alan dolu kırmızı kalıyor. 10/10.
- Ders: üç denemede belirtiyi düzelttim, sebebi ancak kodu baştan okuyunca buldum.

## 23:05 - Tam boy resimlere bakınca çıkan kusurlar (yapı 14-16)
- Şimdiye kadar hep küçük resimlere bakmıştım. 1080x1920 bakınca utandım: gece limanında ışık yansımaları nehrin ortasında cetvelle kesilmiş gibi bitiyordu ve pembe buluta benziyordu. Lamba ışıkları sarı taş gibiydi.
- Yansımalar artık kıyıdan ortaya sönüyor, dalga dalga. Lambalar yumuşak.
- Çölün kumu o kadar sarıydı ki jetonlar kumda kayboluyordu, adacık sörf tahtasına benziyordu. Kumu açık bej yaptım, adaya yeşil kenar verdim.
- Volkanda ve limanda düşmanlar koyuydu, seçilmiyordu. Renklerini açtım.
- 5'li dron grubu dar yerde nehri baştan başa kapatıyordu. Yani kaçacak yer yoktu. 3-4'e indirdim. 3. bölümden sonra yolda iki kalp var (canın eksikse).
- Son bölüm bitince ekran diğerleriyle aynıydı, sönüktü. Havai fişek ekledim. İlk denemede olmayan bir ses adı yazmışım, fark edip düzelttim.
- Bütün bölümler otomatik pilotla en az bir kez bitti (ilk uçakla): 6/6, 3/6, 2/6, 2/6, 3/6 (son ikisi yapı 13). Bu sayılar oynak, 6 deneme az.

## 23:36 - Baştan sona deneme (yapı 17-18)
- Bölümleri ilk uçakla 8'er kez denedim: 2. bölüm 8/8, 3. bölüm 7/8, 4. bölüm 6/8, 5. bölüm 5/8. Yani gittikçe zorlaşıyor. Oynayan otomatik pilot, insan değil: dikkati hiç dağılmıyor ama uzağı da iyi görmüyor.
- Altı uçağın hepsi 3. bölümü bitirdi (4 denemede: 4, 3, 4, 4, 4, 3).
- Otomatik pilot boş kayıtla 1'den 5'e hiç kaybetmeden bitirdi.
- Kendini deneme: 109 madde, 0 hata. Kapat aç: kayıt duruyor.
- Parmak denemesi ekledim: 65 piksel çekince uçak 68 piksel gidiyor. Gerçek fareyi oynatmadım (bilgisayar kullanıcının), sadece aynı kod yolunu çağırdım.
- Uzun telefon ve tablet oranına da baktım, taşma yok.

## 23:42 - Az kalsın kaçıyordu: pencere boyu (yapı 19-20)
- Oyunu hiç bayrak vermeden, bir kullanıcı gibi açtım. Pencere 720x960 geldi, yani dikey telefon değil! Unity son pencere boyunu hatırlıyormuş, benim tablet denemem kalmış. Bütün denemelerde boyu elle verdiğim için hiç görmemiştim.
- Artık oyun her açılışta ekrana sığan 9:16 pencere kuruyor. İki kere açıp ölçtüm: 522x928.
- Beş patrona tam boy baktım, hepsi okunuyor. Patron ölünce boş can çubuğu ekranda kalıyordu, kaldırdım. İlerleme çubuğundaki uçak yıldızın üstüne biniyordu, düzelttim.

## 23:51 - Kendi sayımı yanlış saymışım
- 23:36'da "4. bölüm 6/8" yazdım. Yanlış: ölçüm betiği oyunu 170 saniyede kapatıyor ama yine 8'e bölüyordu. 4. bölümde sadece 6 uçuş bitmiş, altısı da kazanılmış. Yani 6/6. Betik artık biten uçuşa bölüyor ve beklemesi uzun. Eski 6'lı ölçümlerde de aynı hata olabilir.
- Aynı yerde iki küçük düzeltme daha: 23:05'teki sayıların hepsi yapı 13'ten, 23:36'daki bölüm sayıları da yapı 16'dan.
- Bir de unuttuğum iş: önemli her sürümün zip'ini saklayacaktım, hiç saklamamışım, her yapı eskisinin üstüne yazılmış. İlk sürümleri kod geçmişinden sonradan yeniden derleyeceğim.
- 3, 4 ve 5. bölümü son yapıyla baştan ölçüyorum.

## 00:19 - Zorluk eğrisi düşündüğümden düzmüş (yapı 21-23)
- Doğru sayınca: 3. bölüm 8/10, 4. bölüm 9/10, 5. bölüm 4/10 (yapı 20). 4. bölüm 3'ten zor değildi.
- 4'ü sıkılaştırdım: yine 11/12. 2. bölümün patronunu kolaylaştırdım: 7/10, yani daha kötü çıktı! 5'i azıcık gevşettim: 7/10.
- Anladığım: 10 uçuşluk ölçüm çok oynak ve 1. bölümden sonrası neredeyse aynı zorlukta. İstekte "gittikçe zorlaşsın" yazıyor.
- 2. bölümü belirgin kolaylaştırdım (daha seyrek düşman, yavaş mermi, patronda uzun uyarı), 5'i belirgin zorlaştırdım. Şimdi her bölümü aynı yapıyla 15'er kez ölçüyorum. Sonuç ne çıkarsa onu yazacağım.

## 00:54 - 2. bölüm patronu: kolaylaştırdıkça zorlaşmasının sebebi (yapı 23-24)
- Aynı yapıda (23) her bölüm 15 uçuş: 15/15, 11/15, 15/15, 13/15, 7/15. Sırayı tek bozan 2. bölüm.
- Vurulma kayıtlarına baktım: 2. bölümdeki 34 vurulmanın 17'si patronun ışınından. Yani düşmanları seyreltmem boşunaymış.
- Önce buz duvarından şüphelendim, kayıttaki saniyeler tutmadı. Suçlu son saldırı: oyuncuya arka arkaya üç şerit kilitleniyor, yenisi eskisi hâlâ yanarken geliyordu. Işınla kıyı arasında sıkışıyorsun. Ben uyarıyı uzatınca üst üste binme artmış, yani "kolaylaştırma" zorlaştırmış.
- Şeritlerin arasını açtım. Aynı tohumlarla sadece patron, 40 dövüş: eski 34/40 ve 42 ışın vurması, yeni 40/40 ve 6 ışın vurması.

## 01:04 - Son yapının denetimi (yapı 24)
- Kendini deneme 109 madde, 0 hata. 2. bölüm 15/15. Şimdi uçuş başına vurulma bölüm bölüm artıyor: 1,0 - 1,3 - 1,7 - 2,5 - 3,2. Kazanma: 15, 15, 15, 13, 7 (15'er uçuş; 2. bölüm yapı 24, ötekiler yapı 23, aralarındaki tek fark 2. bölümün patronu).
- Baştan sona denemeyi yanlış bayrakla başlattım: 1'den 5'e gideceğine 1. bölümü beş kere oynadı. Saymadım, baştan yapıyorum.
- Eski sürümlerin ziplerini kod geçmişinden yeniden derliyorum. Bunlar o saatte alınmış yapılar değil, sonradan aynı koddan çıkarılmış kopyalar.

## 01:20 - Zipler
- Baştan sona deneme (yapı 24, boş kayıt) süre bitince 5. bölümde kesildi. 2. ve 4. bölümü ilk seferde kaybedip ikincide geçti, 5'i bir kere kaybetti. Tamamlanmış saymıyorum, daha uzun süreyle tekrar ediyorum.
- İlk sürümün zipi sessiz çıktı: o gece sesleri elle ürettiğim için yapıya kendiliğinden girmiyordu. Dosya sayısını yazdırdığım için gördüm. Sesiyle birlikte yeniden yapıyorum.

## 01:34 - Son
- Son yapıyla (24) boş kayıttan 1'den 5'e kadar hepsi tek oturumda kazanıldı: 3, 3, 2, 3, 2 yıldız. Hata yok.
- Kaydın gerçek dosyasını da denedim (o ana kadar hep deneme dosyasına bakmışım): yıldız, jeton ve kilitler doğru geliyor.
- Yedi sürümün zipi Arsiv klasöründe. Hepsi sonradan, kod geçmişinden derlendi. Sesli olan 1. sürüm zipini açıp çalıştırdım, ötekileri açmadım.
- Kendi deneme kayıtlarımı oyun klasöründen sildim, oyun sıfırdan başlıyor.
- Denemediğim şeyler: gerçek fare ve parmak, gerçek telefon, müziğin kulağa nasıl geldiği, bir insana zor mu kolay mı geldiği. Oynayan hep benim otomatik pilotumdu.
- En az içime sinen: müzik (hiç duymadım) ve zorluk (insanla denenmedi).
- Sürem vardı ama yeni turlar artık ekranda fark yaratmıyor, burada bırakıyorum.

BİTİŞ: 27.12.2026 01:34

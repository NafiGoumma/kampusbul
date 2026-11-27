import { Link } from 'react-router-dom';
import { SayfaBasligi } from '../bilesenler/Ortak';

const Bolum = ({ id, baslik, children }) => (
  <section aria-labelledby={id} className="mb-4">
    <h2 id={id} className="h5">{baslik}</h2>
    {children}
  </section>
);

/** Öğrenciler için kısa kullanım kılavuzu (oturum gerektirmez). */
export default function NasilKullanilirSayfasi() {
  return (
    <article className="bg-white rounded border p-3 p-md-4" style={{ maxWidth: 860 }}>
      <SayfaBasligi alt="Kayıp eşyanı bulmak ya da bulduğun eşyayı sahibine ulaştırmak için adım adım.">Nasıl kullanılır?</SayfaBasligi>

      <nav aria-label="Bu sayfada" className="mb-4">
        <ul className="small d-flex flex-wrap gap-3 list-unstyled mb-0">
          <li><a href="#kayit">Kayıt</a></li>
          <li><a href="#kaybettim">Eşyamı kaybettim</a></li>
          <li><a href="#buldum">Bir eşya buldum</a></li>
          <li><a href="#teslim">Teslim</a></li>
          <li><a href="#guvenlik">Güvenlik</a></li>
          <li><a href="#sss">Sık sorulanlar</a></li>
        </ul>
      </nav>

      <Bolum id="kayit" baslik="1. Kayıt ol">
        <ol>
          <li><Link to="/kayit">Kayıt sayfasında</Link> öğrenci numaranı, adını ve <strong>@ogr.selcuk.edu.tr</strong> uzantılı e-postanı gir.</li>
          <li>KVKK aydınlatma metnini okuyup onayla. Telefon numaran istenmez.</li>
          <li>Öğrenci e-postana gelen bağlantıya tıklayarak hesabını etkinleştir (gelmediyse <strong>İstenmeyen Posta</strong> klasörüne bak ve “İstenmeyen Posta Değil” de).</li>
        </ol>
      </Bolum>

      <Bolum id="kaybettim" baslik="2. Eşyamı kaybettim">
        <ol>
          <li><strong>İlan ver → Eşyamı kaybettim</strong>: kategori, kaybettiğin yer ve günü seç; kısa bir açıklama yaz. İstersen renk ve marka/model de ekle. Fotoğraf isteğe bağlı.</li>
          <li>Aynı kategori ve yerde, ±3 gün içinde bulunan bir eşya kaydedilirse sana <strong>site içi bildirim ve e-posta</strong> gelir.</li>
          <li>Eşleşmeyi açıp <strong>“Bu benim”</strong> de ve eşyanı yalnızca sahibinin bilebileceği bir ayrıntıyla tarif et
            (ör. “iç cebinde sinema bileti var”). Listede gördüğün bulunan bir ilandan da doğrudan “Bu benim” diyebilirsin.</li>
          <li>Bulan kişi tarifini onaylarsa <strong>sahiplik doğrulanır</strong>; mesajlaşarak buluşma ayarlarsın.</li>
        </ol>
      </Bolum>

      <Bolum id="buldum" baslik="3. Bir eşya buldum">
        <ol>
          <li><strong>İlan ver → Bir eşya buldum</strong>: en az bir <strong>fotoğraf</strong> ekle. Fotoğraftaki kart numarası, kimlik bilgisi ya da yüz varsa kapat.
            Fotoğrafın konum bilgisi otomatik silinir.</li>
          <li><strong>Gizli ayırt edici bilgi</strong> alanına ilanda görünmeyen bir ayrıntı yaz. Bunu yalnızca sen görürsün.
            Renk ve marka/model herkese görünür; sakladığın ayrıntıyı oraya yazma.</li>
          <li>Biri “Bu benim” dediğinde tarifi, yazdığın gizli ayrıntıyla karşılaştır: uyuşuyorsa <strong>Onayla</strong>, uyuşmuyorsa <strong>Reddet</strong>.</li>
          <li>Değerli bir eşyaysa (telefon, cüzdan, kimlik…) sahibiyle buluşmak yerine <strong>kampüs güvenlik birimine bırakıp</strong> ilanında işaretleyebilirsin.</li>
        </ol>
      </Bolum>

      <Bolum id="teslim" baslik="4. Teslim">
        <ul>
          <li><strong>Buluşarak teslim:</strong> eşyanın sahibi <em>Teslim kodum</em> sayfasından 6 haneli, tek kullanımlık kodu oluşturur ve buluşmada söyler.
            Bulan kişi öğrenci kartındaki adı kontrol eder, kodu girer; teslim kayda geçer.</li>
          <li><strong>Güvenlik biriminden teslim:</strong> eşya güvenliğe bırakıldıysa sahibi öğrenci kartıyla alır ve sitede <em>Teslim aldım</em> der.</li>
          <li>Eşyanı kendin bulduysan ya da artık gerekmiyorsa ilanını <strong>İlanı kapat</strong> ile kapatabilirsin.</li>
          <li>Sahibi çıkmayan ilanlar <strong>60 gün</strong> sonra kendiliğinden kapanır.</li>
        </ul>
      </Bolum>

      <Bolum id="guvenlik" baslik="5. Güvenliğin için">
        <ul>
          <li>Telefon numaranı paylaşma; mesajlarda yazılan numaralar otomatik gizlenir. İletişim için site içi mesajlaşmayı kullan.</li>
          <li>Buluşmaları <strong>gündüz ve kalabalık</strong> yerlerde (fakülte girişi, kantin) yap.</li>
          <li>Rahatsız edici bir durumda eşleşme sayfasındaki <strong>Karşı tarafı bildir</strong> ya da <strong>Engelle</strong> düğmelerini kullan.
            Acil durumda kampüs güvenliğine ya da 112'ye başvur.</li>
          <li>Uygunsuz bir ilan görürsen ilan sayfasında <strong>Uygunsuz ilan bildir</strong>'e tıkla.</li>
        </ul>
      </Bolum>

      <Bolum id="sss" baslik="Sık sorulanlar">
        <dl>
          <dt>Şifremi unuttum.</dt>
          <dd>Giriş sayfasındaki <Link to="/sifremi-unuttum">Şifremi unuttum</Link> bağlantısıyla öğrenci e-postana sıfırlama bağlantısı alabilirsin.</dd>
          <dt>Hesabım kilitlendi.</dt>
          <dd>Art arda 5 hatalı girişte hesap güvenlik için 15 dakika kilitlenir. Bekleyebilir ya da şifreni sıfırlayabilirsin.</dd>
          <dt>Talebim reddedildi ama eşya benim.</dt>
          <dd>Mesajla bulan kişiye ek bilgi verebilirsin. Aynı eşya için en fazla 2 talebin reddedilebilir (tahminle sahiplenmeyi önlemek için).</dd>
          <dt>Verilerimi silebilir miyim?</dt>
          <dd>Evet. Giriş yaptıktan sonra <strong>Hesabım</strong> sayfasından hesabını ve kişisel verilerini silebilirsin. Ayrıntılar: <Link to="/kvkk">KVKK Aydınlatma Metni</Link>.</dd>
          <dt>Bu üniversitenin resmî hizmeti mi?</dt>
          <dd>Hayır. KampüsBul, Topluma Hizmet Uygulamaları dersi kapsamında geliştirilen bir öğrenci projesidir.</dd>
        </dl>
      </Bolum>
    </article>
  );
}

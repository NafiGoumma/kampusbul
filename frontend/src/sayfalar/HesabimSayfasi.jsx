import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { kimlikApi } from '../api/hizmetler';
import { useOturum } from '../baglam/OturumBaglami';
import { SayfaBasligi, SifreAlani, Uyari, Yukleniyor } from '../bilesenler/Ortak';
import { hataMetni } from '../yardimcilar/bicim';

/** Profil bilgileri ve KVKK silme hakkı ("Hesabımı sil"). */
export default function HesabimSayfasi() {
  const { cikis, yonetici } = useOturum();
  const [ben, setBen] = useState(null);
  const [hata, setHata] = useState('');
  const [sifre, setSifre] = useState('');
  const [anladim, setAnladim] = useState(false);
  const [silHata, setSilHata] = useState('');
  const [mesgul, setMesgul] = useState(false);

  useEffect(() => { kimlikApi.ben().then(setBen).catch((h) => setHata(hataMetni(h))); }, []);

  async function sil(e) {
    e.preventDefault();
    setSilHata(''); setMesgul(true);
    try {
      const r = await kimlikApi.hesabimiSil(sifre);
      cikis(r.mesaj); // korumalı rota girişe yönlendirir; mesaj orada gösterilir
    } catch (h) {
      setSilHata(hataMetni(h));
      setMesgul(false);
    }
  }

  return (
    <div className="row justify-content-center">
      <div className="col-12 col-lg-8">
        <SayfaBasligi>Hesabım</SayfaBasligi>
        <Uyari>{hata}</Uyari>
        {!ben && !hata && <Yukleniyor />}
        {ben && (
          <section className="card card-body mb-4" aria-labelledby="profil-baslik">
            <h2 id="profil-baslik" className="h5">Profil</h2>
            <dl className="row mb-0">
              <dt className="col-5 col-sm-4">Ad soyad</dt><dd className="col-7 col-sm-8">{ben.ad} {ben.soyad}</dd>
              <dt className="col-5 col-sm-4">Öğrenci no</dt><dd className="col-7 col-sm-8">{ben.ogrenciNo}</dd>
              <dt className="col-5 col-sm-4">E-posta</dt><dd className="col-7 col-sm-8 text-break">{ben.eposta}</dd>
              <dt className="col-5 col-sm-4">Rol</dt><dd className="col-7 col-sm-8">{yonetici ? 'Yönetici' : 'Öğrenci'}</dd>
            </dl>
            <p className="small text-body-secondary mt-2 mb-0">
              Telefon numaranız istenmez ve saklanmaz. Kişisel verilerinizin nasıl işlendiği: <Link to="/kvkk">KVKK Aydınlatma Metni</Link>.
              Şifrenizi değiştirmek için çıkış yapıp <Link to="/sifremi-unuttum">Şifremi unuttum</Link> adımlarını izleyebilirsiniz.
            </p>
          </section>
        )}

        <section className="card card-body border-danger" aria-labelledby="sil-baslik">
          <h2 id="sil-baslik" className="h5">Hesabımı sil</h2>
          {yonetici ? (
            <p className="mb-0">Yönetici hesabı bu sayfadan silinemez. Önce yönetici rolünü ekipte başka birine devredin.</p>
          ) : (
            <>
              <p className="small mb-2">KVKK kapsamındaki silme hakkınızı buradan kullanabilirsiniz. Hesabınızı sildiğinizde:</p>
              <ul className="small">
                <li>Ad, soyad, öğrenci numarası, e-posta ve şifreniz silinir; bir daha bu hesapla giriş yapılamaz.</li>
                <li>Açık ilanlarınız kapatılır; ilan metinleri, gizli ayrıntılar ve <strong>fotoğraflar silinir</strong>.</li>
                <li>Açık eşleşmeleriniz kapatılır, karşı tarafa bilgi verilir; gönderdiğiniz mesajlar silinir.</li>
                <li>Tamamlanmış teslimler, kimseyle ilişkilendirilmeden yalnızca anonim istatistik olarak kalır.</li>
              </ul>
              <p className="small">Bu işlem geri alınamaz. Aynı öğrenci e-postasıyla daha sonra yeniden kayıt olabilirsiniz.</p>
              <Uyari>{silHata}</Uyari>
              <form onSubmit={sil} noValidate>
                <label htmlFor="sil-sifre" className="form-label">Onaylamak için şifreniz</label>
                <div style={{ maxWidth: 360 }} className="mb-3">
                  <SifreAlani id="sil-sifre" otomatikTamamlama="current-password" value={sifre} onChange={(e) => setSifre(e.target.value)} />
                </div>
                <div className="form-check mb-3">
                  <input id="sil-anladim" type="checkbox" className="form-check-input" checked={anladim} onChange={(e) => setAnladim(e.target.checked)} />
                  <label htmlFor="sil-anladim" className="form-check-label">Hesabımın ve kişisel verilerimin kalıcı olarak silineceğini anladım.</label>
                </div>
                <button type="submit" className="btn btn-danger" disabled={mesgul || !anladim || !sifre}>
                  {mesgul ? 'Siliniyor…' : 'Hesabımı kalıcı olarak sil'}
                </button>
              </form>
            </>
          )}
        </section>
      </div>
    </div>
  );
}

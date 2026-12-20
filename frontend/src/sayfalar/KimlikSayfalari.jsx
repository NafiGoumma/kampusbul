import { useEffect, useRef, useState } from 'react';
import { Link, Navigate, useLocation, useNavigate, useSearchParams } from 'react-router-dom';
import { kimlikApi } from '../api/hizmetler';
import { useOturum } from '../baglam/OturumBaglami';
import { SayfaBasligi, SifreAlani, Uyari } from '../bilesenler/Ortak';
import { hataMetni, IZINLI_ALAN_ADI, ogrenciEpostasiMi, sifreHatalari } from '../yardimcilar/bicim';
import { Ikon } from '../bilesenler/Ikon';

/** Giriş/kayıt sayfalarında geniş ekranda görünen marka paneli (süs; sayfa içeriği formdadır). */
function KimlikPaneli() {
  return (
    <aside className="col-lg-5 d-none d-lg-block kimlik-panel" aria-hidden="true">
      <img src="/selcuk-logo.png" alt="" width="72" height="72" className="selcuk-logo selcuk-logo-panel" />
      <p className="kimlik-panel-ust">Selçuk Üniversitesi öğrencileri için</p>
      <p className="kimlik-panel-baslik">Kaybolan her şeyin kampüste bir yolu vardır.</p>
      <ul className="kimlik-panel-liste">
        <li><Ikon ad="bulunan" boyut={20} /> Kayıp ve bulunan ilanlar otomatik eşleşir</li>
        <li><Ikon ad="kalkan" boyut={20} /> Telefon paylaşmadan, site içi güvenli mesajlaşma</li>
        <li><Ikon ad="kitap" boyut={20} /> Tek kullanımlık kodla güvenli teslim</li>
      </ul>
    </aside>
  );
}

export function GirisSayfasi() {
  const { giris, girisYapti, cikisBilgisi } = useOturum();
  const git = useNavigate();
  const konum = useLocation();
  const [eposta, setEposta] = useState('');
  const [sifre, setSifre] = useState('');
  const [hata, setHata] = useState('');
  const [dogrulanmamis, setDogrulanmamis] = useState(false);
  const [bilgi, setBilgi] = useState(cikisBilgisi || '');
  const [gonderiliyor, setGonderiliyor] = useState(false);

  if (girisYapti) return <Navigate to={konum.state?.geri ?? '/'} replace />;

  async function gonder(e) {
    e.preventDefault();
    setHata(''); setBilgi(''); setDogrulanmamis(false);
    setGonderiliyor(true);
    try {
      await giris(eposta.trim(), sifre);
      git(konum.state?.geri ?? '/', { replace: true });
    } catch (h) {
      const m = hataMetni(h);
      setHata(m);
      setDogrulanmamis(m.includes('doğrulayın'));
    } finally {
      setGonderiliyor(false);
    }
  }

  async function tekrarGonder() {
    try {
      const r = await kimlikApi.dogrulamaTekrar(eposta.trim());
      setBilgi(r.mesaj);
      setHata('');
    } catch (h) {
      setHata(hataMetni(h));
    }
  }

  return (
    <div className="row justify-content-center align-items-center g-4 kimlik-satir">
      <KimlikPaneli />
      <div className="col-12 col-sm-10 col-md-7 col-lg-5">
        <SayfaBasligi alt="Kayıp eşyanı bul, bulduğun eşyayı sahibine ulaştır.">Giriş yap</SayfaBasligi>
        <p className="small"><Link to="/nasil-kullanilir">KampüsBul nasıl çalışır?</Link></p>
        <Uyari>{hata}</Uyari>
        <Uyari tur="success">{bilgi}</Uyari>
        {dogrulanmamis && (
          <p><button type="button" className="btn btn-link p-0" onClick={tekrarGonder}>Doğrulama e-postasını yeniden gönder</button></p>
        )}
        <form onSubmit={gonder} noValidate className="card card-body">
          <div className="mb-3">
            <label htmlFor="eposta" className="form-label">Öğrenci e-postası</label>
            <input id="eposta" type="email" className="form-control" autoComplete="username" required
              value={eposta} onChange={(e) => setEposta(e.target.value)} placeholder={`ogrencino@${IZINLI_ALAN_ADI}`} />
          </div>
          <div className="mb-3">
            <label htmlFor="sifre" className="form-label">Şifre</label>
            <SifreAlani id="sifre" otomatikTamamlama="current-password" required value={sifre} onChange={(e) => setSifre(e.target.value)} />
          </div>
          <button type="submit" className="btn btn-primary w-100" disabled={gonderiliyor || !eposta || !sifre}>
            {gonderiliyor ? 'Giriş yapılıyor…' : 'Giriş yap'}
          </button>
          <p className="small text-body-secondary mt-3 mb-0">
            Art arda 5 hatalı denemede hesabınız güvenlik için 15 dakika kilitlenir.
          </p>
        </form>
        <p className="mt-3 d-flex flex-wrap justify-content-between gap-2">
          <span>Hesabın yok mu? <Link to="/kayit">Kayıt ol</Link></span>
          <Link to="/sifremi-unuttum">Şifremi unuttum</Link>
        </p>
      </div>
    </div>
  );
}

export function KayitSayfasi() {
  const { girisYapti } = useOturum();
  const [f, setF] = useState({ ogrenciNo: '', ad: '', soyad: '', eposta: '', sifre: '', sifreTekrar: '', kvkkOnay: false });
  const [denendi, setDenendi] = useState(false);
  const [hata, setHata] = useState('');
  const [tamam, setTamam] = useState('');
  const [gonderiliyor, setGonderiliyor] = useState(false);
  const tamamRef = useRef(null);

  useEffect(() => { if (tamam) tamamRef.current?.focus(); }, [tamam]);

  if (girisYapti) return <Navigate to="/" replace />;

  const degistir = (alan) => (e) => setF({ ...f, [alan]: e.target.type === 'checkbox' ? e.target.checked : e.target.value });

  const hatalar = {
    ogrenciNo: /^\d{6,12}$/.test(f.ogrenciNo.trim()) ? '' : 'Öğrenci numarası 6–12 haneli olmalıdır.',
    ad: f.ad.trim().length >= 2 ? '' : 'Adınızı giriniz.',
    soyad: f.soyad.trim().length >= 2 ? '' : 'Soyadınızı giriniz.',
    eposta: ogrenciEpostasiMi(f.eposta) ? '' : `Yalnızca @${IZINLI_ALAN_ADI} uzantılı öğrenci e-postası kabul edilir.`,
    sifre: sifreHatalari(f.sifre).length ? `Şifre ${sifreHatalari(f.sifre).join(', ')} içermelidir.` : '',
    sifreTekrar: f.sifre === f.sifreTekrar ? '' : 'Şifreler aynı değil.',
    kvkkOnay: f.kvkkOnay ? '' : 'Devam etmek için aydınlatma metnini onaylamalısınız.'
  };
  const gecerli = Object.values(hatalar).every((h) => !h);
  const goster = (alan) => denendi && hatalar[alan];

  async function gonder(e) {
    e.preventDefault();
    setDenendi(true);
    setHata('');
    if (!gecerli) {
      const ilk = Object.keys(hatalar).find((k) => hatalar[k]);
      document.getElementById(ilk)?.focus();
      return;
    }
    setGonderiliyor(true);
    try {
      const r = await kimlikApi.kayit({
        ogrenciNo: f.ogrenciNo.trim(), ad: f.ad.trim(), soyad: f.soyad.trim(),
        eposta: f.eposta.trim().toLowerCase(), sifre: f.sifre, kvkkOnay: f.kvkkOnay
      });
      setTamam(r.mesaj);
    } catch (h) {
      setHata(hataMetni(h));
    } finally {
      setGonderiliyor(false);
    }
  }

  if (tamam) {
    return (
      <div className="row justify-content-center">
        <div className="col-12 col-md-8 col-lg-6">
          <SayfaBasligi>Kaydınız alındı</SayfaBasligi>
          <div className="alert alert-success" role="status" tabIndex={-1} ref={tamamRef}>{tamam}</div>
          <p>E-posta birkaç dakika içinde gelmezse <strong>İstenmeyen Posta</strong> (gereksiz/spam) klasörünü kontrol edin; oradaysa e-postayı açıp <strong>“İstenmeyen Posta Değil”</strong> deyin ki sonraki bildirimler gelen kutusuna düşsün. Doğruladıktan sonra <Link to="/giris">giriş yapabilirsiniz</Link>.</p>
        </div>
      </div>
    );
  }

  const Alan = ({ id, etiket, tip = 'text', ...rest }) => (
    <div className="mb-3">
      <label htmlFor={id} className="form-label">{etiket}</label>
      <input id={id} type={tip} className={`form-control ${goster(id) ? 'is-invalid' : ''}`}
        value={f[id]} onChange={degistir(id)} aria-invalid={!!goster(id)}
        aria-describedby={goster(id) ? `${id}-hata` : undefined} required {...rest} />
      {goster(id) && <div id={`${id}-hata`} className="invalid-feedback">{hatalar[id]}</div>}
    </div>
  );

  return (
    <div className="row justify-content-center align-items-center g-4 kimlik-satir">
      <KimlikPaneli />
      <div className="col-12 col-md-9 col-lg-6">
        <SayfaBasligi alt="Yalnızca Selçuk Üniversitesi öğrenci e-postasıyla kayıt olunabilir.">Kayıt ol</SayfaBasligi>
        <Uyari>{hata}</Uyari>
        <form onSubmit={gonder} noValidate className="card card-body">
          {Alan({ id: 'ogrenciNo', etiket: 'Öğrenci numarası', inputMode: 'numeric', autoComplete: 'off' })}
          <div className="row">
            <div className="col-sm-6">{Alan({ id: 'ad', etiket: 'Ad', autoComplete: 'given-name' })}</div>
            <div className="col-sm-6">{Alan({ id: 'soyad', etiket: 'Soyad', autoComplete: 'family-name' })}</div>
          </div>
          {Alan({ id: 'eposta', etiket: 'Öğrenci e-postası', tip: 'email', autoComplete: 'email', placeholder: `ogrencino@${IZINLI_ALAN_ADI}` })}
          <div className="mb-3">
            <label htmlFor="sifre" className="form-label">Şifre</label>
            <SifreAlani id="sifre" value={f.sifre} onChange={degistir('sifre')} hata={goster('sifre') ? hatalar.sifre : ''}
              yardimMetni="En az 8 karakter; büyük harf, küçük harf ve rakam içermeli." />
          </div>
          <div className="mb-3">
            <label htmlFor="sifreTekrar" className="form-label">Şifre (tekrar)</label>
            <SifreAlani id="sifreTekrar" value={f.sifreTekrar} onChange={degistir('sifreTekrar')} hata={goster('sifreTekrar') ? hatalar.sifreTekrar : ''} />
          </div>

          <p className="small mb-2">
            Telefon numaranız istenmez ve kaydedilmez. Taraflar yalnızca site içi mesajlaşmayla iletişim kurar.
          </p>
          <div className="form-check mb-3">
            <input id="kvkkOnay" type="checkbox" className={`form-check-input ${goster('kvkkOnay') ? 'is-invalid' : ''}`}
              checked={f.kvkkOnay} onChange={degistir('kvkkOnay')} aria-describedby="kvkk-aciklama" />
            <label htmlFor="kvkkOnay" className="form-check-label">
              <Link to="/kvkk" target="_blank" rel="noopener">KVKK Aydınlatma Metni</Link>'ni okudum; kişisel verilerimin
              bu metinde belirtilen amaçlarla işlenmesine açık rıza veriyorum.
            </label>
            {goster('kvkkOnay') && <div className="invalid-feedback d-block" id="kvkk-aciklama">{hatalar.kvkkOnay}</div>}
          </div>
          <button type="submit" className="btn btn-primary w-100" disabled={gonderiliyor}>
            {gonderiliyor ? 'Kaydediliyor…' : 'Kayıt ol'}
          </button>
        </form>
        <p className="mt-3">Zaten hesabın var mı? <Link to="/giris">Giriş yap</Link></p>
      </div>
    </div>
  );
}

export function EpostaDogrulaSayfasi() {
  const [params] = useSearchParams();
  const [durum, setDurum] = useState({ yukleniyor: true, mesaj: '', hata: '' });
  const calisti = useRef(false);

  useEffect(() => {
    if (calisti.current) return;
    calisti.current = true;
    const kullanici = Number(params.get('kullanici'));
    const kod = params.get('kod');
    if (!kullanici || !kod) {
      setDurum({ yukleniyor: false, mesaj: '', hata: 'Doğrulama bağlantısı eksik ya da hatalı.' });
      return;
    }
    kimlikApi.epostaDogrula(kullanici, kod)
      .then((r) => setDurum({ yukleniyor: false, mesaj: r.mesaj, hata: '' }))
      .catch((h) => setDurum({ yukleniyor: false, mesaj: '', hata: hataMetni(h) }));
  }, [params]);

  return (
    <div className="row justify-content-center">
      <div className="col-12 col-md-8 col-lg-6">
        <SayfaBasligi>E-posta doğrulama</SayfaBasligi>
        {durum.yukleniyor && <p role="status">Doğrulanıyor…</p>}
        <Uyari tur="success">{durum.mesaj}</Uyari>
        <Uyari>{durum.hata}</Uyari>
        {!durum.yukleniyor && <Link className="btn btn-primary" to="/giris">Giriş sayfasına git</Link>}
      </div>
    </div>
  );
}

export function SifremiUnuttumSayfasi() {
  const [eposta, setEposta] = useState('');
  const [sonuc, setSonuc] = useState({ tamam: '', hata: '' });
  const [gonderiliyor, setGonderiliyor] = useState(false);

  async function gonder(e) {
    e.preventDefault();
    setGonderiliyor(true);
    try {
      const r = await kimlikApi.sifreSifirlamaIste(eposta.trim());
      setSonuc({ tamam: r.mesaj, hata: '' });
    } catch (h) {
      setSonuc({ tamam: '', hata: hataMetni(h) });
    } finally {
      setGonderiliyor(false);
    }
  }

  return (
    <div className="row justify-content-center">
      <div className="col-12 col-sm-10 col-md-7 col-lg-5">
        <SayfaBasligi alt="Öğrenci e-postanıza tek kullanımlık bir sıfırlama bağlantısı göndeririz.">Şifremi unuttum</SayfaBasligi>
        <Uyari tur="success">{sonuc.tamam}</Uyari>
        <Uyari>{sonuc.hata}</Uyari>
        {!sonuc.tamam && (
          <form onSubmit={gonder} noValidate className="card card-body">
            <label htmlFor="eposta" className="form-label">Öğrenci e-postası</label>
            <input id="eposta" type="email" className="form-control mb-3" autoComplete="username" required
              value={eposta} onChange={(e) => setEposta(e.target.value)} placeholder={`ogrencino@${IZINLI_ALAN_ADI}`} />
            <button type="submit" className="btn btn-primary w-100" disabled={gonderiliyor || !eposta.trim()}>
              {gonderiliyor ? 'Gönderiliyor…' : 'Sıfırlama bağlantısı gönder'}
            </button>
          </form>
        )}
        <p className="mt-3"><Link to="/giris">Giriş sayfasına dön</Link></p>
      </div>
    </div>
  );
}

export function SifreSifirlaSayfasi() {
  const [params] = useSearchParams();
  const kullanici = Number(params.get('kullanici'));
  const kod = params.get('kod');
  const [sifre, setSifre] = useState('');
  const [tekrar, setTekrar] = useState('');
  const [denendi, setDenendi] = useState(false);
  const [sonuc, setSonuc] = useState({ tamam: '', hata: '' });
  const [gonderiliyor, setGonderiliyor] = useState(false);

  const sifreHatasi = sifreHatalari(sifre).length ? `Şifre ${sifreHatalari(sifre).join(', ')} içermelidir.` : '';
  const tekrarHatasi = sifre === tekrar ? '' : 'Şifreler aynı değil.';

  async function gonder(e) {
    e.preventDefault();
    setDenendi(true);
    if (sifreHatasi) { document.getElementById('yeniSifre')?.focus(); return; }
    if (tekrarHatasi) { document.getElementById('yeniSifreTekrar')?.focus(); return; }
    setGonderiliyor(true);
    try {
      const r = await kimlikApi.sifreSifirla(kullanici, kod, sifre);
      setSonuc({ tamam: r.mesaj, hata: '' });
    } catch (h) {
      setSonuc({ tamam: '', hata: hataMetni(h) });
    } finally {
      setGonderiliyor(false);
    }
  }

  const bozuk = !kullanici || !kod;
  return (
    <div className="row justify-content-center">
      <div className="col-12 col-sm-10 col-md-7 col-lg-5">
        <SayfaBasligi>Yeni şifre belirle</SayfaBasligi>
        <Uyari tur="success">{sonuc.tamam}</Uyari>
        <Uyari>{bozuk ? 'Sıfırlama bağlantısı eksik ya da hatalı.' : sonuc.hata}</Uyari>
        {sonuc.tamam ? (
          <Link className="btn btn-primary" to="/giris">Giriş yap</Link>
        ) : !bozuk && (
          <form onSubmit={gonder} noValidate className="card card-body">
            <label htmlFor="yeniSifre" className="form-label">Yeni şifre</label>
            <SifreAlani id="yeniSifre" value={sifre} onChange={(e) => setSifre(e.target.value)}
              hata={denendi ? sifreHatasi : ''} yardimMetni="En az 8 karakter; büyük harf, küçük harf ve rakam içermeli." />
            <label htmlFor="yeniSifreTekrar" className="form-label mt-3">Yeni şifre (tekrar)</label>
            <SifreAlani id="yeniSifreTekrar" value={tekrar} onChange={(e) => setTekrar(e.target.value)} hata={denendi ? tekrarHatasi : ''} />
            <button type="submit" className="btn btn-primary w-100 mt-3" disabled={gonderiliyor}>
              {gonderiliyor ? 'Kaydediliyor…' : 'Şifreyi değiştir'}
            </button>
          </form>
        )}
      </div>
    </div>
  );
}

/**
 * KVKK Aydınlatma Metni – ŞABLON. Yayına almadan önce ekip ve danışman tarafından gözden geçirilmelidir.
 */
export function KvkkSayfasi() {
  return (
    <article className="bg-white rounded p-3 p-md-4 border" style={{ maxWidth: 820 }}>
      <SayfaBasligi alt="Sürüm 1.1 · 6698 sayılı Kişisel Verilerin Korunması Kanunu (KVKK) md. 10 kapsamında">
        KVKK Aydınlatma Metni
      </SayfaBasligi>
      <div className="alert alert-warning small" role="note">
        Bu metin bir şablondur; proje ekibi ve danışman tarafından gözden geçirilmeden yayına alınmamalıdır.
      </div>

      <h2 className="h5">1. Veri sorumlusu</h2>
      <p>
        KampüsBul, Selçuk Üniversitesi Teknoloji Fakültesi Bilgisayar Mühendisliği Bölümü öğrencilerinin Topluma Hizmet
        Uygulamaları dersi kapsamında yürüttüğü bir öğrenci projesidir. <strong>Resmî bir üniversite hizmeti değildir.</strong>{' '}
        Verileriniz proje ekibi tarafından yalnızca bu metinde belirtilen amaçlarla işlenir.
      </p>

      <h2 className="h5">2. İşlenen kişisel veriler</h2>
      <ul>
        <li>Kimlik ve iletişim: öğrenci numarası, ad soyad, öğrenci e-posta adresi.</li>
        <li>İlan bilgileri: eşya türü, açıklaması, kategori, kampüs içi konum ve tarih.</li>
        <li>
          Harita konumu (isteğe bağlı): ilan verirken haritada işaretlediğiniz noktanın enlem ve boylamı. &quot;Bulunduğum
          konumu kullan&quot; düğmesine basarsanız bu nokta cihazınızın konum servisinden alınır; tarayıcınız önce sizden izin
          ister. Konumunuz yalnızca düğmeye bastığınızda, bir kez okunur ve sürekli izlenmez. İşaretlenen nokta ilanı görenlere
          gösterilir; eşleştirmede kullanılmaz.
        </li>
        <li>Eşya fotoğrafları: yüklenirken konum (EXIF/GPS) ve cihaz bilgileri silinir.</li>
        <li>Site içi mesajlar ve teslim kayıtları.</li>
        <li>Güvenlik kayıtları: hatalı giriş denemeleri.</li>
      </ul>
      <p><strong>Telefon numarası toplanmaz.</strong> Mesajlarda ve ilanlarda yazılan telefon numaraları otomatik olarak gizlenir.</p>

      <h2 className="h5">3. İşleme amaçları</h2>
      <p>
        Kayıp ve bulunan eşyaların eşleştirilmesi, sahiplik doğrulaması, güvenli teslimin sağlanması, bildirim gönderilmesi,
        uygunsuz içeriğin denetlenmesi ve projenin etkisinin anonim istatistiklerle ölçülmesi.
      </p>

      <h2 className="h5">4. Hukuki sebep ve aktarım</h2>
      <p>
        Verileriniz açık rızanıza dayanılarak işlenir. Üçüncü kişilerle paylaşılmaz; yalnızca barındırma (bulut sunucu) ve
        e-posta gönderim hizmeti için teknik olarak gerekli ölçüde hizmet sağlayıcılar tarafından işlenebilir.
        Harita görüntüleri OpenStreetMap sunucularından yüklenir. Bu sırada tarayıcınızın IP adresi ve sitemizin adresi
        OpenStreetMap Vakfı&apos;na iletilir; ilan bilgileriniz, adınız ve işaretlediğiniz konum iletilmez.
        Eşleşen ilanlarda karşı tarafa adınız ancak sahiplik doğrulandıktan sonra, teslimde ad kontrolü için gösterilir.
      </p>

      <h2 className="h5">5. Saklama süresi</h2>
      <p>
        İlanlar en fazla 60 gün yayında kalır. Hesabınızı sildiğinizde kişisel verileriniz, ilan metinleriniz, fotoğraflarınız ve
        mesajlarınız silinir; tamamlanmış teslimler kimseyle ilişkilendirilmeden yalnızca anonim istatistik olarak kalır.
        Proje süresince oluşan test verileri proje sonunda silinir.
      </p>

      <h2 className="h5">6. Haklarınız (KVKK md. 11)</h2>
      <p>
        Verilerinizin işlenip işlenmediğini öğrenme, bilgi talep etme, düzeltilmesini veya silinmesini isteme ve
        açık rızanızı geri alma haklarına sahipsiniz. Hesabınızı ve kişisel verilerinizi giriş yaptıktan sonra
        "Hesabım" sayfasından kendiniz silebilirsiniz. Diğer başvurularınızı proje ekibine iletebilirsiniz.
      </p>
      <p className="mb-0"><Link to="/kayit">Kayıt sayfasına dön</Link></p>
    </article>
  );
}

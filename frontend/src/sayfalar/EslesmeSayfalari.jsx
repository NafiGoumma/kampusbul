import { useCallback, useEffect, useRef, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { bildirimApi, eslesmeApi, esyaApi, mesajApi } from '../api/hizmetler';
import { EslesmeDurumRozeti, KorumaliResim, OnayliDugme, SayfaBasligi, Uyari, Yukleniyor } from '../bilesenler/Ortak';
import { gunBicimle, hataMetni, zamanBicimle } from '../yardimcilar/bicim';
import { BosDurum } from '../bilesenler/Ikon';

const ADIMLAR = [
  { anahtar: 'eslesme', metin: 'Eşleşme bulundu' },
  { anahtar: 'talep', metin: '“Bu benim” talebi' },
  { anahtar: 'onay', metin: 'Sahiplik doğrulandı' },
  { anahtar: 'teslim', metin: 'Teslim edildi' }
];
const ADIM_SIRASI = { Onerildi: 0, TalepEdildi: 1, Onaylandi: 2, TeslimEdildi: 3 };

function DurumAdimlari({ durum }) {
  const simdi = ADIM_SIRASI[durum];
  if (simdi === undefined) return null;
  return (
    <ol className="adimlar mb-3" aria-label="Teslim süreci">
      {ADIMLAR.map((a, i) => {
        const tamam = i < simdi || durum === 'TeslimEdildi';
        const aktif = i === simdi && durum !== 'TeslimEdildi';
        return (
          <li key={a.anahtar} className={tamam ? 'tamam' : aktif ? 'simdi' : ''} aria-current={aktif ? 'step' : undefined}>
            <span className="visually-hidden">{tamam ? 'Tamamlandı: ' : aktif ? 'Şu anki adım: ' : 'Sıradaki: '}</span>
            {a.metin}
          </li>
        );
      })}
    </ol>
  );
}

export function EslesmelerSayfasi() {
  const [liste, setListe] = useState(null);
  const [hata, setHata] = useState('');
  useEffect(() => { eslesmeApi.listele().then(setListe).catch((h) => setHata(hataMetni(h))); }, []);

  return (
    <>
      <SayfaBasligi alt="Otomatik eşleşmeler, sahiplik talepleriniz ve bulduğunuz eşyalara gelen talepler.">Eşleşmeler</SayfaBasligi>
      <Uyari>{hata}</Uyari>
      {!liste && !hata && <Yukleniyor />}
      {liste?.length === 0 && <BosDurum ikon="eslesme" baslik="Henüz eşleşme yok.">İlan verdiğinizde uygun ilanlarla otomatik eşleştirilir.</BosDurum>}
      {liste?.length > 0 && (
        <ul className="list-group">
          {liste.map((e) => (
            <li key={e.id} className="list-group-item">
              <div className="d-flex flex-wrap justify-content-between align-items-start gap-2">
                <div>
                  <Link to={`/eslesmeler/${e.id}`} className="fw-semibold">{e.bulunanEsya.baslik}</Link>
                  <div className="small text-body-secondary">
                    {e.rolum === 'Bulan' ? 'Bulduğunuz eşya' : 'Sizin olabilecek eşya'} · {e.bulunanEsya.konumAd} · {gunBicimle(e.bulunanEsya.olayTarihi)}
                  </div>
                </div>
                <div className="d-flex gap-1 align-items-center">
                  {e.okunmamisMesajSayisi > 0 && <span className="badge text-bg-warning">{e.okunmamisMesajSayisi} yeni mesaj</span>}
                  <EslesmeDurumRozeti durum={e.durum} />
                </div>
              </div>
            </li>
          ))}
        </ul>
      )}
    </>
  );
}

export function EslesmeDetaySayfasi() {
  const { id } = useParams();
  const [e, setE] = useState(null);
  const [hata, setHata] = useState('');
  const [bilgi, setBilgi] = useState('');
  const [tarif, setTarif] = useState('');
  const [redNedeni, setRedNedeni] = useState('');
  const [gizli, setGizli] = useState(null);
  const [mesgul, setMesgul] = useState(false);

  const yukle = useCallback(() => eslesmeApi.detay(id).then(setE).catch((h) => setHata(hataMetni(h))), [id]);
  useEffect(() => { yukle(); }, [yukle]);

  useEffect(() => {
    if (e?.islemler.kararVerebilir) esyaApi.gizliAyrinti(e.bulunanEsya.id).then(setGizli).catch(() => {});
  }, [e]);

  async function islem(fn, basariMetni) {
    setHata(''); setBilgi(''); setMesgul(true);
    try {
      setE(await fn());
      setBilgi(basariMetni);
    } catch (h) {
      setHata(hataMetni(h));
    } finally {
      setMesgul(false);
    }
  }

  if (hata && !e) return <><SayfaBasligi>Eşleşme</SayfaBasligi><Uyari>{hata}</Uyari></>;
  if (!e) return <Yukleniyor />;

  const bulan = e.rolum === 'Bulan';
  const b = e.bulunanEsya;

  return (
    <>
      <nav aria-label="Konum" className="small mb-2"><Link to="/eslesmeler">Eşleşmeler</Link> / {b.baslik}</nav>
      <SayfaBasligi alt={bulan ? 'Bulduğunuz eşya için gelen talep' : 'Sizin olabilecek bulunan eşya'}>{b.baslik}</SayfaBasligi>
      <div className="mb-2"><EslesmeDurumRozeti durum={e.durum} /></div>
      <DurumAdimlari durum={e.durum} />
      <Uyari>{hata}</Uyari>
      <Uyari tur="success">{bilgi}</Uyari>

      <div className="row g-4">
        <div className="col-12 col-md-5">
          <KorumaliResim esyaId={b.id} fotografId={b.kapakFotografId} alt={`${b.baslik} fotoğrafı`} className="detay-foto" />
          <p className="small mt-2 mb-0">
            {b.kategoriAd} · {b.konumAd} · {gunBicimle(b.olayTarihi)}<br />
            <Link to={`/ilanlar/${b.id}`}>İlanı aç</Link>
            {e.kayipEsyaBaslik && <> · Bağlı kayıp ilan: <Link to={`/ilanlar/${e.kayipEsyaId}`}>{e.kayipEsyaBaslik}</Link></>}
          </p>
        </div>

        <div className="col-12 col-md-7 d-grid gap-3 align-content-start">
          {e.durum === 'Reddedildi' && <Uyari tur="warning">Talep reddedildi.{e.redNedeni && ` Not: ${e.redNedeni}`}</Uyari>}
          {e.durum === 'Iptal' && <Uyari tur="secondary">Bu eşleşme kapatıldı.</Uyari>}
          {e.durum === 'TeslimEdildi' && <Uyari tur="success">Eşya {zamanBicimle(e.teslimTarihi)} tarihinde teslim edildi. 🎉</Uyari>}

          {/* Kaybeden: otomatik öneri için "Bu benim" tarifi */}
          {e.islemler.talepEdebilir && (
            <form className="card card-body border-primary" onSubmit={(ev) => { ev.preventDefault(); islem(() => eslesmeApi.oneriyiTalepEt(e.id, tarif.trim()), 'Talebiniz bulan kişiye iletildi.'); }}>
              <h2 className="h5">Bu benim</h2>
              <p className="small">Eşyanın yalnızca sahibinin bilebileceği özelliklerini tarif edin. Bulan kişi tarifinizi, kaydettiği gizli ayrıntıyla karşılaştıracak.</p>
              <label htmlFor="tarif" className="form-label">Tarifiniz</label>
              <textarea id="tarif" className="form-control mb-2" rows={3} maxLength={500} value={tarif} onChange={(ev) => setTarif(ev.target.value)} />
              <button type="submit" className="btn btn-primary" disabled={mesgul || tarif.trim().length < 10}>Sahiplik talebi gönder</button>
            </form>
          )}

          {e.talepAciklamasi && (
            <section className="card card-body">
              <h2 className="h6">{bulan ? 'Talep edenin tarifi' : 'Tarifiniz'}</h2>
              <p className="mb-0" style={{ whiteSpace: 'pre-wrap' }}>{e.talepAciklamasi}</p>
            </section>
          )}

          {/* Bulan: tarif ↔ gizli ayrıntı karşılaştırması ve karar */}
          {e.islemler.kararVerebilir && (
            <section className="card card-body border-warning" aria-labelledby="karar-baslik">
              <h2 id="karar-baslik" className="h5">Karar verin</h2>
              {gizli && <p><span className="fw-semibold">Kaydettiğiniz gizli ayrıntı:</span> {gizli.gizliAyrinti}</p>}
              <p className="small">Tarif gizli ayrıntıyla uyuşuyorsa onaylayın. Emin değilseniz önce mesajla soru sorabilirsiniz.</p>
              <div className="d-flex flex-wrap gap-2 mb-2">
                <button type="button" className="btn btn-success" disabled={mesgul}
                  onClick={() => islem(() => eslesmeApi.onayla(e.id), 'Sahiplik doğrulandı. Mesajlaşarak buluşma ayarlayın.')}>Onayla</button>
              </div>
              <label htmlFor="red" className="form-label small">Reddetme notu (isteğe bağlı)</label>
              <div className="d-flex flex-wrap gap-2">
                <input id="red" className="form-control flex-grow-1" style={{ maxWidth: 360 }} maxLength={300} value={redNedeni} onChange={(ev) => setRedNedeni(ev.target.value)} />
                <button type="button" className="btn btn-outline-danger" disabled={mesgul}
                  onClick={() => islem(() => eslesmeApi.reddet(e.id, redNedeni.trim() || null), 'Talep reddedildi.')}>Reddet</button>
              </div>
            </section>
          )}

          {b.guvenligeBirakildi && e.durum === 'Onaylandi' && (
            <section className="card card-body border-warning" aria-labelledby="guvenlik-baslik">
              <h2 id="guvenlik-baslik" className="h6">Eşya kampüs güvenlik biriminde</h2>
              {bulan ? (
                <p className="small mb-0">Eşyayı güvenliğe bıraktınız. Sahibi ({e.karsiTarafAdSoyad}) öğrenci kartıyla alıp teslimi onaylayacak; buluşmanız gerekmez.</p>
              ) : (
                <>
                  <p className="small">
                    Eşyanızı <strong>öğrenci kartınızla</strong> kampüs güvenlik biriminden alın. Aldıktan sonra aşağıdaki düğmeyle teslimi onaylayın;
                    teslim kodu gerekmez.
                  </p>
                  <OnayliDugme className="btn btn-success align-self-start" disabled={mesgul}
                    onayMetni="Eşyanızı güvenlik biriminden teslim aldınız mı?"
                    onOnay={() => islem(() => eslesmeApi.guvenliktenTeslimAldim(e.id), 'Teslim kayda geçti.')}>
                    Teslim aldım
                  </OnayliDugme>
                </>
              )}
            </section>
          )}

          {e.karsiTarafAdSoyad && e.durum === 'Onaylandi' && !b.guvenligeBirakildi && (
            <section className="card card-body">
              <h2 className="h6">Buluşma</h2>
              <p className="mb-1">{bulan ? 'Eşyanın sahibi' : 'Eşyayı bulan kişi'}: <strong>{e.karsiTarafAdSoyad}</strong></p>
              <p className="small mb-0">
                Gündüz ve kalabalık bir yerde (ör. fakülte girişi, kantin) buluşun. Telefon numarası paylaşmanız gerekmez.
                {bulan ? ' Teslimden önce öğrenci kartındaki adı kontrol edin.' : ' Öğrenci kartınızı yanınızda bulundurun.'}
              </p>
            </section>
          )}

          <div className="d-flex flex-wrap gap-2">
            {e.mesajlasmaAcik && (
              <Link className="btn btn-outline-primary" to={`/mesajlar/${e.id}`}>
                Mesajlar{e.okunmamisMesajSayisi > 0 && <span className="badge text-bg-warning ms-1">{e.okunmamisMesajSayisi}</span>}
              </Link>
            )}
            {(e.islemler.teslimKoduOlusturabilir || (bulan && e.durum === 'Onaylandi' && !b.guvenligeBirakildi)) && (
              <Link className="btn btn-primary" to={`/teslim/${e.id}`}>{bulan ? 'Teslim kodunu gir' : 'Teslim kodum'}</Link>
            )}
            {e.islemler.iptalEdebilir && (
              <OnayliDugme
                onayMetni={bulan ? 'Onayı geri almak istediğinize emin misiniz?' : 'Bu eşleşmeyi kapatmak istediğinize emin misiniz?'}
                onOnay={() => islem(() => eslesmeApi.iptal(e.id), 'Eşleşme kapatıldı.')}
                disabled={mesgul}
              >
                {bulan ? 'Onayı geri al' : e.durum === 'Onerildi' ? 'Bu benim değil' : 'Talebimi geri çek'}
              </OnayliDugme>
            )}
          </div>

          {(e.islemler.bildirebilir || e.islemler.engelleyebilir) && (
            <SorunBolumu eslesme={e} onGuncel={setE} />
          )}
        </div>
      </div>
    </>
  );
}

/** Buluşmada güvenlik / anlaşmazlık: karşı tarafı yöneticiye bildir ya da eşleşmeyi kapat (engelle). */
function SorunBolumu({ eslesme, onGuncel }) {
  const [acik, setAcik] = useState(false);
  const [neden, setNeden] = useState('');
  const [durum, setDurum] = useState({ tamam: '', hata: '' });
  const [mesgul, setMesgul] = useState(false);

  async function bildir(ev) {
    ev.preventDefault();
    setMesgul(true);
    try {
      const r = await eslesmeApi.bildir(eslesme.id, neden.trim());
      setDurum({ tamam: r.mesaj, hata: '' });
      setAcik(false);
    } catch (h) {
      setDurum({ tamam: '', hata: hataMetni(h) });
    } finally {
      setMesgul(false);
    }
  }

  async function engelle() {
    setMesgul(true);
    try {
      onGuncel(await eslesmeApi.engelle(eslesme.id));
      setDurum({ tamam: 'Eşleşme kapatıldı; mesajlaşma sona erdi.', hata: '' });
    } catch (h) {
      setDurum({ tamam: '', hata: hataMetni(h) });
    } finally {
      setMesgul(false);
    }
  }

  return (
    <section id="sorun" className="border-top pt-3" aria-labelledby="sorun-baslik">
      <h2 id="sorun-baslik" className="h6">Bir sorun mu var?</h2>
      <p className="small text-body-secondary">
        Rahatsız edici davranış, şüpheli talep ya da buluşmada güvenlik sorunu yaşarsanız yöneticiye bildirin.
        Acil durumlarda kampüs güvenliğine veya 112'ye başvurun.
      </p>
      <Uyari tur="success">{durum.tamam}</Uyari>
      <Uyari>{durum.hata}</Uyari>
      {acik ? (
        <form onSubmit={bildir} className="card card-body mb-2" aria-label="Karşı tarafı bildir">
          <label htmlFor="bildir-neden" className="form-label">Ne oldu?</label>
          <textarea id="bildir-neden" className="form-control mb-2" rows={3} minLength={5} maxLength={500}
            value={neden} onChange={(ev) => setNeden(ev.target.value)} />
          <div className="d-flex gap-2">
            <button type="submit" className="btn btn-danger" disabled={mesgul || neden.trim().length < 5}>Yöneticiye bildir</button>
            <button type="button" className="btn btn-secondary" onClick={() => setAcik(false)}>Vazgeç</button>
          </div>
        </form>
      ) : (
        <div className="d-flex flex-wrap gap-2">
          {eslesme.islemler.bildirebilir && !durum.tamam && (
            <button type="button" className="btn btn-outline-danger" onClick={() => setAcik(true)}>Karşı tarafı bildir</button>
          )}
          {eslesme.islemler.engelleyebilir && (
            <OnayliDugme disabled={mesgul} onOnay={engelle}
              onayMetni={eslesme.rolum === 'Bulan'
                ? 'Eşleşme kapanacak ve bu kişi eşyanıza bir daha talep açamayacak. Emin misiniz?'
                : 'Eşleşme kapanacak ve mesajlaşma sona erecek. Emin misiniz?'}>
              Engelle
            </OnayliDugme>
          )}
        </div>
      )}
    </section>
  );
}

export function TeslimKoduSayfasi() {
  const { id } = useParams();
  const git = useNavigate();
  const [e, setE] = useState(null);
  const [kod, setKod] = useState(null);
  const [girilen, setGirilen] = useState('');
  const [adKontrolu, setAdKontrolu] = useState(false);
  const [hata, setHata] = useState('');
  const [mesgul, setMesgul] = useState(false);
  const kodRef = useRef(null);

  useEffect(() => { eslesmeApi.detay(id).then(setE).catch((h) => setHata(hataMetni(h))); }, [id]);
  useEffect(() => { if (kod) kodRef.current?.focus(); }, [kod]);

  async function kodOlustur() {
    setHata(''); setMesgul(true);
    try { setKod(await eslesmeApi.teslimKodu(id)); } catch (h) { setHata(hataMetni(h)); } finally { setMesgul(false); }
  }

  async function teslimEt(ev) {
    ev.preventDefault();
    setHata(''); setMesgul(true);
    try {
      await eslesmeApi.teslim(id, girilen.trim(), adKontrolu);
      git(`/eslesmeler/${id}`, { replace: true });
    } catch (h) {
      setHata(hataMetni(h));
    } finally {
      setMesgul(false);
    }
  }

  if (!e) return hata ? <Uyari>{hata}</Uyari> : <Yukleniyor />;
  const bulan = e.rolum === 'Bulan';

  return (
    <div className="row justify-content-center">
      <div className="col-12 col-md-8 col-lg-6">
        <nav aria-label="Konum" className="small mb-2"><Link to={`/eslesmeler/${id}`}>{e.bulunanEsya.baslik}</Link> / Teslim</nav>
        <SayfaBasligi alt="Tek kullanımlık kod girildiğinde teslim kayda geçer.">Teslim kodu</SayfaBasligi>
        <Uyari>{hata}</Uyari>
        {e.durum !== 'Onaylandi' && <Uyari tur="info">Teslim kodu yalnızca sahiplik doğrulandıktan sonra kullanılabilir.</Uyari>}
        {e.bulunanEsya.guvenligeBirakildi && e.durum === 'Onaylandi' && (
          <Uyari tur="warning">
            Eşya kampüs güvenlik biriminde; teslim kodu gerekmez. <Link to={`/eslesmeler/${id}`}>Eşleşmeye dön</Link>
          </Uyari>
        )}

        {!bulan && e.durum === 'Onaylandi' && !e.bulunanEsya.guvenligeBirakildi && (
          <section className="card card-body text-center">
            <p>Buluşmada eşyayı aldığınız anda bu kodu bulan kişiye <strong>söyleyin</strong>. Kodu önceden paylaşmayın.</p>
            {kod ? (
              <>
                <p className="teslim-kodu mb-1" tabIndex={-1} ref={kodRef} aria-live="assertive" aria-label={`Teslim kodunuz: ${kod.kod.split('').join(' ')}`}>
                  {kod.kod}
                </p>
                <p className="small text-body-secondary">Geçerlilik: {zamanBicimle(kod.gecerlilikBitis)} · Kod bir kez kullanılabilir; bu sayfadan çıkınca tekrar gösterilmez.</p>
                <button type="button" className="btn btn-outline-secondary" onClick={kodOlustur} disabled={mesgul}>Yeni kod oluştur</button>
              </>
            ) : (
              <>
                {e.teslimKoduOlusturuldu && <p className="small">Daha önce oluşturduğunuz kod hâlâ geçerli. Unuttuysanız yeni kod oluşturun (eskisi geçersiz olur).</p>}
                <button type="button" className="btn btn-primary btn-lg" onClick={kodOlustur} disabled={mesgul}>Teslim kodu oluştur</button>
              </>
            )}
          </section>
        )}

        {bulan && e.durum === 'Onaylandi' && !e.bulunanEsya.guvenligeBirakildi && (
          <form className="card card-body" onSubmit={teslimEt} noValidate>
            {!e.teslimKoduOlusturuldu && (
              <Uyari tur="info">Eşyanın sahibi henüz teslim kodu oluşturmadı. Buluşmada kodu oluşturup size söylemesini isteyin.</Uyari>
            )}
            <div className="form-check mb-3">
              <input id="adKontrolu" type="checkbox" className="form-check-input" checked={adKontrolu} onChange={(ev) => setAdKontrolu(ev.target.checked)} />
              <label htmlFor="adKontrolu" className="form-check-label">
                Öğrenci kartındaki adın <strong>{e.karsiTarafAdSoyad}</strong> olduğunu kontrol ettim.
              </label>
            </div>
            <label htmlFor="kod" className="form-label">Sahibin söylediği teslim kodu</label>
            <input id="kod" className="form-control form-control-lg text-center mb-3" inputMode="numeric" autoComplete="one-time-code"
              pattern="\d*" maxLength={10} value={girilen} onChange={(ev) => setGirilen(ev.target.value.replace(/\D/g, ''))} />
            <button type="submit" className="btn btn-success btn-lg" disabled={mesgul || !adKontrolu || girilen.length < 4}>Teslimi tamamla</button>
            <p className="small text-body-secondary mt-2 mb-0">5 hatalı denemede kod iptal edilir ve sahibin yeni kod oluşturması gerekir.</p>
          </form>
        )}
      </div>
    </div>
  );
}

export function MesajlarSayfasi() {
  const [liste, setListe] = useState(null);
  const [hata, setHata] = useState('');
  useEffect(() => { mesajApi.konusmalar().then(setListe).catch((h) => setHata(hataMetni(h))); }, []);

  return (
    <>
      <SayfaBasligi alt="Mesajlaşma, sahiplik talebi açıldıktan teslime kadar eşleşmenin iki tarafı arasında açıktır.">Mesajlar</SayfaBasligi>
      <Uyari>{hata}</Uyari>
      {!liste && !hata && <Yukleniyor />}
      {liste?.length === 0 && <BosDurum ikon="mesaj" baslik="Henüz konuşmanız yok.">Bir eşleşme onaylandığında buluşma için buradan yazışabilirsiniz.</BosDurum>}
      {liste?.length > 0 && (
        <ul className="list-group">
          {liste.map((k) => (
            <li key={k.eslesmeId} className="list-group-item">
              <div className="d-flex justify-content-between gap-2">
                <Link to={`/mesajlar/${k.eslesmeId}`} className="fw-semibold">{k.esyaBaslik}</Link>
                {k.okunmamisMesajSayisi > 0 && <span className="badge text-bg-warning">{k.okunmamisMesajSayisi} yeni</span>}
              </div>
              <div className="small text-body-secondary text-truncate">
                {k.rolum === 'Bulan' ? 'Bulduğunuz eşya' : 'Talep ettiğiniz eşya'} · {k.durumEtiketi}
                {k.sonMesaj && <> · “{k.sonMesaj}” · {zamanBicimle(k.sonMesajTarihi)}</>}
              </div>
            </li>
          ))}
        </ul>
      )}
    </>
  );
}

export function MesajDetaySayfasi() {
  const { id } = useParams();
  const [eslesme, setEslesme] = useState(null);
  const [mesajlar, setMesajlar] = useState([]);
  const [metin, setMetin] = useState('');
  const [hata, setHata] = useState('');
  const [gonderiliyor, setGonderiliyor] = useState(false);
  const listeRef = useRef(null);

  const yukle = useCallback(() => eslesmeApi.mesajlar(id).then(setMesajlar).catch((h) => setHata(hataMetni(h))), [id]);

  useEffect(() => {
    eslesmeApi.detay(id).then(setEslesme).catch((h) => setHata(hataMetni(h)));
    yukle();
    const z = setInterval(yukle, 10_000);
    return () => clearInterval(z);
  }, [id, yukle]);

  useEffect(() => { listeRef.current?.scrollTo({ top: listeRef.current.scrollHeight }); }, [mesajlar.length]);

  async function gonder(e) {
    e.preventDefault();
    if (!metin.trim()) return;
    setGonderiliyor(true); setHata('');
    try {
      const m = await eslesmeApi.mesajGonder(id, metin.trim());
      setMesajlar((l) => [...l, m]);
      setMetin('');
    } catch (h) {
      setHata(hataMetni(h));
    } finally {
      setGonderiliyor(false);
    }
  }

  return (
    <div className="row justify-content-center">
      <div className="col-12 col-lg-8">
        <nav aria-label="Konum" className="small mb-2"><Link to="/mesajlar">Mesajlar</Link>{eslesme && <> / <Link to={`/eslesmeler/${id}`}>{eslesme.bulunanEsya.baslik}</Link></>}</nav>
        <SayfaBasligi alt="Telefon numarası paylaşmayın; numaralar otomatik gizlenir.">Mesajlaşma</SayfaBasligi>
        <Uyari>{hata}</Uyari>
        <div ref={listeRef} className="mesaj-listesi border rounded p-2 mb-3 bg-body-tertiary d-flex flex-column gap-2" role="log" aria-live="polite" aria-label="Mesaj geçmişi" tabIndex={0}>
          {mesajlar.length === 0 && <p className="text-body-secondary small m-2">Henüz mesaj yok. Buluşma yeri ve saati için yazışabilirsiniz.</p>}
          {mesajlar.map((m) => (
            <div key={m.id} className={`mesaj rounded p-2 ${m.benimMesajim ? 'benim' : 'karsi'}`}>
              <span className="visually-hidden">{m.benimMesajim ? 'Siz: ' : 'Karşı taraf: '}</span>
              {m.icerik}
              <div className="small text-body-secondary mt-1">{zamanBicimle(m.gonderimTarihi)}</div>
            </div>
          ))}
        </div>
        {eslesme?.mesajlasmaAcik ? (
          <form onSubmit={gonder} className="d-flex gap-2">
            <label htmlFor="mesaj" className="visually-hidden">Mesajınız</label>
            <textarea id="mesaj" className="form-control" rows={2} maxLength={1000} value={metin} onChange={(e) => setMetin(e.target.value)}
              onKeyDown={(e) => { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); gonder(e); } }} />
            <button type="submit" className="btn btn-primary" disabled={gonderiliyor || !metin.trim()}>Gönder</button>
          </form>
        ) : eslesme && <Uyari tur="secondary">Bu eşleşmede mesajlaşma kapalı.</Uyari>}
        {eslesme?.islemler.bildirebilir && (
          <p className="small mt-3">Rahatsız edici bir durum mu var? <Link to={`/eslesmeler/${id}`}>Karşı tarafı bildirin ya da engelleyin</Link>.</p>
        )}
      </div>
    </div>
  );
}

export function BildirimlerSayfasi() {
  const [sonuc, setSonuc] = useState(null);
  const [sayfa, setSayfa] = useState(1);
  const [hata, setHata] = useState('');
  const git = useNavigate();

  const yukle = useCallback(() => bildirimApi.listele(sayfa).then(setSonuc).catch((h) => setHata(hataMetni(h))), [sayfa]);
  useEffect(() => { yukle(); }, [yukle]);

  async function ac(b) {
    if (!b.okundu) await bildirimApi.okundu(b.id).catch(() => {});
    if (b.ilgiliEslesmeId) git(`/eslesmeler/${b.ilgiliEslesmeId}`);
    else if (b.ilgiliEsyaId) git(`/ilanlar/${b.ilgiliEsyaId}`);
    else yukle();
  }

  return (
    <>
      <SayfaBasligi alt="Önemli bildirimler öğrenci e-postanıza da gönderilir.">Bildirimler</SayfaBasligi>
      <Uyari>{hata}</Uyari>
      {sonuc?.ogeler.some((b) => !b.okundu) && (
        <button type="button" className="btn btn-sm btn-outline-secondary mb-3" onClick={() => bildirimApi.tumuOkundu().then(yukle)}>Tümünü okundu say</button>
      )}
      {!sonuc && !hata && <Yukleniyor />}
      {sonuc?.ogeler.length === 0 && <BosDurum ikon="zil" baslik="Bildiriminiz yok.">Yeni eşleşme ve mesajlar burada görünür.</BosDurum>}
      {sonuc?.ogeler.length > 0 && (
        <ul className="list-group">
          {sonuc.ogeler.map((b) => (
            <li key={b.id} className={`list-group-item ${b.okundu ? '' : 'list-group-item-primary'}`}>
              <button type="button" className="btn btn-link text-start p-0 w-100 text-decoration-none text-body" onClick={() => ac(b)}>
                <span className="d-flex justify-content-between gap-2">
                  <span className="fw-semibold">{!b.okundu && <span className="visually-hidden">Okunmamış: </span>}{b.baslik}</span>
                  <small className="text-body-secondary text-nowrap">{zamanBicimle(b.olusturmaTarihi)}</small>
                </span>
                <span className="d-block small">{b.icerik}</span>
              </button>
            </li>
          ))}
        </ul>
      )}
      {sonuc?.toplamSayfa > 1 && (
        <div className="d-flex gap-2 justify-content-center mt-3">
          <button type="button" className="btn btn-outline-secondary" disabled={sayfa <= 1} onClick={() => setSayfa(sayfa - 1)}>Önceki</button>
          <span className="align-self-center">{sayfa} / {sonuc.toplamSayfa}</span>
          <button type="button" className="btn btn-outline-secondary" disabled={sayfa >= sonuc.toplamSayfa} onClick={() => setSayfa(sayfa + 1)}>Sonraki</button>
        </div>
      )}
    </>
  );
}

import { useEffect, useMemo, useRef, useState } from 'react';
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom';
import { eslesmeApi, esyaApi, sozlukApi } from '../api/hizmetler';
import { KonumGosteriHarita, KonumSeciciHarita } from '../bilesenler/Harita';
import {
  BuyukGorselKatmani, EslesmeDurumRozeti, IlanDurumRozeti, KorumaliResim, OnayliDugme, SayfaBasligi, TurRozeti, Uyari, Yukleniyor
} from '../bilesenler/Ortak';
import {
  bugunIso, dosyaBoyutu, goreliZaman, gunBicimle, hataMetni, IZINLI_FOTOGRAF_TURLERI, MAKS_FOTOGRAF, MAKS_FOTOGRAF_BAYT, zamanBicimle
} from '../yardimcilar/bicim';

function useSozluk() {
  const [s, setS] = useState({ kategoriler: [], konumlar: [] });
  useEffect(() => {
    Promise.all([sozlukApi.kategoriler(), sozlukApi.konumlar()])
      .then(([kategoriler, konumlar]) => setS({ kategoriler, konumlar }))
      .catch(() => {});
  }, []);
  return s;
}

export function IlanKarti({ ilan }) {
  return (
    <article className="card h-100 ilan-karti">
      <KorumaliResim esyaId={ilan.id} fotografId={ilan.kapakFotografId} alt="" className="kart-foto" />
      <div className="card-body d-flex flex-column">
        <div className="d-flex flex-wrap gap-1 mb-2">
          <TurRozeti tur={ilan.tur} />
          <IlanDurumRozeti tur={ilan.tur} durum={ilan.durum} />
          {ilan.benimIlanim && <span className="badge text-bg-light border">Benim ilanım</span>}
          {ilan.guvenligeBirakildi && <span className="badge text-bg-warning">Kampüs güvenliğinde</span>}
        </div>
        <h2 className="h6 card-title">
          <Link to={`/ilanlar/${ilan.id}`} className="stretched-link text-decoration-none">{ilan.baslik}</Link>
        </h2>
        <p className="card-text small text-body-secondary mb-0 mt-auto">
          {ilan.kategoriAd} · {ilan.konumAd}<br />
          <time dateTime={ilan.olayTarihi}>{gunBicimle(ilan.olayTarihi)} · {goreliZaman(ilan.olayTarihi)}</time>
        </p>
      </div>
    </article>
  );
}

const GELISMIS_ALANLAR = ['kategoriId', 'konumId', 'baslangic', 'bitis', 'teslimEdilenler'];

export function IlanListesiSayfasi() {
  const { kategoriler, konumlar } = useSozluk();
  const [params, setParams] = useSearchParams();
  const [form, setForm] = useState(() => Object.fromEntries(params.entries()));
  const [sonuc, setSonuc] = useState(null);
  const [hata, setHata] = useState('');
  const [gelismisAcik, setGelismisAcik] = useState(() => GELISMIS_ALANLAR.some((a) => params.get(a)));
  const sayfa = Number(params.get('sayfa') || 1);
  const gelismisSayisi = GELISMIS_ALANLAR.filter((a) => form[a]).length;

  useEffect(() => {
    let iptal = false;
    const p = Object.fromEntries([...params.entries()].filter(([, v]) => v !== ''));
    if (p.teslimEdilenler) {
      p.durum = ['Acik', 'EslesmeBulundu', 'SahiplikDogrulandi', 'TeslimEdildi'];
      delete p.teslimEdilenler;
    }
    setSonuc(null);
    esyaApi.ara({ ...p, sayfaBoyutu: 12 })
      .then((r) => !iptal && setSonuc(r))
      .catch((h) => !iptal && setHata(hataMetni(h)));
    return () => { iptal = true; };
  }, [params]);

  const degistir = (alan) => (e) => setForm({ ...form, [alan]: e.target.type === 'checkbox' ? (e.target.checked ? '1' : '') : e.target.value });

  function ara(e) {
    e.preventDefault();
    setParams(Object.fromEntries(Object.entries(form).filter(([k, v]) => v && k !== 'sayfa')));
  }

  function temizle() {
    setForm({});
    setParams({});
  }

  const sayfaya = (n) => setParams({ ...Object.fromEntries(params.entries()), sayfa: String(n) });

  return (
    <>
      <SayfaBasligi alt="Kampüste kaybedilen ve bulunan eşyalar. Aradığını bulamazsan ilan ver; eşleşme olunca haber veririz.">
        İlanlar
      </SayfaBasligi>

      <form className="card card-body mb-4" onSubmit={ara} role="search" aria-label="İlan arama">
        <div className="row g-2">
          <div className="col-12 col-md-5">
            <label htmlFor="q" className="form-label small">Anahtar kelime</label>
            <input id="q" type="search" className="form-control" value={form.q ?? ''} onChange={degistir('q')} maxLength={100} placeholder="ör. cüzdan, mavi" />
          </div>
          <div className="col-6 col-md-2">
            <label htmlFor="tur" className="form-label small">Tür</label>
            <select id="tur" className="form-select" value={form.tur ?? ''} onChange={degistir('tur')}>
              <option value="">Tümü</option>
              <option value="Kayip">Kayıp</option>
              <option value="Bulunan">Bulunan</option>
            </select>
          </div>
          <div className="col-12 col-md-5 d-flex flex-wrap align-items-end gap-2">
            <button type="submit" className="btn btn-primary">Ara</button>
            <button type="button" className="btn btn-outline-secondary" aria-expanded={gelismisAcik} aria-controls="gelismis-filtreler"
              onClick={() => setGelismisAcik((a) => !a)}>
              {gelismisAcik ? 'Filtreleri gizle' : 'Daha fazla filtre'}
              {gelismisSayisi > 0 && <span className="badge rounded-pill text-bg-primary ms-1">{gelismisSayisi}</span>}
            </button>
            {(form.q || form.tur || gelismisSayisi > 0) && (
              <button type="button" className="btn btn-link p-0 ms-1" onClick={temizle}>Temizle</button>
            )}
          </div>
        </div>

        {gelismisAcik && (
          <div className="row g-2 mt-1 pt-2 border-top" id="gelismis-filtreler">
            <div className="col-6 col-md-3">
              <label htmlFor="kategoriId" className="form-label small">Kategori</label>
              <select id="kategoriId" className="form-select" value={form.kategoriId ?? ''} onChange={degistir('kategoriId')}>
                <option value="">Tümü</option>
                {kategoriler.map((k) => <option key={k.id} value={k.id}>{k.ad}</option>)}
              </select>
            </div>
            <div className="col-12 col-md-3">
              <label htmlFor="konumId" className="form-label small">Konum</label>
              <select id="konumId" className="form-select" value={form.konumId ?? ''} onChange={degistir('konumId')}>
                <option value="">Tümü</option>
                {konumlar.map((k) => <option key={k.id} value={k.id}>{k.ad}</option>)}
              </select>
            </div>
            <div className="col-6 col-md-3">
              <label htmlFor="baslangic" className="form-label small">Tarih (başlangıç)</label>
              <input id="baslangic" type="date" className="form-control" value={form.baslangic ?? ''} onChange={degistir('baslangic')} max={bugunIso()} />
            </div>
            <div className="col-6 col-md-3">
              <label htmlFor="bitis" className="form-label small">Tarih (bitiş)</label>
              <input id="bitis" type="date" className="form-control" value={form.bitis ?? ''} onChange={degistir('bitis')} max={bugunIso()} />
            </div>
            <div className="col-12 d-flex align-items-center mt-1">
              <div className="form-check">
                <input id="teslimEdilenler" type="checkbox" className="form-check-input" checked={!!form.teslimEdilenler} onChange={degistir('teslimEdilenler')} />
                <label htmlFor="teslimEdilenler" className="form-check-label small">Teslim edilenleri de göster</label>
              </div>
            </div>
          </div>
        )}
      </form>

      <Uyari>{hata}</Uyari>
      {!sonuc && !hata && <Yukleniyor metin="İlanlar yükleniyor…" />}
      {sonuc && (
        <>
          <p className="small text-body-secondary" role="status" aria-live="polite">{sonuc.toplamKayit} ilan bulundu.</p>
          {sonuc.ogeler.length === 0 ? (
            <div className="text-center my-5">
              <p>Bu ölçütlere uyan ilan yok.</p>
              <Link to="/ilan-ver" className="btn btn-primary">İlan ver</Link>
            </div>
          ) : (
            <ul className="row row-cols-1 row-cols-sm-2 row-cols-lg-3 row-cols-xl-4 g-3 list-unstyled">
              {sonuc.ogeler.map((i) => <li key={i.id} className="col"><IlanKarti ilan={i} /></li>)}
            </ul>
          )}
          {sonuc.toplamSayfa > 1 && (
            <nav aria-label="Sayfalar" className="mt-4">
              <ul className="pagination justify-content-center">
                <li className={`page-item ${sayfa <= 1 ? 'disabled' : ''}`}>
                  <button type="button" className="page-link" onClick={() => sayfaya(sayfa - 1)} disabled={sayfa <= 1}>Önceki</button>
                </li>
                <li className="page-item active" aria-current="page"><span className="page-link">{sayfa} / {sonuc.toplamSayfa}</span></li>
                <li className={`page-item ${sayfa >= sonuc.toplamSayfa ? 'disabled' : ''}`}>
                  <button type="button" className="page-link" onClick={() => sayfaya(sayfa + 1)} disabled={sayfa >= sonuc.toplamSayfa}>Sonraki</button>
                </li>
              </ul>
            </nav>
          )}
        </>
      )}
    </>
  );
}

export function IlanVerSayfasi() {
  const { kategoriler, konumlar } = useSozluk();
  const git = useNavigate();
  const [f, setF] = useState({
    tur: 'Kayip', baslik: '', aciklama: '', renk: '', marka: '', kategoriId: '', konumId: '',
    olayTarihi: bugunIso(), gizliAyrinti: '', enlem: null, boylam: null
  });
  const [dosyalar, setDosyalar] = useState([]);
  const [dosyaHatasi, setDosyaHatasi] = useState('');
  const [denendi, setDenendi] = useState(false);
  const [hata, setHata] = useState('');
  const [gonderiliyor, setGonderiliyor] = useState(false);
  const dosyaRef = useRef(null);

  const onizlemeler = useMemo(() => dosyalar.map((d) => URL.createObjectURL(d)), [dosyalar]);
  useEffect(() => () => onizlemeler.forEach((u) => URL.revokeObjectURL(u)), [onizlemeler]);

  const bulunan = f.tur === 'Bulunan';
  const degistir = (alan) => (e) => setF({ ...f, [alan]: e.target.value });

  const hatalar = {
    baslik: f.baslik.trim().length >= 3 ? '' : 'Başlık en az 3 karakter olmalıdır.',
    aciklama: f.aciklama.trim().length >= 10 ? '' : 'Açıklama en az 10 karakter olmalıdır.',
    kategoriId: f.kategoriId ? '' : 'Kategori seçiniz.',
    konumId: f.konumId ? '' : 'Konum seçiniz.',
    olayTarihi: f.olayTarihi && f.olayTarihi <= bugunIso() && f.olayTarihi >= bugunIso(-60) ? '' : 'Tarih bugün ile son 60 gün arasında olmalıdır.',
    gizliAyrinti: !bulunan || f.gizliAyrinti.trim().length >= 3 ? '' : 'Bulunan eşya için gizli ayırt edici bilgi zorunludur.',
    fotograflar: !bulunan || dosyalar.length > 0 ? '' : 'Bulunan eşya için en az bir fotoğraf zorunludur.'
  };
  const goster = (a) => denendi && hatalar[a];

  function dosyaSec(e) {
    setDosyaHatasi('');
    const secilen = [...e.target.files];
    const uygun = [];
    for (const d of secilen) {
      if (!IZINLI_FOTOGRAF_TURLERI.includes(d.type)) { setDosyaHatasi(`${d.name}: yalnızca JPEG, PNG veya WEBP.`); continue; }
      if (d.size > MAKS_FOTOGRAF_BAYT) { setDosyaHatasi(`${d.name}: en fazla 5 MB olabilir (${dosyaBoyutu(d.size)}).`); continue; }
      uygun.push(d);
    }
    const yeni = [...dosyalar, ...uygun];
    if (yeni.length > MAKS_FOTOGRAF) setDosyaHatasi(`En fazla ${MAKS_FOTOGRAF} fotoğraf ekleyebilirsiniz.`);
    setDosyalar(yeni.slice(0, MAKS_FOTOGRAF));
    if (dosyaRef.current) dosyaRef.current.value = '';
  }

  async function gonder(e) {
    e.preventDefault();
    setDenendi(true);
    setHata('');
    const ilk = Object.keys(hatalar).find((k) => hatalar[k]);
    if (ilk) { document.getElementById(ilk)?.focus(); return; }

    const fd = new FormData();
    fd.append('Tur', f.tur);
    fd.append('Baslik', f.baslik.trim());
    fd.append('Aciklama', f.aciklama.trim());
    if (f.renk.trim()) fd.append('Renk', f.renk.trim());
    if (f.marka.trim()) fd.append('Marka', f.marka.trim());
    fd.append('KategoriId', f.kategoriId);
    fd.append('KonumId', f.konumId);
    if (f.enlem != null && f.boylam != null) { fd.append('Enlem', f.enlem); fd.append('Boylam', f.boylam); }
    fd.append('OlayTarihi', f.olayTarihi);
    if (bulunan) fd.append('GizliAyrinti', f.gizliAyrinti.trim());
    dosyalar.forEach((d) => fd.append('fotograflar', d, d.name));

    setGonderiliyor(true);
    try {
      const ilan = await esyaApi.olustur(fd);
      git(`/ilanlar/${ilan.id}`, { state: { yeni: true } });
    } catch (h) {
      setHata(hataMetni(h));
      window.scrollTo({ top: 0 });
    } finally {
      setGonderiliyor(false);
    }
  }

  const alanSinifi = (a) => `form-control ${goster(a) ? 'is-invalid' : ''}`;
  const hataNotu = (a) => goster(a) && <div id={`${a}-hata`} className="invalid-feedback d-block">{hatalar[a]}</div>;
  const aria = (a) => ({ 'aria-invalid': !!goster(a), 'aria-describedby': goster(a) ? `${a}-hata` : undefined });

  return (
    <div className="row justify-content-center">
      <div className="col-12 col-lg-8">
        <SayfaBasligi alt="Aynı kategori, aynı konum ve ±3 gün içindeki ilanlar otomatik eşleştirilir.">İlan ver</SayfaBasligi>
        <Uyari>{hata}</Uyari>
        <form onSubmit={gonder} noValidate className="card card-body">
          <fieldset className="mb-3">
            <legend className="form-label fs-6">İlan türü</legend>
            <div className="btn-group w-100" role="radiogroup">
              <input type="radio" className="btn-check" name="tur" id="tur-kayip" value="Kayip" checked={f.tur === 'Kayip'} onChange={degistir('tur')} />
              <label className="btn btn-outline-primary" htmlFor="tur-kayip">Eşyamı kaybettim</label>
              <input type="radio" className="btn-check" name="tur" id="tur-bulunan" value="Bulunan" checked={f.tur === 'Bulunan'} onChange={degistir('tur')} />
              <label className="btn btn-outline-primary" htmlFor="tur-bulunan">Bir eşya buldum</label>
            </div>
          </fieldset>

          <div className="mb-3">
            <label htmlFor="baslik" className="form-label">Başlık</label>
            <input id="baslik" className={alanSinifi('baslik')} value={f.baslik} onChange={degistir('baslik')} maxLength={100} {...aria('baslik')}
              placeholder={bulunan ? 'ör. Kantinde siyah cüzdan bulundu' : 'ör. Siyah deri cüzdan'} />
            {hataNotu('baslik')}
          </div>

          <div className="mb-3">
            <label htmlFor="aciklama" className="form-label">Açıklama</label>
            <textarea id="aciklama" rows={4} className={alanSinifi('aciklama')} value={f.aciklama} onChange={degistir('aciklama')} maxLength={1000} {...aria('aciklama')} />
            <div className="form-text">Telefon numarası yazmayın; yazılırsa otomatik gizlenir. {f.aciklama.length}/1000</div>
            {hataNotu('aciklama')}
          </div>

          <div className="row">
            <div className="col-md-6 mb-3">
              <label htmlFor="renk" className="form-label">Renk <span className="text-body-secondary fw-normal">(isteğe bağlı)</span></label>
              <input id="renk" className="form-control" value={f.renk} onChange={degistir('renk')} maxLength={30} placeholder="ör. Siyah" aria-describedby="renk-marka-not" />
            </div>
            <div className="col-md-6 mb-3">
              <label htmlFor="marka" className="form-label">Marka / model <span className="text-body-secondary fw-normal">(isteğe bağlı)</span></label>
              <input id="marka" className="form-control" value={f.marka} onChange={degistir('marka')} maxLength={50} placeholder="ör. Casio" aria-describedby="renk-marka-not" />
            </div>
            <div id="renk-marka-not" className="col-12 form-text mt-n2 mb-3">
              Bu alanlar ilanda herkese görünür.{bulunan && ' Sahibini doğrulamak için saklamak istediğiniz ayrıntıyı buraya değil, aşağıdaki gizli alana yazın.'}
            </div>
          </div>

          <div className="row">
            <div className="col-md-6 mb-3">
              <label htmlFor="kategoriId" className="form-label">Kategori</label>
              <select id="kategoriId" className={`form-select ${goster('kategoriId') ? 'is-invalid' : ''}`} value={f.kategoriId} onChange={degistir('kategoriId')} {...aria('kategoriId')}>
                <option value="">Seçiniz…</option>
                {kategoriler.map((k) => <option key={k.id} value={k.id}>{k.ad}</option>)}
              </select>
              {hataNotu('kategoriId')}
            </div>
            <div className="col-md-6 mb-3">
              <label htmlFor="konumId" className="form-label">{bulunan ? 'Bulunduğu yer' : 'Kaybolduğu yer'}</label>
              <select id="konumId" className={`form-select ${goster('konumId') ? 'is-invalid' : ''}`} value={f.konumId} onChange={degistir('konumId')} {...aria('konumId')}>
                <option value="">Seçiniz…</option>
                {konumlar.map((k) => <option key={k.id} value={k.id}>{k.ad}</option>)}
              </select>
              {hataNotu('konumId')}
            </div>
          </div>

          <div className="mb-3">
            <span className="form-label d-block">
              Haritada işaretleyin <span className="text-body-secondary fw-normal">(isteğe bağlı, daha hassas konum)</span>
            </span>
            <p className="form-text mt-0">
              Yukarıdaki konum listesi eşleştirme için kullanılır; buradaki işaret yalnızca ilanı daha net göstermek içindir.
            </p>
            <KonumSeciciHarita
              enlem={f.enlem} boylam={f.boylam}
              onSec={(enlem, boylam) => setF((onceki) => ({ ...onceki, enlem, boylam }))}
              onTemizle={() => setF((onceki) => ({ ...onceki, enlem: null, boylam: null }))}
            />
          </div>

          <div className="mb-3">
            <label htmlFor="olayTarihi" className="form-label">{bulunan ? 'Bulunduğu gün' : 'Kaybolduğu gün'}</label>
            <input id="olayTarihi" type="date" className={alanSinifi('olayTarihi')} value={f.olayTarihi} onChange={degistir('olayTarihi')}
              min={bugunIso(-60)} max={bugunIso()} {...aria('olayTarihi')} />
            {hataNotu('olayTarihi')}
          </div>

          {bulunan && (
            <div className="mb-3 p-3 rounded border border-warning-subtle bg-warning-subtle">
              <label htmlFor="gizliAyrinti" className="form-label fw-semibold">Gizli ayırt edici bilgi (ilanda görünmez)</label>
              <textarea id="gizliAyrinti" rows={2} className={alanSinifi('gizliAyrinti')} value={f.gizliAyrinti} onChange={degistir('gizliAyrinti')} maxLength={500} {...aria('gizliAyrinti')}
                placeholder="ör. Cüzdanın iç cebinde bir sinema bileti var" />
              <div className="form-text">
                Yalnızca gerçek sahibinin bilebileceği bir ayrıntı yazın. Bu bilgiyi yalnızca siz görürsünüz; sahiplik talebindeki tarifle
                karşılaştırıp onay vereceksiniz. Açıklamaya veya fotoğrafa koymayın.
              </div>
              {hataNotu('gizliAyrinti')}
            </div>
          )}

          <div className="mb-3">
            <label htmlFor="fotograflar" className="form-label">
              Fotoğraf {bulunan ? '(zorunlu)' : '(isteğe bağlı)'} — en fazla {MAKS_FOTOGRAF}, her biri en fazla 5 MB
            </label>
            <input id="fotograflar" ref={dosyaRef} type="file" className={alanSinifi('fotograflar')} accept={IZINLI_FOTOGRAF_TURLERI.join(',')}
              multiple onChange={dosyaSec} disabled={dosyalar.length >= MAKS_FOTOGRAF} {...aria('fotograflar')} />
            <div className="form-text">
              Kart numarası, kimlik bilgisi veya yüz görünüyorsa fotoğrafta kapatın. Konum (EXIF) bilgisi sunucuda otomatik silinir.
            </div>
            {dosyaHatasi && <div className="text-danger small mt-1" role="alert">{dosyaHatasi}</div>}
            {hataNotu('fotograflar')}
            {dosyalar.length > 0 && (
              <ul className="list-unstyled d-flex flex-wrap gap-2 mt-2">
                {dosyalar.map((d, i) => (
                  <li key={`${d.name}-${i}`} className="position-relative">
                    <img src={onizlemeler[i]} alt={`Seçilen fotoğraf ${i + 1}: ${d.name}`} className="onizleme" />
                    <button type="button" className="btn btn-sm btn-danger position-absolute top-0 end-0" aria-label={`${d.name} fotoğrafını kaldır`}
                      onClick={() => setDosyalar(dosyalar.filter((_, j) => j !== i))}>×</button>
                  </li>
                ))}
              </ul>
            )}
          </div>

          <button type="submit" className="btn btn-primary btn-lg" disabled={gonderiliyor}>
            {gonderiliyor ? 'Gönderiliyor…' : 'İlanı yayınla'}
          </button>
        </form>
      </div>
    </div>
  );
}

function SahiplikTalebiFormu({ ilan, onTamam }) {
  const [aciklama, setAciklama] = useState('');
  const [kayipId, setKayipId] = useState('');
  const [kayiplarim, setKayiplarim] = useState([]);
  const [hata, setHata] = useState('');
  const [gonderiliyor, setGonderiliyor] = useState(false);

  useEffect(() => {
    esyaApi.benim().then((l) => setKayiplarim(l.filter((i) => i.tur === 'Kayip' && ['Acik', 'EslesmeBulundu'].includes(i.durum)))).catch(() => {});
  }, []);

  async function gonder(e) {
    e.preventDefault();
    setHata('');
    if (aciklama.trim().length < 10) { setHata('Eşyayı en az 10 karakterle tarif edin.'); return; }
    setGonderiliyor(true);
    try {
      const r = await eslesmeApi.talep({
        bulunanEsyaId: ilan.id, kayipEsyaId: kayipId ? Number(kayipId) : null, aciklama: aciklama.trim()
      });
      onTamam(r);
    } catch (h) {
      setHata(hataMetni(h));
    } finally {
      setGonderiliyor(false);
    }
  }

  return (
    <form onSubmit={gonder} className="card card-body border-primary" aria-labelledby="bu-benim-baslik">
      <h2 id="bu-benim-baslik" className="h5">Bu benim</h2>
      <p className="small">
        Eşyayı bulan kişi, ilanda görünmeyen bir ayrıntı kaydetti. Eşyanın yalnızca sahibinin bilebileceği özelliklerini
        (iç cebinde ne var, üzerinde ne yazıyor, hangi çıkartma var vb.) tarif edin. Bulan kişi tarifinizi onaylarsa
        mesajlaşarak buluşur, teslim kodunuzla eşyanızı alırsınız. Bir eşya için en fazla 2 talebiniz reddedilebilir.
      </p>
      <Uyari>{hata}</Uyari>
      <label htmlFor="tarif" className="form-label">Tarifiniz</label>
      <textarea id="tarif" rows={3} className="form-control mb-2" value={aciklama} onChange={(e) => setAciklama(e.target.value)} maxLength={500} required />
      {kayiplarim.length > 0 && (
        <>
          <label htmlFor="kayipId" className="form-label">Kayıp ilanınıza bağlayın (isteğe bağlı)</label>
          <select id="kayipId" className="form-select mb-2" value={kayipId} onChange={(e) => setKayipId(e.target.value)}>
            <option value="">Bağlama</option>
            {kayiplarim.map((k) => <option key={k.id} value={k.id}>{k.baslik} ({gunBicimle(k.olayTarihi)})</option>)}
          </select>
        </>
      )}
      <button type="submit" className="btn btn-primary" disabled={gonderiliyor}>{gonderiliyor ? 'Gönderiliyor…' : 'Sahiplik talebi gönder'}</button>
    </form>
  );
}

// Değerli sayılan kategoriler: bunlarda kampüs güvenliğine bırakma önerilir.
const DEGERLI_KATEGORILER = ['Telefon', 'Cüzdan', 'Öğrenci Kartı', 'Kimlik / Ehliyet', 'Bilgisayar / Tablet', 'Saat / Takı'];

function GuvenligeBirakKarti({ ilan, onGuncel }) {
  const [hata, setHata] = useState('');
  const [mesgul, setMesgul] = useState(false);
  const degerli = DEGERLI_KATEGORILER.includes(ilan.kategoriAd);

  async function birak() {
    setHata(''); setMesgul(true);
    try { onGuncel(await esyaApi.guvenligeBirak(ilan.id)); } catch (h) { setHata(hataMetni(h)); } finally { setMesgul(false); }
  }

  return (
    <section className={`card card-body mb-3 ${degerli ? 'border-warning' : ''}`} aria-labelledby="guvenlik-baslik">
      <h2 id="guvenlik-baslik" className="h6">Kampüs güvenliğine bırakma</h2>
      <p className="small mb-2">
        {degerli && <strong>Değerli bir eşya buldunuz. </strong>}
        Sahibiyle buluşmak yerine eşyayı kampüs güvenlik birimine bırakabilirsiniz. Bıraktıktan sonra buradan işaretleyin;
        sahiplik doğrulanınca sahibi eşyayı öğrenci kartıyla güvenlikten alır ve teslimi kendisi onaylar.
      </p>
      <Uyari>{hata}</Uyari>
      <OnayliDugme className="btn btn-outline-primary align-self-start" disabled={mesgul}
        onayMetni="Eşyayı kampüs güvenliğine bıraktınız mı?" onOnay={birak}>
        Eşyayı kampüs güvenliğine bıraktım
      </OnayliDugme>
    </section>
  );
}

const KAPATMA_NEDENLERI = {
  Kayip: ['Eşyamı kendim buldum', 'Eşyama başka yoldan ulaştım', 'Artık gerekmiyor'],
  Bulunan: ['Eşyayı sahibine site dışında ulaştırdım', 'Eşyayı başka bir yere teslim ettim', 'Yanlışlıkla ilan verdim']
};

/** İlan sahibi: ilanı kapatır (Kayıp/Bulundu ya da Eşleşme Bulundu → Kapatıldı). */
function IlaniKapatFormu({ ilan, onGuncel }) {
  const [acik, setAcik] = useState(false);
  const [neden, setNeden] = useState('');
  const [hata, setHata] = useState('');
  const [mesgul, setMesgul] = useState(false);
  const secenekler = KAPATMA_NEDENLERI[ilan.tur] ?? [];

  async function gonder(e) {
    e.preventDefault();
    setHata(''); setMesgul(true);
    try { onGuncel(await esyaApi.kapat(ilan.id, neden)); setAcik(false); }
    catch (h) { setHata(hataMetni(h)); }
    finally { setMesgul(false); }
  }

  if (!acik) {
    return (
      <div className="mt-4">
        <button type="button" className="btn btn-outline-secondary" onClick={() => setAcik(true)}>İlanı kapat</button>
      </div>
    );
  }
  return (
    <form onSubmit={gonder} className="card card-body mt-4" aria-labelledby="kapat-baslik">
      <h2 id="kapat-baslik" className="h6">İlanı kapat</h2>
      <p className="small">Kapatılan ilan listeden kalkar, yeni ilanlarla eşleşmez ve açık talepler kapatılır. Bu işlem geri alınamaz.</p>
      <Uyari>{hata}</Uyari>
      <fieldset className="mb-2">
        <legend className="form-label fs-6">Neden kapatıyorsunuz?</legend>
        {secenekler.map((s, i) => (
          <div className="form-check" key={s}>
            <input className="form-check-input" type="radio" name="kapatma-nedeni" id={`kn-${i}`} value={s}
              checked={neden === s} onChange={(e) => setNeden(e.target.value)} />
            <label className="form-check-label" htmlFor={`kn-${i}`}>{s}</label>
          </div>
        ))}
      </fieldset>
      <div className="d-flex gap-2">
        <button type="submit" className="btn btn-danger" disabled={mesgul || !neden}>İlanı kapat</button>
        <button type="button" className="btn btn-secondary" onClick={() => setAcik(false)}>Vazgeç</button>
      </div>
    </form>
  );
}

function SikayetFormu({ esyaId }) {
  const [acik, setAcik] = useState(false);
  const [neden, setNeden] = useState('');
  const [sonuc, setSonuc] = useState({ tamam: '', hata: '' });

  async function gonder(e) {
    e.preventDefault();
    try {
      const r = await esyaApi.sikayet(esyaId, neden.trim());
      setSonuc({ tamam: r.mesaj, hata: '' });
      setAcik(false);
    } catch (h) {
      setSonuc({ tamam: '', hata: hataMetni(h) });
    }
  }

  return (
    <div className="mt-4">
      <Uyari tur="success">{sonuc.tamam}</Uyari>
      <Uyari>{sonuc.hata}</Uyari>
      {!acik && !sonuc.tamam && (
        <button type="button" className="btn btn-link link-danger p-0" onClick={() => setAcik(true)} aria-expanded={acik}>Uygunsuz ilan bildir</button>
      )}
      {acik && (
        <form onSubmit={gonder} className="card card-body" aria-label="Uygunsuz ilan bildirimi">
          <label htmlFor="sikayet-neden" className="form-label">Neden uygunsuz?</label>
          <textarea id="sikayet-neden" className="form-control mb-2" rows={2} minLength={5} maxLength={300} required value={neden} onChange={(e) => setNeden(e.target.value)} />
          <div className="d-flex gap-2">
            <button type="submit" className="btn btn-danger" disabled={neden.trim().length < 5}>Bildir</button>
            <button type="button" className="btn btn-secondary" onClick={() => setAcik(false)}>Vazgeç</button>
          </div>
        </form>
      )}
    </div>
  );
}

export function IlanDetaySayfasi() {
  const { id } = useParams();
  const git = useNavigate();
  const [ilan, setIlan] = useState(null);
  const [hata, setHata] = useState('');
  const [gizli, setGizli] = useState(null);
  const [eslesmeler, setEslesmeler] = useState(null);
  const [buyukFotoSira, setBuyukFotoSira] = useState(null);

  useEffect(() => {
    setIlan(null); setHata(''); setGizli(null); setEslesmeler(null); setBuyukFotoSira(null);
    esyaApi.detay(id).then(setIlan).catch((h) => setHata(hataMetni(h)));
  }, [id]);

  useEffect(() => {
    if (ilan?.benimIlanim) esyaApi.eslesmeler(ilan.id).then(setEslesmeler).catch(() => setEslesmeler([]));
  }, [ilan]);

  if (hata) return <><SayfaBasligi>İlan</SayfaBasligi><Uyari>{hata}</Uyari><Link to="/">İlanlara dön</Link></>;
  if (!ilan) return <Yukleniyor />;

  const gizliGoster = () => esyaApi.gizliAyrinti(ilan.id).then(setGizli).catch((h) => setHata(hataMetni(h)));

  return (
    <>
      <nav aria-label="Konum" className="small mb-2"><Link to="/">İlanlar</Link> / {ilan.baslik}</nav>
      <SayfaBasligi>{ilan.baslik}</SayfaBasligi>
      {ilan.yayindanKaldirildi && (
        <Uyari tur="warning">Bu ilan yönetici tarafından yayından kaldırıldı.{ilan.kaldirmaNedeni && ` Neden: ${ilan.kaldirmaNedeni}`}</Uyari>
      )}
      <div className="row g-4">
        <div className="col-12 col-lg-6">
          {ilan.fotografIdleri.length === 0 ? (
            <KorumaliResim alt="" className="detay-foto" />
          ) : (
            <div className="d-grid gap-2">
              {ilan.fotografIdleri.map((f, i) => (
                <button key={f} type="button" className="btn p-0 border-0 w-100 text-start" onClick={() => setBuyukFotoSira(i)}
                  aria-label={`Fotoğraf ${i + 1} / ${ilan.fotografIdleri.length}: büyütmek için tıklayın`}>
                  <KorumaliResim esyaId={ilan.id} fotografId={f} className="detay-foto"
                    alt={`${ilan.baslik} – fotoğraf ${i + 1} / ${ilan.fotografIdleri.length}`} />
                </button>
              ))}
            </div>
          )}
          {buyukFotoSira != null && (
            <BuyukGorselKatmani baslik={`${ilan.baslik} – fotoğraf ${buyukFotoSira + 1}`} onKapat={() => setBuyukFotoSira(null)}>
              <KorumaliResim esyaId={ilan.id} fotografId={ilan.fotografIdleri[buyukFotoSira]}
                alt={`${ilan.baslik} – büyütülmüş fotoğraf ${buyukFotoSira + 1} / ${ilan.fotografIdleri.length}`}
                style={{ maxWidth: '95vw', maxHeight: '90vh', objectFit: 'contain' }} />
            </BuyukGorselKatmani>
          )}
        </div>
        <div className="col-12 col-lg-6">
          <div className="d-flex flex-wrap gap-1 mb-3">
            <TurRozeti tur={ilan.tur} />
            <IlanDurumRozeti tur={ilan.tur} durum={ilan.durum} />
          </div>
          <dl className="row mb-3">
            <dt className="col-5 col-sm-4">Kategori</dt><dd className="col-7 col-sm-8">{ilan.kategoriAd}</dd>
            <dt className="col-5 col-sm-4">Konum</dt><dd className="col-7 col-sm-8">{ilan.konumAd}</dd>
            {ilan.renk && <><dt className="col-5 col-sm-4">Renk</dt><dd className="col-7 col-sm-8">{ilan.renk}</dd></>}
            {ilan.marka && <><dt className="col-5 col-sm-4">Marka / model</dt><dd className="col-7 col-sm-8">{ilan.marka}</dd></>}
            <dt className="col-5 col-sm-4">{ilan.tur === 'Kayip' ? 'Kaybolduğu gün' : 'Bulunduğu gün'}</dt>
            <dd className="col-7 col-sm-8">{gunBicimle(ilan.olayTarihi)}</dd>
            <dt className="col-5 col-sm-4">İlan tarihi</dt><dd className="col-7 col-sm-8">{zamanBicimle(ilan.olusturmaTarihi)}</dd>
            <dt className="col-5 col-sm-4">Yayında kalma</dt><dd className="col-7 col-sm-8">{zamanBicimle(ilan.sonGecerlilikTarihi)} tarihine kadar</dd>
          </dl>
          <h2 className="h6">Açıklama</h2>
          <p style={{ whiteSpace: 'pre-wrap' }}>{ilan.aciklama}</p>

          {ilan.enlem != null && ilan.boylam != null && (
            <div className="mb-3">
              <h2 className="h6">Haritadaki konum</h2>
              <KonumGosteriHarita enlem={ilan.enlem} boylam={ilan.boylam} />
            </div>
          )}

          {ilan.benimIlanim && ilan.tur === 'Bulunan' && (
            <div className="card card-body bg-warning-subtle mb-3">
              <h2 className="h6">Gizli ayırt edici bilgi (yalnızca siz görürsünüz)</h2>
              {gizli ? <p className="mb-0">{gizli.gizliAyrinti}</p> : (
                <button type="button" className="btn btn-sm btn-outline-dark align-self-start" onClick={gizliGoster}>Göster</button>
              )}
            </div>
          )}

          {ilan.guvenligeBirakildi && (
            <Uyari tur="warning">
              Bu eşya {zamanBicimle(ilan.guvenligeBirakmaTarihi)} tarihinde <strong>kampüs güvenlik birimine bırakıldı</strong>.
              Sahiplik doğrulandıktan sonra sahibi öğrenci kartıyla güvenlik biriminden alabilir.
            </Uyari>
          )}
          {ilan.guvenligeBirakabilir && <GuvenligeBirakKarti ilan={ilan} onGuncel={setIlan} />}
          {ilan.durum === 'Kapatildi' && (
            <Uyari tur="secondary">Bu ilan sahibi tarafından kapatıldı.{ilan.kapatmaNedeni && ` Neden: ${ilan.kapatmaNedeni}`}</Uyari>
          )}

          {ilan.benimIlanim && (
            <section aria-labelledby="eslesme-baslik" className="mb-3">
              <h2 id="eslesme-baslik" className="h6">{ilan.tur === 'Bulunan' ? 'Sahiplik talepleri' : 'Eşleşmeler'}</h2>
              {!eslesmeler ? <Yukleniyor /> : eslesmeler.length === 0 ? (
                <p className="small text-body-secondary">Henüz yok. Eşleşme olduğunda bildirim ve e-posta alırsınız.</p>
              ) : (
                <ul className="list-group">
                  {eslesmeler.map((e) => (
                    <li key={e.id} className="list-group-item d-flex justify-content-between align-items-center gap-2">
                      <Link to={`/eslesmeler/${e.id}`}>{e.bulunanEsya.baslik}</Link>
                      <EslesmeDurumRozeti durum={e.durum} />
                    </li>
                  ))}
                </ul>
              )}
            </section>
          )}

          {ilan.aktifTalebimId && !ilan.talepEdebilir && (
            <Uyari tur="info">
              Bu eşya için açık bir talebiniz var. <Link to={`/eslesmeler/${ilan.aktifTalebimId}`}>Talebi görüntüle</Link>
            </Uyari>
          )}
          {ilan.talepEdebilir && (
            <SahiplikTalebiFormu ilan={ilan} onTamam={(e) => git(`/eslesmeler/${e.id}`)} />
          )}
          {!ilan.benimIlanim && !ilan.yayindanKaldirildi && <SikayetFormu esyaId={ilan.id} />}
          {ilan.kapatabilir && <IlaniKapatFormu ilan={ilan} onGuncel={(i) => { setIlan(i); setEslesmeler(null); }} />}
        </div>
      </div>
    </>
  );
}

export function IlanlarimSayfasi() {
  const [liste, setListe] = useState(null);
  const [hata, setHata] = useState('');
  useEffect(() => { esyaApi.benim().then(setListe).catch((h) => setHata(hataMetni(h))); }, []);

  return (
    <>
      <SayfaBasligi alt="Sahibi çıkmayan ilanlar 60 gün sonra otomatik kapanır.">İlanlarım</SayfaBasligi>
      <Uyari>{hata}</Uyari>
      {!liste && !hata && <Yukleniyor />}
      {liste?.length === 0 && <p>Henüz ilanınız yok. <Link to="/ilan-ver">İlan ver</Link></p>}
      {liste?.length > 0 && (
        <ul className="row row-cols-1 row-cols-sm-2 row-cols-lg-3 g-3 list-unstyled">
          {liste.map((i) => <li key={i.id} className="col"><IlanKarti ilan={i} /></li>)}
        </ul>
      )}
    </>
  );
}

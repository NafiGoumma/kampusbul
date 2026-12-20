import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { yoneticiApi } from '../api/hizmetler';
import Grafik from '../bilesenler/Grafik';
import { IlanDurumRozeti, KorumaliResim, OnayliDugme, SayfaBasligi, TurRozeti, Uyari, Yukleniyor } from '../bilesenler/Ortak';
import { hataMetni, zamanBicimle } from '../yardimcilar/bicim';

const AYLAR = ['Oca', 'Şub', 'Mar', 'Nis', 'May', 'Haz', 'Tem', 'Ağu', 'Eyl', 'Eki', 'Kas', 'Ara'];
const ayEtiketi = (ay) => { const [y, a] = ay.split('-'); return `${AYLAR[Number(a) - 1]} ${y}`; };

/** Ortalama teslim süresi: 1 günün altında saat olarak gösterilir. */
export function sureMetni(gun) {
  if (gun == null) return '—';
  if (gun < 1 / 24) return '1 saatten az';
  if (gun < 1) return `${Math.round(gun * 24)} saat`;
  return `${gun.toLocaleString('tr-TR', { maximumFractionDigits: 1 })} gün`;
}

function Kpi({ etiket, deger, alt, hedef }) {
  return (
    <div className="card card-body h-100">
      <div className="small text-body-secondary">{etiket}</div>
      <div className="kpi-deger">{deger}</div>
      {alt && <div className="small">{alt}</div>}
      {hedef && <div className="small text-body-secondary">Hedef: {hedef}</div>}
    </div>
  );
}

function Istatistikler() {
  const [ist, setIst] = useState(null);
  const [hata, setHata] = useState('');
  useEffect(() => { yoneticiApi.istatistikler().then(setIst).catch((h) => setHata(hataMetni(h))); }, []);

  const grafikVerisi = useMemo(() => {
    if (!ist) return null;
    return {
      durum: { etiketler: ist.durumDagilimi.map((d) => d.etiket), seriler: [{ ad: 'İlan', degerler: ist.durumDagilimi.map((d) => d.deger) }] },
      kategori: { etiketler: ist.kategoriDagilimi.map((d) => d.etiket), seriler: [{ ad: 'İlan', degerler: ist.kategoriDagilimi.map((d) => d.deger) }] },
      konum: { etiketler: ist.konumDagilimi.map((d) => d.etiket), seriler: [{ ad: 'İlan', degerler: ist.konumDagilimi.map((d) => d.deger) }] },
      aylik: {
        etiketler: ist.aylikIlanlar.map((a) => ayEtiketi(a.ay)),
        seriler: [
          { ad: 'Kayıp', degerler: ist.aylikIlanlar.map((a) => a.kayip) },
          { ad: 'Bulunan', degerler: ist.aylikIlanlar.map((a) => a.bulunan) },
          { ad: 'Teslim edilen', degerler: ist.aylikIlanlar.map((a) => a.teslimEdilen) }
        ]
      }
    };
  }, [ist]);

  if (hata) return <Uyari>{hata}</Uyari>;
  if (!ist) return <Yukleniyor />;

  const sure = sureMetni(ist.ortalamaTeslimSuresiGun);
  return (
    <>
      <h2 className="visually-hidden">Etki ölçütleri</h2>
      <div className="row row-cols-2 row-cols-lg-4 g-3 mb-4">
        <div className="col"><Kpi etiket="Sahibine ulaşma oranı" deger={`%${ist.teslimOraniYuzde.toLocaleString('tr-TR')}`} alt={`${ist.teslimEdilenEsya} / ${ist.bulunanIlan} bulunan eşya`} hedef="%50+" /></div>
        <div className="col"><Kpi etiket="Ortalama teslim süresi" deger={sure} alt="Kayıt → teslim" hedef="3 günden az" /></div>
        <div className="col"><Kpi etiket="Kayıtlı öğrenci" deger={ist.kayitliKullanici} alt="E-postası doğrulanmış" hedef="100+" /></div>
        <div className="col"><Kpi etiket="Toplam ilan" deger={ist.toplamIlan} alt={`${ist.kayipIlan} kayıp · ${ist.bulunanIlan} bulunan`} hedef="40+" /></div>
      </div>
      {ist.incelemeBekleyenIlan > 0 && <Uyari tur="warning">İnceleme bekleyen {ist.incelemeBekleyenIlan} ilan var.</Uyari>}
      <div className="row g-3">
        <div className="col-12"><Grafik tip="line" baslik="Aylık ilanlar" aciklama="Kayıp ve bulunan ilan sayısı ile o ay açılıp teslim edilen bulunan eşyalar." {...grafikVerisi.aylik} /></div>
        <div className="col-12 col-lg-6"><Grafik tip="bar" baslik="Durumlara göre ilanlar" {...grafikVerisi.durum} /></div>
        <div className="col-12 col-lg-6"><Grafik tip="bar" baslik="Kategorilere göre ilanlar" {...grafikVerisi.kategori} /></div>
        <div className="col-12"><Grafik tip="bar" baslik="Konumlara göre ilanlar" {...grafikVerisi.konum} /></div>
      </div>
    </>
  );
}

function DenetimKarti({ d, onDegisti, onAskiyaAl }) {
  const [neden, setNeden] = useState('');
  const [hata, setHata] = useState('');
  const [mesgul, setMesgul] = useState(false);
  const e = d.esya;

  async function islem(fn) {
    setHata(''); setMesgul(true);
    try { await fn(); onDegisti(); } catch (h) { setHata(hataMetni(h)); } finally { setMesgul(false); }
  }

  return (
    <li className="card mb-3">
      <div className="row g-0">
        <div className="col-4 col-md-2">
          <KorumaliResim esyaId={e.id} fotografId={e.kapakFotografId} alt={`${e.baslik} fotoğrafı`} className="kart-foto h-100" />
        </div>
        <div className="col-8 col-md-10">
          <div className="card-body">
            <div className="d-flex flex-wrap gap-1 mb-1">
              <TurRozeti tur={e.tur} />
              <IlanDurumRozeti tur={e.tur} durum={e.durum} />
              {d.incelemeBekliyor && <span className="badge text-bg-warning">İnceleme bekliyor</span>}
              {d.yayindanKaldirildi && <span className="badge text-bg-dark">Yayından kaldırıldı</span>}
              <span className="badge text-bg-light border">{d.sikayetSayisi} şikâyet</span>
            </div>
            <h3 className="h6 mb-1"><Link to={`/ilanlar/${e.id}`}>{e.baslik}</Link></h3>
            <p className="small mb-1" style={{ whiteSpace: 'pre-wrap' }}>{d.aciklama}</p>
            {(d.renk || d.marka) && <p className="small mb-1">{[d.renk && `Renk: ${d.renk}`, d.marka && `Marka / model: ${d.marka}`].filter(Boolean).join(' · ')}</p>}
            <p className="small text-body-secondary mb-2">
              İlan sahibi öğrenci no: {d.ilanSahibiOgrenciNo} · {zamanBicimle(e.olusturmaTarihi)}
              {' · '}<button type="button" className="btn btn-link btn-sm p-0 align-baseline link-danger" onClick={() => onAskiyaAl(d.ilanSahibiOgrenciNo)}>Hesabı askıya al…</button>
            </p>
            {d.sikayetler.length > 0 && (
              <details className="mb-2">
                <summary className="small">Şikâyetler ({d.sikayetler.length})</summary>
                <ul className="small mb-0">{d.sikayetler.map((s, i) => <li key={i}>{s.neden} <span className="text-body-secondary">({zamanBicimle(s.tarih)})</span></li>)}</ul>
              </details>
            )}
            {d.kaldirmaNedeni && <p className="small mb-2">Kaldırma nedeni: {d.kaldirmaNedeni}</p>}
            <Uyari>{hata}</Uyari>
            {!d.yayindanKaldirildi ? (
              <div className="d-flex flex-wrap gap-2 align-items-center">
                {d.incelemeBekliyor && (
                  <button type="button" className="btn btn-sm btn-outline-success" disabled={mesgul} onClick={() => islem(() => yoneticiApi.uygun(e.id))}>Uygun</button>
                )}
                <label htmlFor={`neden-${e.id}`} className="visually-hidden">Kaldırma nedeni</label>
                <input id={`neden-${e.id}`} className="form-control form-control-sm" style={{ maxWidth: 280 }} placeholder="Kaldırma nedeni (zorunlu)" maxLength={300}
                  value={neden} onChange={(ev) => setNeden(ev.target.value)} />
                <button type="button" className="btn btn-sm btn-danger" disabled={mesgul || neden.trim().length < 5}
                  onClick={() => islem(() => yoneticiApi.kaldir(e.id, neden.trim()))}>Yayından kaldır</button>
              </div>
            ) : (
              <button type="button" className="btn btn-sm btn-outline-primary" disabled={mesgul} onClick={() => islem(() => yoneticiApi.yayinla(e.id))}>Yeniden yayınla</button>
            )}
          </div>
        </div>
      </div>
    </li>
  );
}

function IlanDenetimi({ onAskiyaAl }) {
  const [yalnizBekleyen, setYalnizBekleyen] = useState(true);
  const [liste, setListe] = useState(null);
  const [hata, setHata] = useState('');

  const yukle = useCallback(() => {
    setHata('');
    return yoneticiApi.ilanlar(yalnizBekleyen).then(setListe).catch((h) => setHata(hataMetni(h)));
  }, [yalnizBekleyen]);
  useEffect(() => { setListe(null); yukle(); }, [yukle]);

  return (
    <>
      <h2 className="visually-hidden">İlan denetimi</h2>
      <div className="form-check form-switch mb-3">
        <input id="yalnizBekleyen" type="checkbox" role="switch" className="form-check-input" checked={yalnizBekleyen} onChange={(e) => setYalnizBekleyen(e.target.checked)} />
        <label htmlFor="yalnizBekleyen" className="form-check-label">Yalnızca inceleme bekleyenler</label>
      </div>
      <Uyari>{hata}</Uyari>
      {!liste && !hata && <Yukleniyor />}
      {liste?.length === 0 && <p>{yalnizBekleyen ? 'İnceleme bekleyen ilan yok.' : 'Şikâyet edilmiş ya da kaldırılmış ilan yok.'}</p>}
      {liste?.length > 0 && <ul className="list-unstyled">{liste.map((d) => <DenetimKarti key={d.esya.id} d={d} onDegisti={yukle} onAskiyaAl={onAskiyaAl} />)}</ul>}
    </>
  );
}

function KullaniciBildirimleri({ onAskiyaAl }) {
  const [yalnizYeni, setYalnizYeni] = useState(true);
  const [liste, setListe] = useState(null);
  const [hata, setHata] = useState('');

  const yukle = useCallback(() => {
    setHata('');
    return yoneticiApi.kullaniciBildirimleri(yalnizYeni).then(setListe).catch((h) => setHata(hataMetni(h)));
  }, [yalnizYeni]);
  useEffect(() => { setListe(null); yukle(); }, [yukle]);

  async function islem(fn) {
    setHata('');
    try { await fn(); await yukle(); } catch (h) { setHata(hataMetni(h)); }
  }

  return (
    <>
      <h2 className="visually-hidden">Kullanıcı bildirimleri</h2>
      <p className="small text-body-secondary">Eşleşmelerde öğrencilerin birbirini bildirmesi (buluşma güvenliği, rahatsız edici davranış, şüpheli talep).</p>
      <div className="form-check form-switch mb-3">
        <input id="yalnizYeni" type="checkbox" role="switch" className="form-check-input" checked={yalnizYeni} onChange={(e) => setYalnizYeni(e.target.checked)} />
        <label htmlFor="yalnizYeni" className="form-check-label">Yalnızca incelenmemişler</label>
      </div>
      <Uyari>{hata}</Uyari>
      {!liste && !hata && <Yukleniyor />}
      {liste?.length === 0 && <p>{yalnizYeni ? 'İncelenmemiş bildirim yok.' : 'Hiç kullanıcı bildirimi yok.'}</p>}
      {liste?.length > 0 && (
        <ul className="list-unstyled">
          {liste.map((b) => (
            <li key={b.bildirimId} className="card card-body mb-3">
              <div className="d-flex flex-wrap gap-1 mb-1">
                {!b.incelendi && <span className="badge text-bg-warning">İncelenmedi</span>}
                <span className="badge text-bg-light border">Eşleşme: {b.eslesmeDurumEtiketi}</span>
              </div>
              <h3 className="h6 mb-1">{b.esyaBaslik}</h3>
              <p className="small mb-1">{b.neden}</p>
              <p className="small text-body-secondary mb-2">
                Bildiren öğrenci no: {b.bildirenOgrenciNo} · Bildirilen öğrenci no: {b.bildirilenOgrenciNo} · {zamanBicimle(b.tarih)}
              </p>
              <div className="d-flex flex-wrap gap-2">
                {['TalepEdildi', 'Onaylandi', 'Onerildi'].includes(b.eslesmeDurumu) && (
                  <OnayliDugme className="btn btn-sm btn-outline-danger" onayMetni="Eşleşme kapatılsın mı?"
                    onOnay={() => islem(() => yoneticiApi.eslesmeyiKapat(b.eslesmeId))}>Eşleşmeyi kapat</OnayliDugme>
                )}
                {!b.incelendi && (
                  <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => islem(() => yoneticiApi.bildirimIncelendi(b.bildirimId))}>
                    İncelendi
                  </button>
                )}
                <button type="button" className="btn btn-sm btn-outline-danger" onClick={() => onAskiyaAl(b.bildirilenOgrenciNo)}>
                  Bildirilen hesabı askıya al…
                </button>
              </div>
            </li>
          ))}
        </ul>
      )}
    </>
  );
}

/** Öğrenci numarası ezbere bilinmediğinde ad/soyat/numarayla hesap aramak için. */
function KullaniciArama({ onSec }) {
  const [q, setQ] = useState('');
  const [sonuclar, setSonuclar] = useState(null);
  const [hata, setHata] = useState('');
  const [araniyor, setAraniyor] = useState(false);

  useEffect(() => {
    let iptal = false;
    setAraniyor(true);
    const zamanlayici = setTimeout(() => {
      yoneticiApi.kullanicilariAra(q.trim())
        .then((r) => { if (!iptal) { setSonuclar(r); setHata(''); } })
        .catch((h) => { if (!iptal) setHata(hataMetni(h)); })
        .finally(() => { if (!iptal) setAraniyor(false); });
    }, 300);
    return () => { iptal = true; clearTimeout(zamanlayici); };
  }, [q]);

  return (
    <div className="mb-4">
      <label htmlFor="kullanici-ara" className="form-label small">Hesap ara (ad, soyad ya da öğrenci numarası)</label>
      <input id="kullanici-ara" type="search" className="form-control mb-2" value={q} onChange={(e) => setQ(e.target.value)}
        placeholder="ör. Ayşe ya da 990000001" style={{ maxWidth: 420 }} />
      <Uyari>{hata}</Uyari>
      {araniyor && <p className="small text-body-secondary" role="status">Aranıyor…</p>}
      {!araniyor && sonuclar?.length === 0 && <p className="small text-body-secondary">Sonuç yok.</p>}
      {!araniyor && sonuclar?.length > 0 && (
        <div className="table-responsive">
          <table className="table table-sm align-middle bg-white">
            <thead><tr><th scope="col">Öğrenci no</th><th scope="col">Ad soyad</th><th scope="col">Durum</th><th scope="col"><span className="visually-hidden">İşlem</span></th></tr></thead>
            <tbody>
              {sonuclar.map((k) => (
                <tr key={k.ogrenciNo}>
                  <td>{k.ogrenciNo}</td>
                  <td>{k.adSoyad}</td>
                  <td>
                    {k.yoneticiMi && <span className="badge text-bg-dark">Yönetici</span>}
                    {k.askidaMi && <span className="badge text-bg-warning">Askıda</span>}
                    {!k.yoneticiMi && !k.askidaMi && <span className="text-body-secondary small">Etkin</span>}
                  </td>
                  <td className="text-end">
                    {!k.yoneticiMi && !k.askidaMi && (
                      <button type="button" className="btn btn-sm btn-outline-danger" onClick={() => onSec(k.ogrenciNo)}>Askıya al…</button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}

/** Hesap askıya alma: askıdaki kişi giriş yapamaz, açık oturumu da düşer. */
function Hesaplar({ dolgu }) {
  const [no, setNo] = useState(dolgu ?? '');
  const [neden, setNeden] = useState('');
  const [liste, setListe] = useState(null);
  const [durum, setDurum] = useState({ tamam: '', hata: '' });
  const [mesgul, setMesgul] = useState(false);

  const kullaniciSec = (ogrenciNo) => {
    setNo(ogrenciNo);
    document.getElementById('aski-neden')?.focus();
  };

  const yukle = useCallback(() => yoneticiApi.askidakiler().then(setListe).catch((h) => setDurum({ tamam: '', hata: hataMetni(h) })), []);
  useEffect(() => { yukle(); }, [yukle]);
  useEffect(() => { if (dolgu) setNo(dolgu); }, [dolgu]);

  async function islem(fn, mesaj) {
    setMesgul(true); setDurum({ tamam: '', hata: '' });
    try { await fn(); setDurum({ tamam: mesaj, hata: '' }); await yukle(); return true; }
    catch (h) { setDurum({ tamam: '', hata: hataMetni(h) }); return false; }
    finally { setMesgul(false); }
  }

  async function askiyaAl(e) {
    e.preventDefault();
    if (await islem(() => yoneticiApi.askiyaAl(no.trim(), neden.trim()), `${no.trim()} numaralı hesap askıya alındı.`)) {
      setNo(''); setNeden('');
    }
  }

  return (
    <>
      <h2 className="visually-hidden">Hesaplar</h2>
      <Uyari tur="success">{durum.tamam}</Uyari>
      <Uyari>{durum.hata}</Uyari>
      <KullaniciArama onSec={kullaniciSec} />
      <form onSubmit={askiyaAl} className="card card-body mb-4" aria-labelledby="aski-baslik">
        <h3 id="aski-baslik" className="h6">Hesabı askıya al</h3>
        <p className="small text-body-secondary">
          Askıdaki kişi giriş yapamaz ve açık oturumu kapanır; ilanları ve eşleşmeleri olduğu gibi kalır (gerekirse ilan denetiminden kaldırın).
          Kişiye site içi bildirim ve e-posta gider. Yönetici hesapları askıya alınamaz.
        </p>
        <div className="row g-2">
          <div className="col-12 col-md-3">
            <label htmlFor="aski-no" className="form-label small">Öğrenci no</label>
            <input id="aski-no" className="form-control" inputMode="numeric" value={no} onChange={(e) => setNo(e.target.value)} maxLength={20} />
          </div>
          <div className="col-12 col-md-6">
            <label htmlFor="aski-neden" className="form-label small">Neden (kişiye iletilir)</label>
            <input id="aski-neden" className="form-control" value={neden} onChange={(e) => setNeden(e.target.value)} maxLength={300} />
          </div>
          <div className="col-12 col-md-3 d-flex align-items-end">
            <button type="submit" className="btn btn-danger w-100" disabled={mesgul || !no.trim() || neden.trim().length < 5}>Askıya al</button>
          </div>
        </div>
      </form>

      <h3 className="h6">Askıdaki hesaplar</h3>
      {!liste && <Yukleniyor />}
      {liste?.length === 0 && <p className="small">Askıda hesap yok.</p>}
      {liste?.length > 0 && (
        <div className="table-responsive">
          <table className="table table-sm align-middle bg-white">
            <thead><tr><th scope="col">Öğrenci no</th><th scope="col">Ad soyad</th><th scope="col">Tarih</th><th scope="col">Neden</th><th scope="col"><span className="visually-hidden">İşlem</span></th></tr></thead>
            <tbody>
              {liste.map((h) => (
                <tr key={h.ogrenciNo}>
                  <td>{h.ogrenciNo}</td>
                  <td>{h.adSoyad}</td>
                  <td className="text-nowrap">{zamanBicimle(h.askiyaAlmaTarihi)}</td>
                  <td>{h.neden}</td>
                  <td className="text-end">
                    <button type="button" className="btn btn-sm btn-outline-primary" disabled={mesgul}
                      onClick={() => islem(() => yoneticiApi.askidanCikar(h.ogrenciNo), `${h.ogrenciNo} numaralı hesap yeniden etkin.`)}>
                      Askıdan çıkar
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  );
}

export default function YoneticiSayfasi() {
  const [sekme, setSekme] = useState('istatistik');
  const [askiDolgu, setAskiDolgu] = useState('');
  const [bekleyenSayisi, setBekleyenSayisi] = useState(null);
  const askiyaAlmayaGit = (no) => { setAskiDolgu(no); setSekme('hesaplar'); };

  useEffect(() => {
    yoneticiApi.istatistikler().then((ist) => setBekleyenSayisi(ist.incelemeBekleyenIlan)).catch(() => {});
  }, [sekme]); // ilan onaylandıkça/kaldırılınca sayı sekmeler arasında güncel kalsın.

  const sekmeler = [
    ['istatistik', 'İstatistikler', null],
    ['denetim', 'İlan denetimi', bekleyenSayisi],
    ['kullanici', 'Kullanıcı bildirimleri', null],
    ['hesaplar', 'Hesaplar', null]
  ];

  return (
    <>
      <SayfaBasligi alt="Etki ölçütleri ve uygunsuz ilan incelemesi.">Yönetici paneli</SayfaBasligi>
      <p className="small"><Link to="/yonetici/afis">QR kodlu duyuru afişini yazdır</Link></p>
      <div className="nav nav-tabs mb-3" role="tablist">
        {sekmeler.map(([k, ad, sayi]) => (
          <button key={k} id={`sekme-${k}`} type="button" role="tab" className={`nav-link ${sekme === k ? 'active' : ''}`}
            aria-selected={sekme === k} aria-controls={`panel-${k}`} onClick={() => setSekme(k)}>
            {ad}
            {!!sayi && <span className="badge rounded-pill text-bg-warning ms-1">{sayi}</span>}
          </button>
        ))}
      </div>
      <div id={`panel-${sekme}`} role="tabpanel" aria-labelledby={`sekme-${sekme}`}>
        {sekme === 'istatistik' && <Istatistikler />}
        {sekme === 'denetim' && <IlanDenetimi onAskiyaAl={askiyaAlmayaGit} />}
        {sekme === 'kullanici' && <KullaniciBildirimleri onAskiyaAl={askiyaAlmayaGit} />}
        {sekme === 'hesaplar' && <Hesaplar dolgu={askiDolgu} />}
      </div>
    </>
  );
}

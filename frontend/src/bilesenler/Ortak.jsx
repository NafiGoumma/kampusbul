import { useEffect, useRef, useState } from 'react';
import { Link, Navigate, useLocation } from 'react-router-dom';
import { esyaApi } from '../api/hizmetler';
import { useOturum } from '../baglam/OturumBaglami';
import { Ikon } from './Ikon';
import { durumRenk, ESLESME_DURUM_ETIKET, ilanDurumEtiketi } from '../yardimcilar/bicim';

/**
 * Sayfa başlığı: belge başlığını günceller ve sayfa değişiminde odağı h1'e taşır
 * (ekran okuyucu kullanıcıları yeni sayfaya geçildiğini duyar – WCAG 2.4.3).
 */
export function SayfaBasligi({ children, alt }) {
  const ref = useRef(null);
  const { key, state } = useLocation();
  useEffect(() => {
    document.title = `${typeof children === 'string' ? children : 'KampüsBul'} · KampüsBul`;
  }, [children]);
  useEffect(() => {
    // İlk yüklemede (ya da ilk yüklemedeki otomatik yönlendirmede) odağı taşıma:
    // ilk Tab "Ana içeriğe geç" bağlantısına gitsin.
    if (key !== 'default' && state?.odakla !== false) ref.current?.focus();
  }, [key, state]);
  return (
    <header className="mb-3">
      <h1 ref={ref} tabIndex={-1} className="h3 mb-1 sayfa-basligi">{children}</h1>
      {alt && <p className="text-body-secondary mb-0">{alt}</p>}
    </header>
  );
}

/** Hata/başarı iletileri ekran okuyuculara duyurulur. */
export function Uyari({ tur = 'danger', children, className = '' }) {
  if (!children) return null;
  return (
    <div className={`alert alert-${tur} ${className}`} role={tur === 'danger' ? 'alert' : 'status'}>
      {children}
    </div>
  );
}

export function Yukleniyor({ metin = 'Yükleniyor…' }) {
  return (
    <div className="d-flex align-items-center gap-2 my-4" role="status" aria-live="polite">
      <span className="spinner-border spinner-border-sm" aria-hidden="true" />
      <span>{metin}</span>
    </div>
  );
}

export function IlanDurumRozeti({ tur, durum }) {
  return <span className={`badge ${durumRenk(durum)}`}>{ilanDurumEtiketi(tur, durum)}</span>;
}

export function EslesmeDurumRozeti({ durum }) {
  return <span className={`badge ${durumRenk(durum)}`}>{ESLESME_DURUM_ETIKET[durum] ?? durum}</span>;
}

export function TurRozeti({ tur }) {
  return (
    <span className={`badge ${tur === 'Kayip' ? 'tur-kayip' : 'tur-bulunan'}`}>
      {tur === 'Kayip' ? 'Kayıp ilanı' : 'Bulunan eşya'}
    </span>
  );
}

/**
 * Fotoğraflar yetkili uç noktadan (JWT ile) blob olarak alınır; <img src> doğrudan API'ye gitmez.
 */
export function KorumaliResim({ esyaId, fotografId, alt, className = '', ...rest }) {
  const [url, setUrl] = useState(null);
  const [hata, setHata] = useState(false);

  useEffect(() => {
    if (!fotografId) return undefined;
    let iptal = false;
    let nesneUrl = null;
    esyaApi.fotograf(esyaId, fotografId)
      .then((blob) => {
        if (iptal) return;
        nesneUrl = URL.createObjectURL(blob);
        setUrl(nesneUrl);
      })
      .catch(() => !iptal && setHata(true));
    return () => {
      iptal = true;
      if (nesneUrl) URL.revokeObjectURL(nesneUrl);
    };
  }, [esyaId, fotografId]);

  if (!fotografId || hata) {
    return (
      <div className={`foto-yer-tutucu ${className}`} role="img" aria-label={hata ? 'Fotoğraf yüklenemedi' : 'Fotoğraf yok'}>
        <Ikon ad="kamera" boyut={30} />
      </div>
    );
  }
  if (!url) return <div className={`foto-yer-tutucu ${className}`} aria-busy="true" aria-label="Fotoğraf yükleniyor" role="img" />;
  return <img src={url} alt={alt} className={className} loading="lazy" {...rest} />;
}

/** Oturum gerektiren sayfalar; yonetici=true ise rol de denetlenir (asıl denetim sunucudadır). */
export function KorumaliRota({ children, yonetici = false }) {
  const { girisYapti, yonetici: yoneticiMi } = useOturum();
  const konum = useLocation();
  if (!girisYapti) {
    return <Navigate to="/giris" replace state={{ geri: konum.pathname + konum.search, odakla: konum.key !== 'default' }} />;
  }
  if (yonetici && !yoneticiMi) return <Navigate to="/" replace />;
  return children;
}

const SUREC_ADIMLARI = [
  { no: 1, baslik: 'Bildir', aciklama: 'Kaybettiğini ya da bulduğunu ilan ver.' },
  { no: 2, baslik: 'Eşleşme', aciklama: 'Sistem otomatik eşleştirir, sana bildirim ve e-posta gider.' },
  { no: 3, baslik: '"Bu benim"', aciklama: 'Eşyayı tarif et; bulan kişi gizli ayrıntıyla karşılaştırıp onaylar.' },
  { no: 4, baslik: 'Teslim', aciklama: 'Buluşup tek kullanımlık kodla ya da kampüs güvenliğinden teslim alırsın.' }
];

/**
 * Ana sayfada sistemin uçtan uca nasıl işlediğini özetleyen, her zaman görünen akış şeridi.
 * Amaç: "kayıp bildir / buldum de / nereye teslim edeceğim / kim denetliyor" sorularını
 * kullanıcı site içinde dolaşmadan, ilk bakışta görsün.
 */
export function SurecSeridi() {
  return (
    <section className="card card-body mb-4 bg-primary-subtle border-primary-subtle" aria-labelledby="surec-baslik">
      <h2 id="surec-baslik" className="h5 mb-3">KampüsBul nasıl çalışır?</h2>
      <ol className="row g-3 list-unstyled mb-0">
        {SUREC_ADIMLARI.map((a) => (
          <li key={a.no} className="col-6 col-md-3">
            <div className="d-flex align-items-start gap-2 h-100">
              <span className="surec-no" aria-hidden="true">{a.no}</span>
              <div>
                <div className="fw-semibold small">{a.baslik}</div>
                <div className="small text-body-secondary">{a.aciklama}</div>
              </div>
            </div>
          </li>
        ))}
      </ol>
      <p className="small mb-0 mt-3">
        Proje ekibi her ilanı ve kullanıcı bildirimini <strong>yönetici panelinden</strong> düzenli takip eder; uygunsuz ilanlar kaldırılır,
        şüpheli hesaplar askıya alınır.
        {' '}<Link to="/nasil-kullanilir">Ayrıntılı anlatım →</Link>
      </p>
    </section>
  );
}

/**
 * Şifre alanı: "Göster/Gizle" düğmesiyle. Hata iletisi ve yardım metni bu bileşenin içinde,
 * input-group'un hemen altında gösterilir (Bootstrap'ın .is-invalid ~ .invalid-feedback kuralı
 * input-group içinde çalışmadığı için burada açıkça d-block kullanılır).
 */
export function SifreAlani({ id, value, onChange, hata, yardimMetni, otomatikTamamlama = 'new-password', ...rest }) {
  const [goster, setGoster] = useState(false);
  const aciklamaId = hata ? `${id}-hata` : yardimMetni ? `${id}-ipucu` : undefined;
  return (
    <>
      <div className="input-group">
        <input
          id={id} type={goster ? 'text' : 'password'} className={`form-control ${hata ? 'is-invalid' : ''}`}
          autoComplete={otomatikTamamlama} value={value} onChange={onChange}
          aria-invalid={!!hata} aria-describedby={aciklamaId} {...rest}
        />
        <button
          type="button" className="btn btn-outline-secondary" onClick={() => setGoster((g) => !g)}
          aria-label={goster ? 'Şifreyi gizle' : 'Şifreyi göster'} aria-pressed={goster}
        >
          {goster ? 'Gizle' : 'Göster'}
        </button>
      </div>
      {hata
        ? <div id={`${id}-hata`} className="invalid-feedback d-block">{hata}</div>
        : yardimMetni ? <div id={`${id}-ipucu`} className="form-text">{yardimMetni}</div> : null}
    </>
  );
}

/**
 * Fotoğrafı tam ekran büyütür (lightbox). Esc ile ya da arka plana tıklayarak kapanır.
 * Açıldığında odak kapat düğmesine taşınır; kapanınca sayfa kaymaz (body scroll kilidi).
 */
export function BuyukGorselKatmani({ children, baslik, onKapat }) {
  const kapatRef = useRef(null);
  useEffect(() => {
    kapatRef.current?.focus();
    const onKey = (e) => { if (e.key === 'Escape') onKapat(); };
    document.addEventListener('keydown', onKey);
    const oncekiOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    return () => { document.removeEventListener('keydown', onKey); document.body.style.overflow = oncekiOverflow; };
  }, [onKapat]);

  return (
    <div
      className="position-fixed top-0 start-0 w-100 h-100 d-flex align-items-center justify-content-center p-3"
      style={{ background: 'rgba(20, 30, 56, .88)', backdropFilter: 'blur(4px)', zIndex: 1080 }}
      role="dialog" aria-modal="true" aria-label={baslik || 'Büyütülmüş fotoğraf'}
      onClick={onKapat}
    >
      <button
        ref={kapatRef} type="button" className="btn btn-light position-fixed top-0 end-0 m-3 d-inline-flex align-items-center gap-1"
        style={{ zIndex: 1081 }} onClick={onKapat} aria-label="Fotoğrafı kapat"
      >
        <Ikon ad="kapat" boyut={16} /> Kapat
      </button>
      <div onClick={(e) => e.stopPropagation()} style={{ maxWidth: '95vw', maxHeight: '90vh' }}>
        {children}
      </div>
    </div>
  );
}

/** Tarayıcı confirm() yerine erişilebilir, satır içi onay. */
export function OnayliDugme({ children, onayMetni, onOnay, className = 'btn btn-outline-danger', disabled }) {
  const [soruyor, setSoruyor] = useState(false);
  if (!soruyor) {
    return <button type="button" className={className} disabled={disabled} onClick={() => setSoruyor(true)}>{children}</button>;
  }
  return (
    <div className="border rounded p-2 d-inline-flex flex-wrap align-items-center gap-2" role="group" aria-label="Onay">
      <span>{onayMetni}</span>
      <button type="button" className="btn btn-danger btn-sm" autoFocus onClick={() => { setSoruyor(false); onOnay(); }}>Evet</button>
      <button type="button" className="btn btn-secondary btn-sm" onClick={() => setSoruyor(false)}>Vazgeç</button>
    </div>
  );
}

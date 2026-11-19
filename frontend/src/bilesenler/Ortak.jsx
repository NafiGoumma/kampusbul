import { useEffect, useRef, useState } from 'react';
import { Navigate, useLocation } from 'react-router-dom';
import { esyaApi } from '../api/hizmetler';
import { useOturum } from '../baglam/OturumBaglami';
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
        <span aria-hidden="true">📷</span>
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

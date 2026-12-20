import { useEffect, useRef, useState } from 'react';
import L from 'leaflet';
import 'leaflet/dist/leaflet.css';
import { Ikon } from './Ikon';

/**
 * Haritalar OpenStreetMap üzerinden gösterilir (ücretsiz, hesap/API anahtarı gerekmez; Google değildir).
 * "Bulunduğum konumu kullan" düğmesi tarayıcının kendi konum servisini (navigator.geolocation) çağırır;
 * bu da ücretsizdir ve her kullanımda tarayıcı kullanıcıdan ayrıca izin ister. Konum yalnızca ilanın
 * gösterimini zenginleştirir; eşleştirme kuralı hâlâ yalnızca seçilen sabit konuma bakar.
 */

// Selçuk Üniversitesi Alaeddin Keykubat Yerleşkesi (Selçuklu / Konya) – varsayılan harita merkezi.
const KAMPUS_MERKEZ = [37.9975, 32.5085];
const VARSAYILAN_YAKINLASTIRMA = 16;

function temelHaritaOlustur(eleman, merkez) {
  const harita = L.map(eleman, { attributionControl: true }).setView(merkez, VARSAYILAN_YAKINLASTIRMA);
  // Yayındaki güvenlik başlıklarıyla uyum (nginx.conf ve GuvenlikBasliklariMiddleware):
  // - CSP img-src yalnızca https://tile.openstreetmap.org adresine izin verir (alt alan adları {s} kullanılmaz).
  // - Cross-Origin-Embedder-Policy: require-corp altında başka kökenden gelen karolar ancak CORS isteğiyle yüklenir;
  //   OSM "Access-Control-Allow-Origin: *" döndürdüğü için crossOrigin yeterlidir.
  // - Site genelinde Referrer-Policy: no-referrer var; OSM kullanım koşulları geçerli bir Referer istediğinden
  //   karolara yalnızca site kökeni (yol olmadan) gönderilir.
  L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
    maxZoom: 19,
    crossOrigin: true,
    referrerPolicy: 'strict-origin-when-cross-origin',
    attribution: '&copy; <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener">OpenStreetMap</a> katkıda bulunanları'
  }).addTo(harita);
  return harita;
}

function pinEkle(harita, enlem, boylam) {
  return L.circleMarker([enlem, boylam], {
    radius: 11, color: '#24407a', weight: 3, fillColor: '#c8963e', fillOpacity: 0.55
  }).addTo(harita);
}

/**
 * İsteğe bağlı, hassas konum seçici. Haritaya tıklayarak ya da "Bulunduğum konumu kullan" düğmesiyle
 * pin bırakılır. Seçilen konum yalnızca `onSec(enlem, boylam)` ile üst bileşene iletilir; state burada tutulmaz.
 */
export function KonumSeciciHarita({ enlem, boylam, onSec, onTemizle }) {
  const kutuRef = useRef(null);
  const haritaRef = useRef(null);
  const pinRef = useRef(null);
  const [haritaYok, setHaritaYok] = useState(false);
  const [konumHatasi, setKonumHatasi] = useState('');
  const [konumAraniyor, setKonumAraniyor] = useState(false);

  useEffect(() => {
    if (!kutuRef.current) return undefined;
    let harita;
    try {
      const merkez = enlem != null && boylam != null ? [enlem, boylam] : KAMPUS_MERKEZ;
      harita = temelHaritaOlustur(kutuRef.current, merkez);
      haritaRef.current = harita;
      harita.on('click', (e) => onSec(Number(e.latlng.lat.toFixed(6)), Number(e.latlng.lng.toFixed(6))));
    } catch {
      setHaritaYok(true);
      return undefined;
    }
    const zamanlayici = setTimeout(() => harita.invalidateSize(), 150);
    return () => { clearTimeout(zamanlayici); harita.remove(); haritaRef.current = null; };
    // Harita yalnızca ilk yüklemede kurulur; konum güncellemeleri aşağıdaki efektle pin olarak işlenir.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    const harita = haritaRef.current;
    if (!harita) return;
    if (pinRef.current) { harita.removeLayer(pinRef.current); pinRef.current = null; }
    if (enlem != null && boylam != null) pinRef.current = pinEkle(harita, enlem, boylam);
  }, [enlem, boylam]);

  function konumumuKullan() {
    if (!navigator.geolocation) { setKonumHatasi('Tarayıcınız konum paylaşımını desteklemiyor; haritaya tıklayarak işaretleyin.'); return; }
    setKonumHatasi('');
    setKonumAraniyor(true);
    navigator.geolocation.getCurrentPosition(
      (konum) => {
        setKonumAraniyor(false);
        const e = Number(konum.coords.latitude.toFixed(6));
        const b = Number(konum.coords.longitude.toFixed(6));
        onSec(e, b);
        haritaRef.current?.setView([e, b], VARSAYILAN_YAKINLASTIRMA);
      },
      () => {
        setKonumAraniyor(false);
        setKonumHatasi('Konumunuza ulaşılamadı. Tarayıcı izni verildiğinden emin olun ya da haritaya tıklayarak işaretleyin.');
      },
      { enableHighAccuracy: true, timeout: 10_000 }
    );
  }

  if (haritaYok) {
    return <p className="small text-body-secondary mb-0">Harita yüklenemedi; konum seçimi olmadan devam edebilirsiniz.</p>;
  }

  return (
    <div>
      <div
        ref={kutuRef}
        style={{ height: 260, borderRadius: '.5rem', overflow: 'hidden' }}
        className="border"
        role="application"
        aria-label="Konum seçme haritası. Haritaya tıklayarak eşyanın yerini işaretleyin."
      />
      <div className="d-flex flex-wrap gap-2 align-items-center mt-2">
        <button type="button" className="btn btn-sm btn-outline-primary d-inline-flex align-items-center gap-1" onClick={konumumuKullan} disabled={konumAraniyor}>
          <Ikon ad="konum" boyut={16} />{konumAraniyor ? 'Konum alınıyor…' : 'Bulunduğum konumu kullan'}
        </button>
        {enlem != null && boylam != null && (
          <button type="button" className="btn btn-sm btn-outline-secondary" onClick={onTemizle}>İşareti kaldır</button>
        )}
        <span className="small text-body-secondary">Harita: © OpenStreetMap katkıda bulunanları</span>
      </div>
      {konumHatasi && <p className="small text-danger mt-1 mb-0" role="alert">{konumHatasi}</p>}
    </div>
  );
}

/** Salt okunur küçük harita: ilan detayında, haritada işaretlenmiş konumu gösterir. */
export function KonumGosteriHarita({ enlem, boylam }) {
  const kutuRef = useRef(null);

  useEffect(() => {
    if (!kutuRef.current || enlem == null || boylam == null) return undefined;
    let harita;
    try {
      harita = temelHaritaOlustur(kutuRef.current, [enlem, boylam]);
      harita.dragging.disable();
      harita.scrollWheelZoom.disable();
      harita.doubleClickZoom.disable();
      harita.boxZoom.disable();
      harita.keyboard.disable();
      if (harita.tap) harita.tap.disable();
      pinEkle(harita, enlem, boylam);
    } catch {
      return undefined;
    }
    const zamanlayici = setTimeout(() => harita.invalidateSize(), 150);
    return () => { clearTimeout(zamanlayici); harita.remove(); };
  }, [enlem, boylam]);

  if (enlem == null || boylam == null) return null;
  return (
    <div
      ref={kutuRef}
      style={{ height: 220, borderRadius: '.5rem', overflow: 'hidden' }}
      className="border"
      role="img"
      aria-label="Haritada işaretlenen konum"
    />
  );
}

/** Tek çizgi stilinde (24px, 1.75 çizgi) hafif SVG ikonlar. Dekoratiftir; anlam her zaman yanındaki metindedir. */
const YOLLAR = {
  kayip: <><circle cx="11" cy="11" r="6.5" /><path d="m20 20-4.2-4.2" /><path d="M11 8.5v3.2M11 13.6v.1" /></>,
  bulunan: <><circle cx="11" cy="11" r="6.5" /><path d="m20 20-4.2-4.2" /><path d="m8.3 11.2 2 2 3.6-3.9" /></>,
  kamera: <><path d="M4 8.5A1.5 1.5 0 0 1 5.5 7h2l1.2-1.8h6.6L16.5 7h2A1.5 1.5 0 0 1 20 8.5v9a1.5 1.5 0 0 1-1.5 1.5h-13A1.5 1.5 0 0 1 4 17.5z" /><circle cx="12" cy="13" r="3.4" /></>,
  konum: <><path d="M12 20.5s6.5-5.6 6.5-10.5a6.5 6.5 0 1 0-13 0c0 4.9 6.5 10.5 6.5 10.5z" /><circle cx="12" cy="10" r="2.4" /></>,
  kapat: <path d="M6 6l12 12M18 6 6 18" />,
  kutu: <><path d="M3.5 8 12 4l8.5 4v8L12 20l-8.5-4z" /><path d="m3.5 8 8.5 4 8.5-4M12 12v8" /></>,
  mesaj: <path d="M5 5.5h14a1.5 1.5 0 0 1 1.5 1.5v8a1.5 1.5 0 0 1-1.5 1.5h-7l-4.5 3.5V16.5H5A1.5 1.5 0 0 1 3.5 15V7A1.5 1.5 0 0 1 5 5.5z" />,
  zil: <><path d="M6 16.5V11a6 6 0 1 1 12 0v5.5l1.5 1.5h-15z" /><path d="M10 20.5a2.2 2.2 0 0 0 4 0" /></>,
  eslesme: <><circle cx="8.5" cy="12" r="4.5" /><circle cx="15.5" cy="12" r="4.5" /></>,
  kitap: <><path d="M4.5 5.5A1.5 1.5 0 0 1 6 4h13v14.5H6A1.5 1.5 0 0 0 4.5 20z" /><path d="M4.5 20A1.5 1.5 0 0 0 6 21.5h13M9 8h6" /></>,
  ok: <path d="M5 12h14m-5-5 5 5-5 5" />,
  kalkan: <><path d="M12 3.5 5 6v5.5c0 4.2 2.9 7.4 7 9 4.1-1.6 7-4.8 7-9V6z" /><path d="m9 12 2.2 2.2L15.2 10" /></>
};

export function Ikon({ ad, boyut = 20, className = '' }) {
  return (
    <svg
      className={`ikon ${className}`} width={boyut} height={boyut} viewBox="0 0 24 24" fill="none"
      stroke="currentColor" strokeWidth="1.75" strokeLinecap="round" strokeLinejoin="round"
      aria-hidden="true" focusable="false"
    >
      {YOLLAR[ad]}
    </svg>
  );
}

/** Boş liste durumu: ikon, başlık, açıklama ve isteğe bağlı eylem. */
export function BosDurum({ ikon = 'kutu', baslik, children, eylem }) {
  return (
    <div className="bos-durum" role="status">
      <span className="bos-durum-ikon"><Ikon ad={ikon} boyut={30} /></span>
      <p className="bos-durum-baslik">{baslik}</p>
      {children && <p className="bos-durum-metin">{children}</p>}
      {eylem}
    </div>
  );
}

/** Yükleniyor iskeleti (ilan kartı biçiminde). */
export function KartIskeleti({ adet = 8 }) {
  return (
    <div role="status" aria-live="polite">
      <span className="visually-hidden">İlanlar yükleniyor…</span>
      <ul className="row row-cols-1 row-cols-sm-2 row-cols-lg-3 row-cols-xl-4 g-3 list-unstyled" aria-hidden="true">
        {Array.from({ length: adet }, (_, i) => (
          <li key={i} className="col">
            <div className="card h-100 iskelet-kart">
              <div className="iskelet iskelet-foto" />
              <div className="card-body">
                <div className="iskelet iskelet-satir w-50 mb-3" />
                <div className="iskelet iskelet-satir w-100 mb-2" />
                <div className="iskelet iskelet-satir w-75" />
              </div>
            </div>
          </li>
        ))}
      </ul>
    </div>
  );
}

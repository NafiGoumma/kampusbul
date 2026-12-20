import { useEffect, useState } from 'react';
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { bildirimApi } from '../api/hizmetler';
import { useOturum } from '../baglam/OturumBaglami';

function MenuBaglantisi({ to, children, onClick }) {
  return (
    <li className="nav-item">
      <NavLink to={to} end={to === '/'} className="nav-link" onClick={onClick}>{children}</NavLink>
    </li>
  );
}

export default function Yerlesim() {
  const { girisYapti, kullanici, yonetici, cikis } = useOturum();
  const [acik, setAcik] = useState(false);
  const [okunmamis, setOkunmamis] = useState(0);
  const konum = useLocation();
  const git = useNavigate();

  useEffect(() => setAcik(false), [konum.pathname]);

  useEffect(() => {
    if (!girisYapti) return undefined;
    let iptal = false;
    const yukle = () => bildirimApi.okunmamisSayi().then((r) => !iptal && setOkunmamis(r.sayi)).catch(() => {});
    yukle();
    const z = setInterval(yukle, 30_000);
    return () => { iptal = true; clearInterval(z); };
  }, [girisYapti, konum.pathname]);

  const kapat = () => setAcik(false);

  return (
    <>
      <a href="#ana-icerik" className="visually-hidden-focusable atla-baglantisi">Ana içeriğe geç</a>
      <nav className="navbar navbar-expand-lg sticky-top ust-menu" aria-label="Ana menü">
        <div className="container">
          <Link className="navbar-brand marka" to="/" aria-label="KampüsBul ana sayfa">
            <svg className="marka-isaret" viewBox="0 0 40 40" aria-hidden="true" focusable="false">
              <rect width="40" height="40" rx="11" fill="#24407a" />
              <path d="M20 9 6.5 16 20 23l13.5-7z" fill="#fff" />
              <path d="M12 20v5.2c0 1.7 3.6 3.8 8 3.8s8-2.1 8-3.8V20l-8 4.2z" fill="#dbe4f6" />
              <path d="M33.5 16v8" stroke="#c8963e" strokeWidth="1.8" strokeLinecap="round" />
              <circle cx="33.5" cy="25.6" r="1.7" fill="#c8963e" />
            </svg>
            <span>Kampüs<b>Bul</b></span>
          </Link>
          <button
            className="navbar-toggler" type="button"
            aria-controls="ana-menu" aria-expanded={acik} aria-label={acik ? 'Menüyü kapat' : 'Menüyü aç'}
            onClick={() => setAcik((a) => !a)}
          >
            <span className="navbar-toggler-icon" />
          </button>
          <div className={`collapse navbar-collapse ${acik ? 'show' : ''}`} id="ana-menu">
            {girisYapti ? (
              <>
                <ul className="navbar-nav me-auto">
                  <MenuBaglantisi to="/" onClick={kapat}>İlanlar</MenuBaglantisi>
                  <MenuBaglantisi to="/ilan-ver" onClick={kapat}>İlan ver</MenuBaglantisi>
                  <MenuBaglantisi to="/ilanlarim" onClick={kapat}>İlanlarım</MenuBaglantisi>
                  <MenuBaglantisi to="/eslesmeler" onClick={kapat}>Eşleşmeler</MenuBaglantisi>
                  <MenuBaglantisi to="/mesajlar" onClick={kapat}>Mesajlar</MenuBaglantisi>
                  <li className="nav-item">
                    <NavLink to="/bildirimler" className="nav-link" onClick={kapat}>
                      Bildirimler
                      {okunmamis > 0 && (
                        <span className="badge rounded-pill text-bg-warning ms-1">
                          {okunmamis}<span className="visually-hidden"> okunmamış</span>
                        </span>
                      )}
                    </NavLink>
                  </li>
                  {yonetici && <MenuBaglantisi to="/yonetici" onClick={kapat}>Yönetici</MenuBaglantisi>}
                </ul>
                <div className="d-flex align-items-center gap-2 pb-2 pb-lg-0">
                  <NavLink to="/hesabim" className="nav-link small text-white" onClick={kapat} aria-label={`Hesabım: ${kullanici.ad} ${kullanici.soyad}`}>
                    {kullanici.ad} {kullanici.soyad}
                  </NavLink>
                  <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => { cikis(); git('/giris'); }}>Çıkış</button>
                </div>
              </>
            ) : (
              <ul className="navbar-nav ms-auto">
                <MenuBaglantisi to="/giris" onClick={kapat}>Giriş</MenuBaglantisi>
                <MenuBaglantisi to="/kayit" onClick={kapat}>Kayıt ol</MenuBaglantisi>
              </ul>
            )}
          </div>
        </div>
      </nav>

      <main id="ana-icerik" className="container py-4 flex-grow-1" tabIndex={-1}>
        <Outlet />
      </main>

      <footer className="alt-bilgi py-4 mt-auto">
        <div className="container small text-body-secondary d-flex gap-3 align-items-start">
          <img src="/selcuk-logo.png" alt="" width="44" height="44" className="selcuk-logo flex-none d-none d-sm-block" />
          <div>
          <p className="mb-1">
            <strong>KampüsBul resmî bir Selçuk Üniversitesi hizmeti değildir.</strong>{' '}
            Topluma Hizmet Uygulamaları dersi kapsamında Teknoloji Fakültesi Bilgisayar Mühendisliği öğrencileri tarafından
            geliştirilen bir öğrenci projesidir.
          </p>
          <p className="mb-0">
            Telefon numaranızı paylaşmayın; iletişim için site içi mesajlaşmayı kullanın. Buluşmaları gündüz ve kalabalık yerlerde yapın.
            {' · '}<Link to="/nasil-kullanilir">Nasıl kullanılır?</Link>
            {' · '}<Link to="/kvkk">KVKK Aydınlatma Metni</Link>
          </p>
          </div>
        </div>
      </footer>
    </>
  );
}

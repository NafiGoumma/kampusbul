import { lazy, Suspense } from 'react';
import { Link, Route, Routes } from 'react-router-dom';
import { KorumaliRota, SayfaBasligi, Yukleniyor } from './bilesenler/Ortak';
import Yerlesim from './bilesenler/Yerlesim';
import {
  BildirimlerSayfasi, EslesmeDetaySayfasi, EslesmelerSayfasi, MesajDetaySayfasi, MesajlarSayfasi, TeslimKoduSayfasi
} from './sayfalar/EslesmeSayfalari';
import { IlanDetaySayfasi, IlanlarimSayfasi, IlanListesiSayfasi, IlanVerSayfasi } from './sayfalar/IlanSayfalari';
import {
  EpostaDogrulaSayfasi, GirisSayfasi, KayitSayfasi, KvkkSayfasi, SifremiUnuttumSayfasi, SifreSifirlaSayfasi
} from './sayfalar/KimlikSayfalari';
import HesabimSayfasi from './sayfalar/HesabimSayfasi';
import NasilKullanilirSayfasi from './sayfalar/NasilKullanilirSayfasi';
// Chart.js yalnızca yönetici paneline gerekir: ayrı parça olarak yüklenir.
const YoneticiSayfasi = lazy(() => import('./sayfalar/YoneticiSayfasi'));
const AfisSayfasi = lazy(() => import('./sayfalar/AfisSayfasi'));

function BulunamadiSayfasi() {
  return (
    <>
      <SayfaBasligi>Sayfa bulunamadı</SayfaBasligi>
      <p>Aradığınız sayfa yok ya da taşınmış olabilir. <Link to="/">İlanlara dön</Link></p>
    </>
  );
}

const korumali = (oge, yonetici = false) => <KorumaliRota yonetici={yonetici}>{oge}</KorumaliRota>;

export default function App() {
  return (
    <Routes>
      <Route element={<Yerlesim />}>
        <Route path="/giris" element={<GirisSayfasi />} />
        <Route path="/kayit" element={<KayitSayfasi />} />
        <Route path="/eposta-dogrula" element={<EpostaDogrulaSayfasi />} />
        <Route path="/kvkk" element={<KvkkSayfasi />} />
        <Route path="/sifremi-unuttum" element={<SifremiUnuttumSayfasi />} />
        <Route path="/sifre-sifirla" element={<SifreSifirlaSayfasi />} />

        <Route path="/" element={korumali(<IlanListesiSayfasi />)} />
        <Route path="/ilan-ver" element={korumali(<IlanVerSayfasi />)} />
        <Route path="/ilanlar/:id" element={korumali(<IlanDetaySayfasi />)} />
        <Route path="/ilanlarim" element={korumali(<IlanlarimSayfasi />)} />
        <Route path="/eslesmeler" element={korumali(<EslesmelerSayfasi />)} />
        <Route path="/eslesmeler/:id" element={korumali(<EslesmeDetaySayfasi />)} />
        <Route path="/teslim/:id" element={korumali(<TeslimKoduSayfasi />)} />
        <Route path="/mesajlar" element={korumali(<MesajlarSayfasi />)} />
        <Route path="/mesajlar/:id" element={korumali(<MesajDetaySayfasi />)} />
        <Route path="/bildirimler" element={korumali(<BildirimlerSayfasi />)} />
        <Route path="/hesabim" element={korumali(<HesabimSayfasi />)} />
        <Route path="/yonetici" element={korumali(<Suspense fallback={<Yukleniyor />}><YoneticiSayfasi /></Suspense>, true)} />
        <Route path="/yonetici/afis" element={korumali(<Suspense fallback={<Yukleniyor />}><AfisSayfasi /></Suspense>, true)} />
        <Route path="/nasil-kullanilir" element={<NasilKullanilirSayfasi />} />

        <Route path="*" element={<BulunamadiSayfasi />} />
      </Route>
    </Routes>
  );
}

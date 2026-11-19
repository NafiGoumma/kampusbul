import { describe, expect, it } from 'vitest';
import { fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { OturumSaglayici } from '../baglam/OturumBaglami';
import { KorumaliRota } from '../bilesenler/Ortak';
import Yerlesim from '../bilesenler/Yerlesim';
import { GirisSayfasi, KayitSayfasi, SifreSifirlaSayfasi } from '../sayfalar/KimlikSayfalari';

function cizim(yol, ogeler) {
  return render(
    <MemoryRouter initialEntries={[yol]}>
      <OturumSaglayici>
        <Routes>
          <Route element={<Yerlesim />}>{ogeler}</Route>
        </Routes>
      </OturumSaglayici>
    </MemoryRouter>
  );
}

describe('erişim', () => {
  it('oturum yoksa korumalı sayfa girişe yönlendirir', () => {
    cizim('/', [
      <Route key="a" path="/" element={<KorumaliRota><p>gizli içerik</p></KorumaliRota>} />,
      <Route key="g" path="/giris" element={<p>giriş sayfası</p>} />
    ]);
    expect(screen.getByText('giriş sayfası')).toBeInTheDocument();
    expect(screen.queryByText('gizli içerik')).not.toBeInTheDocument();
  });

  it('her sayfada öğrenci projesi notu, atlama bağlantısı ve KVKK bağlantısı vardır', () => {
    cizim('/x', [<Route key="x" path="/x" element={<p>sayfa</p>} />]);
    expect(screen.getByText(/resmî bir Selçuk Üniversitesi hizmeti değildir/)).toBeInTheDocument();
    expect(screen.getByText('Ana içeriğe geç')).toHaveAttribute('href', '#ana-icerik');
    expect(screen.getByRole('link', { name: 'KVKK Aydınlatma Metni' })).toBeInTheDocument();
  });
});

describe('kayıt formu', () => {
  it('öğrenci dışı e-postayı ve eksik KVKK onayını gönderimden önce reddeder', () => {
    cizim('/kayit', [<Route key="k" path="/kayit" element={<KayitSayfasi />} />]);
    fireEvent.change(screen.getByLabelText('Öğrenci e-postası'), { target: { value: 'ali@gmail.com' } });
    fireEvent.click(screen.getByRole('button', { name: 'Kayıt ol' }));
    expect(screen.getByText(/Yalnızca @ogr.selcuk.edu.tr uzantılı/)).toBeInTheDocument();
    expect(screen.getByText(/aydınlatma metnini onaylamalısınız/)).toBeInTheDocument();
    expect(screen.getByLabelText('Öğrenci e-postası')).toHaveAttribute('aria-invalid', 'true');
  });

  it('giriş sayfasında "Şifremi unuttum" bağlantısı vardır', () => {
    cizim('/giris', [<Route key="g" path="/giris" element={<GirisSayfasi />} />]);
    expect(screen.getByRole('link', { name: 'Şifremi unuttum' })).toHaveAttribute('href', '/sifremi-unuttum');
  });

  it('şifre sıfırlama zayıf ve eşleşmeyen şifreyi gönderimden önce reddeder', () => {
    cizim('/sifre-sifirla?kullanici=5&kod=abc', [<Route key="s" path="/sifre-sifirla" element={<SifreSifirlaSayfasi />} />]);
    fireEvent.change(screen.getByLabelText('Yeni şifre'), { target: { value: 'zayif' } });
    fireEvent.click(screen.getByRole('button', { name: 'Şifreyi değiştir' }));
    expect(screen.getByText(/en az 8 karakter, bir büyük harf, bir rakam/)).toBeInTheDocument();
    expect(screen.getByLabelText('Yeni şifre')).toHaveAttribute('aria-invalid', 'true');

    fireEvent.change(screen.getByLabelText('Yeni şifre'), { target: { value: 'GucluSifre1' } });
    fireEvent.change(screen.getByLabelText('Yeni şifre (tekrar)'), { target: { value: 'Farkli1234' } });
    fireEvent.click(screen.getByRole('button', { name: 'Şifreyi değiştir' }));
    expect(screen.getByText('Şifreler aynı değil.')).toBeInTheDocument();
  });

  it('eksik sıfırlama bağlantısında form gösterilmez', () => {
    cizim('/sifre-sifirla', [<Route key="s" path="/sifre-sifirla" element={<SifreSifirlaSayfasi />} />]);
    expect(screen.getByText(/bağlantısı eksik ya da hatalı/)).toBeInTheDocument();
    expect(screen.queryByLabelText('Yeni şifre')).not.toBeInTheDocument();
  });

  it('hesap silme düğmesi şifre ve onay kutusu olmadan etkin değildir', async () => {
    localStorage.setItem('kampusbul.oturum', JSON.stringify({
      token: 'x', sonGecerlilik: new Date(Date.now() + 3600_000).toISOString(),
      kullanici: { id: 1, ad: 'Test', soyad: 'Öğrenci', roller: ['Ogrenci'] }
    }));
    const { default: HesabimSayfasi } = await import('../sayfalar/HesabimSayfasi');
    cizim('/hesabim', [<Route key="h" path="/hesabim" element={<HesabimSayfasi />} />]);
    const dugme = screen.getByRole('button', { name: 'Hesabımı kalıcı olarak sil' });
    expect(dugme).toBeDisabled();
    fireEvent.change(screen.getByLabelText('Onaylamak için şifreniz'), { target: { value: 'Sifre1234' } });
    expect(dugme).toBeDisabled();
    fireEvent.click(screen.getByLabelText(/kalıcı olarak silineceğini anladım/));
    expect(dugme).toBeEnabled();
  });

  it('telefon numarası alanı yoktur', () => {
    cizim('/kayit', [<Route key="k" path="/kayit" element={<KayitSayfasi />} />]);
    expect(screen.queryByLabelText(/telefon/i)).not.toBeInTheDocument();
    expect(document.querySelector('input[type="tel"]')).toBeNull();
  });
});

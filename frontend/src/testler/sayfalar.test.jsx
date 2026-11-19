import { describe, expect, it } from 'vitest';
import { fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { OturumSaglayici } from '../baglam/OturumBaglami';
import { KorumaliRota } from '../bilesenler/Ortak';
import Yerlesim from '../bilesenler/Yerlesim';
import { KayitSayfasi } from '../sayfalar/KimlikSayfalari';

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

  it('telefon numarası alanı yoktur', () => {
    cizim('/kayit', [<Route key="k" path="/kayit" element={<KayitSayfasi />} />]);
    expect(screen.queryByLabelText(/telefon/i)).not.toBeInTheDocument();
    expect(document.querySelector('input[type="tel"]')).toBeNull();
  });
});

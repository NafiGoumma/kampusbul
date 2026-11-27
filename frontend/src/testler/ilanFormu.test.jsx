import { describe, expect, it, vi } from 'vitest';
import { fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { IlanVerSayfasi } from '../sayfalar/IlanSayfalari';

vi.mock('../api/hizmetler', async (orijinal) => ({
  ...(await orijinal()),
  sozlukApi: { kategoriler: async () => [], konumlar: async () => [] }
}));

const ciz = () => render(<MemoryRouter><IlanVerSayfasi /></MemoryRouter>);

describe('ilan formu', () => {
  it('renk ve marka/model alanları isteğe bağlıdır ve uzunluk sınırı vardır', () => {
    ciz();
    const renk = screen.getByLabelText(/Renk/);
    const marka = screen.getByLabelText(/Marka \/ model/);
    expect(renk).not.toBeRequired();
    expect(marka).not.toBeRequired();
    expect(renk).toHaveAttribute('maxlength', '30');
    expect(marka).toHaveAttribute('maxlength', '50');
  });

  it('bulunan eşyada renk/marka alanının herkese görünür olduğu ve gizli bilginin buraya yazılmaması gerektiği belirtilir', () => {
    ciz();
    expect(screen.queryByText(/gizli alana yazın/)).not.toBeInTheDocument();
    fireEvent.click(screen.getByLabelText('Bir eşya buldum'));
    expect(screen.getByText(/gizli alana yazın/)).toBeInTheDocument();
  });
});

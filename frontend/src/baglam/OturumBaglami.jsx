import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { oturumDustuDinle, oturumuOku, oturumuYaz } from '../api/istemci';
import { kimlikApi } from '../api/hizmetler';

const OturumBaglami = createContext(null);

export function OturumSaglayici({ children }) {
  const [oturum, setOturum] = useState(() => oturumuOku());
  // Çıkıştan sonra giriş sayfasında gösterilecek bilgi (ör. "hesabınız silindi").
  // Yönlendirme durumuyla (state) taşınmaz: korumalı rota çıkışta kendi yönlendirmesini yapar.
  const [cikisBilgisi, setCikisBilgisi] = useState('');

  const cikis = useCallback((bilgi = '') => {
    oturumuYaz(null);
    setCikisBilgisi(bilgi);
    setOturum(null);
  }, []);

  useEffect(() => {
    oturumDustuDinle(() => {
      setCikisBilgisi('Oturumunuz sona erdi. Lütfen yeniden giriş yapın.');
      setOturum(null);
    });
    // Token süresi dolunca oturumu kendiliğinden kapat.
    const z = setInterval(() => {
      if (!oturumuOku()) setOturum((o) => (o ? null : o));
    }, 60_000);
    return () => clearInterval(z);
  }, []);

  const giris = useCallback(async (eposta, sifre) => {
    const yanit = await kimlikApi.giris({ eposta, sifre });
    oturumuYaz(yanit);
    setCikisBilgisi('');
    setOturum(yanit);
    return yanit;
  }, []);

  const deger = useMemo(() => {
    const kullanici = oturum?.kullanici ?? null;
    return {
      kullanici,
      girisYapti: !!kullanici,
      yonetici: !!kullanici?.roller?.includes('Yonetici'),
      giris,
      cikis,
      cikisBilgisi
    };
  }, [oturum, giris, cikis, cikisBilgisi]);

  return <OturumBaglami.Provider value={deger}>{children}</OturumBaglami.Provider>;
}

export function useOturum() {
  const b = useContext(OturumBaglami);
  if (!b) throw new Error('useOturum, OturumSaglayici içinde kullanılmalı.');
  return b;
}

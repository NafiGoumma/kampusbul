import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { oturumDustuDinle, oturumuOku, oturumuYaz } from '../api/istemci';
import { kimlikApi } from '../api/hizmetler';

const OturumBaglami = createContext(null);

export function OturumSaglayici({ children }) {
  const [oturum, setOturum] = useState(() => oturumuOku());

  const cikis = useCallback(() => {
    oturumuYaz(null);
    setOturum(null);
  }, []);

  useEffect(() => {
    oturumDustuDinle(() => setOturum(null));
    // Token süresi dolunca oturumu kendiliğinden kapat.
    const z = setInterval(() => {
      if (!oturumuOku()) setOturum((o) => (o ? null : o));
    }, 60_000);
    return () => clearInterval(z);
  }, []);

  const giris = useCallback(async (eposta, sifre) => {
    const yanit = await kimlikApi.giris({ eposta, sifre });
    oturumuYaz(yanit);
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
      cikis
    };
  }, [oturum, giris, cikis]);

  return <OturumBaglami.Provider value={deger}>{children}</OturumBaglami.Provider>;
}

export function useOturum() {
  const b = useContext(OturumBaglami);
  if (!b) throw new Error('useOturum, OturumSaglayici içinde kullanılmalı.');
  return b;
}

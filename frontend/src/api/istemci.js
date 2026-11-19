import axios from 'axios';

const OTURUM_ANAHTARI = 'kampusbul.oturum';

/** Oturum (JWT + kullanıcı özeti). Token süresi dolmuşsa okunmaz. */
export function oturumuOku() {
  try {
    const ham = localStorage.getItem(OTURUM_ANAHTARI);
    if (!ham) return null;
    const o = JSON.parse(ham);
    if (!o?.token || !o?.sonGecerlilik) return null;
    const bitis = new Date(/[zZ]$/.test(o.sonGecerlilik) ? o.sonGecerlilik : `${o.sonGecerlilik}Z`);
    if (Number.isNaN(bitis.getTime()) || bitis <= new Date()) {
      localStorage.removeItem(OTURUM_ANAHTARI);
      return null;
    }
    return o;
  } catch {
    return null;
  }
}

export function oturumuYaz(oturum) {
  try {
    if (oturum) localStorage.setItem(OTURUM_ANAHTARI, JSON.stringify(oturum));
    else localStorage.removeItem(OTURUM_ANAHTARI);
  } catch {
    /* gizli sekme vb. – oturum yalnızca bellekte kalır */
  }
}

let oturumDustuDinleyici = null;
/** 401 alındığında (süresi dolmuş token) bağlamın oturumu kapatması için. */
export function oturumDustuDinle(fn) {
  oturumDustuDinleyici = fn;
}

export const api = axios.create({
  baseURL: import.meta.env.VITE_API_ADRESI || '',
  timeout: 30000
});

api.interceptors.request.use((cfg) => {
  const o = oturumuOku();
  if (o?.token) cfg.headers.Authorization = `Bearer ${o.token}`;
  return cfg;
});

api.interceptors.response.use(
  (r) => r,
  (hata) => {
    const url = hata?.config?.url ?? '';
    if (hata?.response?.status === 401 && !url.includes('/api/kimlik/')) {
      oturumuYaz(null);
      oturumDustuDinleyici?.();
    }
    return Promise.reject(hata);
  }
);

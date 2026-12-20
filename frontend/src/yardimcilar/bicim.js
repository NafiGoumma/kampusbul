// Türkçe biçimlendirme ve etiket yardımcıları.

export const IZINLI_ALAN_ADI = 'ogr.selcuk.edu.tr';
export const MAKS_FOTOGRAF = 3;
export const MAKS_FOTOGRAF_BAYT = 5 * 1024 * 1024;
export const IZINLI_FOTOGRAF_TURLERI = ['image/jpeg', 'image/png', 'image/webp'];

export const TUR_ETIKET = { Kayip: 'Kayıp', Bulunan: 'Bulunan' };

export const ESLESME_DURUM_ETIKET = {
  Onerildi: 'Önerildi',
  TalepEdildi: 'Talep Edildi',
  Onaylandi: 'Onaylandı',
  Reddedildi: 'Reddedildi',
  TeslimEdildi: 'Teslim Edildi',
  Iptal: 'İptal'
};

/** İlan durumu: Kayıp / Bulundu → Eşleşme Bulundu → Sahiplik Doğrulandı → Teslim Edildi; Süresi Doldu. */
export function ilanDurumEtiketi(tur, durum) {
  switch (durum) {
    case 'Acik': return tur === 'Kayip' ? 'Kayıp' : 'Bulundu';
    case 'EslesmeBulundu': return 'Eşleşme Bulundu';
    case 'SahiplikDogrulandi': return 'Sahiplik Doğrulandı';
    case 'TeslimEdildi': return 'Teslim Edildi';
    case 'SuresiDoldu': return 'Süresi Doldu';
    case 'Kapatildi': return 'Kapatıldı';
    default: return durum ?? '';
  }
}

/** Bootstrap rozet rengi. Renk tek başına anlam taşımaz; rozet her zaman metin içerir. */
export function durumRenk(durum) {
  switch (durum) {
    case 'Acik': return 'text-bg-secondary';
    case 'EslesmeBulundu':
    case 'Onerildi':
    case 'TalepEdildi': return 'text-bg-info';
    case 'SahiplikDogrulandi':
    case 'Onaylandi': return 'text-bg-primary';
    case 'TeslimEdildi': return 'text-bg-success';
    case 'Reddedildi': return 'text-bg-danger';
    default: return 'text-bg-light border';
  }
}

const tarihBicimi = new Intl.DateTimeFormat('tr-TR', { day: 'numeric', month: 'long', year: 'numeric' });
const tarihSaatBicimi = new Intl.DateTimeFormat('tr-TR', {
  day: 'numeric', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit'
});

/** "2026-11-19" (DateOnly) → "19 Kasım 2026" — saat dilimi kaymasını önlemek için yerel tarih olarak kurulur. */
export function gunBicimle(gun) {
  if (!gun) return '';
  const [y, a, g] = gun.split('-').map(Number);
  return tarihBicimi.format(new Date(y, a - 1, g));
}

/** API'den gelen UTC zaman damgası (Z'siz olabilir) → yerel tarih + saat. */
export function zamanBicimle(deger) {
  if (!deger) return '';
  const metin = /[zZ]|[+-]\d\d:\d\d$/.test(deger) ? deger : `${deger}Z`;
  return tarihSaatBicimi.format(new Date(metin));
}

/** "19 Kasım 2026" yanında gösterilecek kısa, göreli ifade: "bugün", "dün", "5 gün önce"… */
export function goreliZaman(gunIso) {
  if (!gunIso) return '';
  const [y, a, g] = gunIso.split('-').map(Number);
  const hedef = new Date(y, a - 1, g);
  const bugun = new Date();
  bugun.setHours(0, 0, 0, 0);
  const farkGun = Math.round((bugun - hedef) / 86_400_000);
  if (farkGun <= 0) return 'bugün';
  if (farkGun === 1) return 'dün';
  if (farkGun < 60) return `${farkGun} gün önce`;
  return '';
}

/** Yerel takvime göre bugünün "yyyy-MM-dd" karşılığı (input[type=date] için). */
export function bugunIso(gunFarki = 0) {
  const d = new Date();
  d.setDate(d.getDate() + gunFarki);
  const p = (n) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}`;
}

export function ogrenciEpostasiMi(eposta) {
  if (!eposta) return false;
  const e = eposta.trim().toLowerCase();
  const parcalar = e.split('@');
  return parcalar.length === 2 && parcalar[0].length > 0 && parcalar[1] === IZINLI_ALAN_ADI;
}

/** Sunucu şifre kuralının istemci tarafı karşılığı (asıl denetim sunucudadır). */
export function sifreHatalari(sifre) {
  const h = [];
  if (!sifre || sifre.length < 8) h.push('en az 8 karakter');
  if (!/[a-zçğıöşü]/.test(sifre ?? '')) h.push('bir küçük harf');
  if (!/[A-ZÇĞİÖŞÜ]/.test(sifre ?? '')) h.push('bir büyük harf');
  if (!/\d/.test(sifre ?? '')) h.push('bir rakam');
  return h;
}

/** ProblemDetails / doğrulama hatası / ağ hatası → kullanıcıya gösterilecek Türkçe metin. */
export function hataMetni(hata, varsayilan = 'İşlem tamamlanamadı. Lütfen tekrar deneyin.') {
  const v = hata?.response?.data;
  if (!hata?.response) return 'Sunucuya ulaşılamadı. İnternet bağlantınızı kontrol edin.';
  if (v?.errors && typeof v.errors === 'object') {
    const mesajlar = Object.values(v.errors).flat().filter(Boolean);
    if (mesajlar.length) return [...new Set(mesajlar)].join(' ');
  }
  return v?.detail || v?.title || varsayilan;
}

export function dosyaBoyutu(bayt) {
  if (bayt < 1024) return `${bayt} B`;
  if (bayt < 1024 * 1024) return `${(bayt / 1024).toFixed(0)} KB`;
  return `${(bayt / (1024 * 1024)).toFixed(1)} MB`;
}

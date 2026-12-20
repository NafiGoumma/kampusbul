import { api } from './istemci';

const veri = (p) => p.then((r) => r.data);

export const kimlikApi = {
  kayit: (dto) => veri(api.post('/api/kimlik/kayit', dto)),
  giris: (dto) => veri(api.post('/api/kimlik/giris', dto)),
  epostaDogrula: (kullaniciId, kod) => veri(api.post('/api/kimlik/eposta-dogrula', { kullaniciId, kod })),
  dogrulamaTekrar: (eposta) => veri(api.post('/api/kimlik/dogrulama-tekrar', { eposta })),
  ben: () => veri(api.get('/api/kimlik/ben')),
  sifreSifirlamaIste: (eposta) => veri(api.post('/api/kimlik/sifre-sifirlama-iste', { eposta })),
  hesabimiSil: (sifre) => veri(api.post('/api/kimlik/hesabimi-sil', { sifre })),
  sifreSifirla: (kullaniciId, kod, yeniSifre) => veri(api.post('/api/kimlik/sifre-sifirla', { kullaniciId, kod, yeniSifre }))
};

export const sozlukApi = {
  kategoriler: () => veri(api.get('/api/kategoriler')),
  konumlar: () => veri(api.get('/api/konumlar'))
};

export const esyaApi = {
  ara: (params) => veri(api.get('/api/esyalar', { params, paramsSerializer: { indexes: null } })),
  benim: () => veri(api.get('/api/esyalar/benim')),
  detay: (id) => veri(api.get(`/api/esyalar/${id}`)),
  gizliAyrinti: (id) => veri(api.get(`/api/esyalar/${id}/gizli-ayrinti`)),
  eslesmeler: (id) => veri(api.get(`/api/esyalar/${id}/eslesmeler`)),
  olustur: (formData) => veri(api.post('/api/esyalar', formData)),
  duzenle: (id, dto) => veri(api.put(`/api/esyalar/${id}`, dto)),
  sikayet: (id, neden) => veri(api.post(`/api/esyalar/${id}/sikayet`, { neden })),
  guvenligeBirak: (id) => veri(api.post(`/api/esyalar/${id}/guvenlige-birakildi`)),
  kapat: (id, neden) => veri(api.post(`/api/esyalar/${id}/kapat`, { neden })),
  fotograf: (esyaId, fotografId) =>
    veri(api.get(`/api/esyalar/${esyaId}/fotograflar/${fotografId}`, { responseType: 'blob' }))
};

export const eslesmeApi = {
  listele: () => veri(api.get('/api/eslesmeler')),
  detay: (id) => veri(api.get(`/api/eslesmeler/${id}`)),
  talep: (dto) => veri(api.post('/api/eslesmeler/talep', dto)),
  oneriyiTalepEt: (id, aciklama) => veri(api.post(`/api/eslesmeler/${id}/talep`, { aciklama })),
  onayla: (id) => veri(api.post(`/api/eslesmeler/${id}/onayla`)),
  reddet: (id, neden) => veri(api.post(`/api/eslesmeler/${id}/reddet`, { neden })),
  iptal: (id) => veri(api.post(`/api/eslesmeler/${id}/iptal`)),
  teslimKodu: (id) => veri(api.post(`/api/eslesmeler/${id}/teslim-kodu`)),
  guvenliktenTeslimAldim: (id) => veri(api.post(`/api/eslesmeler/${id}/guvenlikten-teslim-aldim`)),
  bildir: (id, neden) => veri(api.post(`/api/eslesmeler/${id}/bildir`, { neden })),
  engelle: (id) => veri(api.post(`/api/eslesmeler/${id}/engelle`)),
  teslim: (id, kod, adKontroluYapildi) => veri(api.post(`/api/eslesmeler/${id}/teslim`, { kod, adKontroluYapildi })),
  mesajlar: (id) => veri(api.get(`/api/eslesmeler/${id}/mesajlar`)),
  mesajGonder: (id, icerik) => veri(api.post(`/api/eslesmeler/${id}/mesajlar`, { icerik }))
};

export const mesajApi = {
  konusmalar: () => veri(api.get('/api/mesajlar'))
};

export const bildirimApi = {
  listele: (sayfa = 1) => veri(api.get('/api/bildirimler', { params: { sayfa, sayfaBoyutu: 20 } })),
  okunmamisSayi: () => veri(api.get('/api/bildirimler/okunmamis-sayi')),
  okundu: (id) => veri(api.post(`/api/bildirimler/${id}/okundu`)),
  tumuOkundu: () => veri(api.post('/api/bildirimler/tumu-okundu'))
};

export const yoneticiApi = {
  ilanlar: (incelemeBekleyen = true) => veri(api.get('/api/yonetici/ilanlar', { params: { incelemeBekleyen } })),
  kaldir: (id, neden) => veri(api.post(`/api/yonetici/ilanlar/${id}/kaldir`, { neden })),
  uygun: (id) => veri(api.post(`/api/yonetici/ilanlar/${id}/uygun`)),
  yayinla: (id) => veri(api.post(`/api/yonetici/ilanlar/${id}/yayinla`)),
  istatistikler: () => veri(api.get('/api/yonetici/istatistikler')),
  kullaniciBildirimleri: (incelenmemis = true) => veri(api.get('/api/yonetici/kullanici-bildirimleri', { params: { incelenmemis } })),
  bildirimIncelendi: (id) => veri(api.post(`/api/yonetici/kullanici-bildirimleri/${id}/incelendi`)),
  kullanicilariAra: (q) => veri(api.get('/api/yonetici/kullanicilar', { params: { q: q || undefined } })),
  askidakiler: () => veri(api.get('/api/yonetici/kullanicilar/askidakiler')),
  askiyaAl: (ogrenciNo, neden) => veri(api.post('/api/yonetici/kullanicilar/askiya-al', { ogrenciNo, neden })),
  askidanCikar: (ogrenciNo) => veri(api.post('/api/yonetici/kullanicilar/askidan-cikar', { ogrenciNo })),
  eslesmeyiKapat: (id) => veri(api.post(`/api/yonetici/eslesmeler/${id}/kapat`))
};

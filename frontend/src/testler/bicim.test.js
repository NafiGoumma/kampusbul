import { describe, expect, it } from 'vitest';
import { gunBicimle, hataMetni, ilanDurumEtiketi, ogrenciEpostasiMi, sifreHatalari } from '../yardimcilar/bicim';

describe('öğrenci e-postası', () => {
  it.each([
    ['990000122@ogr.selcuk.edu.tr', true],
    ['Ad.Soyad@OGR.SELCUK.EDU.TR', true],
    ['x@selcuk.edu.tr', false],
    ['x@gmail.com', false],
    ['x@sahte.ogr.selcuk.edu.tr', false],
    ['@ogr.selcuk.edu.tr', false],
    ['', false]
  ])('%s → %s', (eposta, beklenen) => expect(ogrenciEpostasiMi(eposta)).toBe(beklenen));
});

describe('durum etiketleri', () => {
  it('açık ilan türüne göre Kayıp / Bulundu görünür', () => {
    expect(ilanDurumEtiketi('Kayip', 'Acik')).toBe('Kayıp');
    expect(ilanDurumEtiketi('Bulunan', 'Acik')).toBe('Bulundu');
  });
  it('akış adımları Türkçe', () => {
    expect(ilanDurumEtiketi('Bulunan', 'EslesmeBulundu')).toBe('Eşleşme Bulundu');
    expect(ilanDurumEtiketi('Bulunan', 'SahiplikDogrulandi')).toBe('Sahiplik Doğrulandı');
    expect(ilanDurumEtiketi('Bulunan', 'TeslimEdildi')).toBe('Teslim Edildi');
    expect(ilanDurumEtiketi('Kayip', 'SuresiDoldu')).toBe('Süresi Doldu');
    expect(ilanDurumEtiketi('Kayip', 'Kapatildi')).toBe('Kapatıldı');
  });
});

describe('biçimlendirme', () => {
  it('DateOnly gün kaymadan biçimlenir', () => expect(gunBicimle('2026-11-19')).toBe('19 Kasım 2026'));
  it('şifre kuralı', () => {
    expect(sifreHatalari('Guclu1234')).toEqual([]);
    expect(sifreHatalari('kisa')).toContain('en az 8 karakter');
  });
});

describe('hata metni', () => {
  it('ProblemDetails detail alanını gösterir', () => {
    expect(hataMetni({ response: { data: { title: 'İşlem yapılamadı', detail: 'Teslim kodu hatalı.' } } })).toBe('Teslim kodu hatalı.');
  });
  it('doğrulama hatalarını birleştirir', () => {
    expect(hataMetni({ response: { data: { errors: { Baslik: ['Başlık zorunludur.'], Aciklama: ['Açıklama zorunludur.'] } } } }))
      .toBe('Başlık zorunludur. Açıklama zorunludur.');
  });
  it('ağ hatası', () => expect(hataMetni(new Error('Network'))).toMatch(/Sunucuya ulaşılamadı/));
});

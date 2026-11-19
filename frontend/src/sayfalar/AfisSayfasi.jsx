import { useEffect, useState } from 'react';
import QRCode from 'qrcode';
import { Link } from 'react-router-dom';

/**
 * Yazdırılabilir A4 duyuru afişi (rehber: "QR kodlu duyurular").
 * QR kodu sitenin o an açıldığı adresten üretilir; yayın adresi değişse de afiş doğru adresi gösterir.
 */
export default function AfisSayfasi() {
  const adres = window.location.origin;
  const [svg, setSvg] = useState('');

  useEffect(() => {
    document.title = 'Duyuru afişi · KampüsBul';
    QRCode.toString(adres, { type: 'svg', errorCorrectionLevel: 'M', margin: 1, color: { dark: '#000000', light: '#ffffff' } })
      .then(setSvg)
      .catch(() => setSvg(''));
  }, [adres]);

  return (
    <>
      <div className="afis-araclari d-print-none mb-3 d-flex flex-wrap gap-2 align-items-center">
        <Link to="/yonetici">← Yönetici paneli</Link>
        <button type="button" className="btn btn-primary" onClick={() => window.print()}>Yazdır / PDF olarak kaydet</button>
        <span className="small text-body-secondary">QR kodu bu adresi açar: <strong>{adres}</strong></span>
      </div>

      <article className="afis" aria-label="KampüsBul duyuru afişi">
        <p className="afis-ust">Selçuk Üniversitesi Teknoloji Fakültesi öğrencilerine</p>
        <h1 className="afis-baslik">Kampüste bir şey mi kaybettin?<br />Bir şey mi buldun?</h1>
        <p className="afis-marka">KampüsBul</p>
        <ul className="afis-adimlar">
          <li><strong>İlan ver:</strong> kaybettiğin ya da bulduğun eşyayı birkaç adımda kaydet.</li>
          <li><strong>Eşleşme:</strong> aynı kategori, aynı yer ve yakın tarihli ilanları biz eşleştirir; e-postayla haber veririz.</li>
          <li><strong>Güvenli teslim:</strong> sahiplik gizli ayrıntıyla doğrulanır, teslim tek kullanımlık kodla yapılır. Telefon numarası paylaşmazsın.</li>
        </ul>
        <div className="afis-qr" role="img" aria-label={`KampüsBul adresine giden QR kod: ${adres}`}
          dangerouslySetInnerHTML={{ __html: svg }} />
        <p className="afis-adres">{adres.replace(/^https?:\/\//, '')}</p>
        <p className="afis-not">
          Yalnızca <strong>@ogr.selcuk.edu.tr</strong> e-postasıyla kayıt olunur. Uygulama indirmen gerekmez.
        </p>
        <p className="afis-alt">
          KampüsBul resmî bir Selçuk Üniversitesi hizmeti değildir; Topluma Hizmet Uygulamaları dersi kapsamında geliştirilen bir öğrenci projesidir.
        </p>
      </article>
    </>
  );
}

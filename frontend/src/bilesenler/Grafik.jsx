import { useEffect, useRef } from 'react';
import {
  BarController, BarElement, CategoryScale, Chart, Legend, LinearScale, LineController, LineElement, PointElement, Tooltip
} from 'chart.js';

Chart.register(BarController, BarElement, CategoryScale, LinearScale, LineController, LineElement, PointElement, Tooltip, Legend);

// Doğrulanmış kategorik palet (sabit sıra; renk varlığa bağlıdır, sıralamaya değil).
export const SERI_RENKLERI = ['#24407a', '#c8963e', '#1f6b4a'];
const METIN = '#1c2a4a';
const IKINCIL = '#5b6580';
const IZGARA = 'rgba(36, 64, 122, 0.09)';

Chart.defaults.font.family = '\'Inter Variable\', system-ui, -apple-system, \'Segoe UI\', Roboto, sans-serif';
Chart.defaults.color = IKINCIL;

/**
 * Chart.js sarmalayıcı. Erişilebilirlik: tuval role="img" + açıklayıcı etiket taşır;
 * aynı veri her zaman bir tablo olarak da sunulur (renk tek başına bilgi taşımaz).
 *
 * @param tip 'bar' (yatay, tek seri) | 'line' (zaman serisi, ≤ 3 seri)
 * @param etiketler x ekseni / kategori adları
 * @param seriler [{ ad, degerler }]
 */
export default function Grafik({ baslik, aciklama, tip, etiketler, seriler }) {
  const tuval = useRef(null);

  useEffect(() => {
    if (!tuval.current) return undefined;
    const yatay = tip === 'bar';
    const coklu = seriler.length > 1;
    const grafik = new Chart(tuval.current, {
      type: tip,
      data: {
        // Uzun etiketler ("Teknoloji Fakültesi – Kantin") dar ekranda kesilmesin: " – " işaretinden iki satıra böl.
        labels: yatay ? etiketler.map((e) => (e.includes(' – ') ? e.split(' – ') : e)) : etiketler,
        datasets: seriler.map((s, i) => ({
          label: s.ad,
          data: s.degerler,
          backgroundColor: SERI_RENKLERI[i],
          borderColor: SERI_RENKLERI[i],
          borderWidth: tip === 'line' ? 2 : 0,
          borderRadius: tip === 'bar' ? 6 : 0,
          borderSkipped: 'start',
          maxBarThickness: 22,
          pointRadius: 4,
          pointHoverRadius: 6,
          pointBorderColor: '#fff',
          pointBorderWidth: 2,
          tension: 0
        }))
      },
      options: {
        indexAxis: yatay ? 'y' : 'x',
        maintainAspectRatio: false,
        animation: window.matchMedia?.('(prefers-reduced-motion: reduce)').matches ? false : { duration: 300 },
        interaction: tip === 'line' ? { mode: 'index', intersect: false } : { mode: 'nearest', intersect: false, axis: yatay ? 'y' : 'x' },
        plugins: {
          legend: { display: coklu, position: 'top', align: 'start', labels: { color: METIN, boxWidth: 12, boxHeight: 12, useBorderRadius: true, borderRadius: 2 } },
          tooltip: { backgroundColor: '#fff', titleColor: METIN, bodyColor: METIN, borderColor: '#e6dfcf', borderWidth: 1, padding: 10, boxPadding: 4 }
        },
        scales: {
          x: {
            beginAtZero: true,
            grid: { display: !yatay ? false : true, color: IZGARA, drawTicks: false },
            border: { display: false },
            ticks: { precision: 0, color: IKINCIL }
          },
          y: {
            beginAtZero: true,
            grid: { display: yatay ? false : true, color: IZGARA, drawTicks: false },
            border: { display: false },
            ticks: { precision: 0, color: IKINCIL }
          }
        }
      }
    });
    return () => grafik.destroy();
  }, [tip, etiketler, seriler]);

  const yukseklik = tip === 'bar' ? Math.max(160, etiketler.length * 44 + 40) : 280;
  const ozet = `${baslik}. ${aciklama ?? ''} Ayrıntılar aşağıdaki tabloda.`;

  return (
    <figure className="card card-body h-100 mb-0">
      <figcaption className="h6 mb-1">{baslik}</figcaption>
      {aciklama && <p className="small text-body-secondary mb-2">{aciklama}</p>}
      {etiketler.length === 0 ? (
        <p className="text-body-secondary small my-4">Henüz veri yok.</p>
      ) : (
        <>
          <div className="grafik-kutusu" style={{ height: yukseklik }}>
            <canvas ref={tuval} role="img" aria-label={ozet} />
          </div>
          <details className="mt-2">
            <summary className="small">Tablo olarak göster</summary>
            <div className="table-responsive">
              <table className="table table-sm small mb-0 mt-2">
                <caption className="visually-hidden">{baslik}</caption>
                <thead>
                  <tr><th scope="col">{tip === 'line' ? 'Ay' : 'Etiket'}</th>{seriler.map((s) => <th key={s.ad} scope="col" className="text-end">{s.ad}</th>)}</tr>
                </thead>
                <tbody>
                  {etiketler.map((e, i) => (
                    <tr key={e}><th scope="row" className="fw-normal">{e}</th>{seriler.map((s) => <td key={s.ad} className="text-end">{s.degerler[i]}</td>)}</tr>
                  ))}
                </tbody>
              </table>
            </div>
          </details>
        </>
      )}
    </figure>
  );
}

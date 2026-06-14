import { useEffect, useState } from 'react';
import { api, apiError } from '../api/client';
import type { DashboardSummary, LowStockAlert } from '../api/types';

const stats: { key: keyof DashboardSummary; label: string }[] = [
  { key: 'itemCount', label: 'کالاها' },
  { key: 'assetCount', label: 'دارایی‌ها' },
  { key: 'assignedAssetCount', label: 'تخصیص‌یافته' },
  { key: 'warehouseCount', label: 'انبارها' },
  { key: 'employeeCount', label: 'کارکنان' },
  { key: 'pendingApprovals', label: 'تأییدهای معلق' },
  { key: 'lowStockCount', label: 'کسری موجودی' },
];

export default function Dashboard() {
  const [summary, setSummary] = useState<DashboardSummary | null>(null);
  const [low, setLow] = useState<LowStockAlert[]>([]);
  const [error, setError] = useState('');

  useEffect(() => {
    Promise.all([api.get<DashboardSummary>('/org/dashboard'), api.get<LowStockAlert[]>('/inventory/low-stock')])
      .then(([s, l]) => { setSummary(s.data); setLow(l.data); })
      .catch((e) => setError(apiError(e)));
  }, []);

  return (
    <div>
      <h1 className="page-title">داشبورد</h1>
      {error && <p className="error">{error}</p>}
      <div className="grid cols-4">
        {summary && stats.map((s) => (
          <div className="card stat" key={s.key}>
            <span className="value">{summary[s.key]}</span>
            <span className="label">{s.label}</span>
          </div>
        ))}
      </div>

      <h2 style={{ marginTop: 28 }}>هشدار کسری موجودی</h2>
      <div className="card table-scroll">
        <table>
          <thead><tr><th>کد</th><th>کالا</th><th>موجودی</th><th>نقطه سفارش</th><th>حداقل</th></tr></thead>
          <tbody>
            {low.length === 0 && <tr><td colSpan={5} className="muted">موردی یافت نشد.</td></tr>}
            {low.map((a) => (
              <tr key={a.itemId}>
                <td>{a.sku}</td><td>{a.itemName}</td>
                <td><span className="badge red">{a.totalStock}</span></td>
                <td>{a.reorderPoint}</td><td>{a.minimumStock}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

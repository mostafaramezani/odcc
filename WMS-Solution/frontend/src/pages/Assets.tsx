import { useEffect, useState } from 'react';
import { api, apiError } from '../api/client';
import type { AssetInstance, AssetState, Employee, Item, Paged } from '../api/types';

const stateLabels: Record<AssetState, { text: string; cls: string }> = {
  1: { text: 'در انبار', cls: 'blue' },
  2: { text: 'تخصیص‌یافته', cls: 'green' },
  3: { text: 'بازگشتی', cls: 'amber' },
  4: { text: 'مفقود', cls: 'red' },
  5: { text: 'اسقاط', cls: 'red' },
};

export default function Assets() {
  const [assets, setAssets] = useState<AssetInstance[]>([]);
  const [assetItems, setAssetItems] = useState<Item[]>([]);
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [form, setForm] = useState({ itemId: '', serialNumber: '', assetTag: '' });
  const [error, setError] = useState('');
  const [msg, setMsg] = useState('');

  const load = () => api.get<Paged<AssetInstance>>('/assets', { params: { pageSize: 200 } }).then((r) => setAssets(r.data.items));

  useEffect(() => {
    load();
    api.get<Paged<Item>>('/items', { params: { pageSize: 200 } }).then((r) => setAssetItems(r.data.items.filter((i) => i.itemType === 2)));
    api.get<Employee[]>('/org/employees').then((r) => setEmployees(r.data));
  }, []);

  const create = async (e: React.FormEvent) => {
    e.preventDefault(); setError(''); setMsg('');
    try {
      await api.post('/assets', { itemId: form.itemId, serialNumber: form.serialNumber, assetTag: form.assetTag || null });
      setForm({ itemId: '', serialNumber: '', assetTag: '' }); setMsg('دارایی ثبت شد.'); load();
    } catch (err) { setError(apiError(err)); }
  };

  const assign = async (a: AssetInstance) => {
    const empId = prompt('شناسه کارمند برای تخصیص:\n' + employees.map((e) => `${e.fullName} = ${e.id}`).join('\n'));
    if (!empId) return;
    try { await api.post('/assets/assign', { assetInstanceId: a.id, employeeId: empId }); load(); }
    catch (err) { alert(apiError(err)); }
  };

  const ret = async (a: AssetInstance) => {
    try { await api.post('/assets/return', { assetInstanceId: a.id }); load(); }
    catch (err) { alert(apiError(err)); }
  };

  return (
    <div>
      <h1 className="page-title">دارایی‌ها</h1>
      <form className="card" onSubmit={create} style={{ marginBottom: 16 }}>
        <div className="grid cols-2">
          <div className="field"><label>کالای دارایی</label>
            <select className="input" value={form.itemId} onChange={(e) => setForm({ ...form, itemId: e.target.value })} required>
              <option value="">انتخاب…</option>
              {assetItems.map((i) => <option key={i.id} value={i.id}>{i.sku} — {i.name}</option>)}
            </select>
          </div>
          <div className="field"><label>شماره سریال</label><input className="input" value={form.serialNumber} onChange={(e) => setForm({ ...form, serialNumber: e.target.value })} required /></div>
          <div className="field"><label>برچسب دارایی (اختیاری)</label><input className="input" value={form.assetTag} onChange={(e) => setForm({ ...form, assetTag: e.target.value })} /></div>
        </div>
        {error && <p className="error">{error}</p>}
        {msg && <p className="badge green">{msg}</p>}
        <button className="btn">ثبت دارایی</button>
      </form>

      <div className="card table-scroll">
        <table>
          <thead><tr><th>سریال</th><th>برچسب</th><th>کالا</th><th>وضعیت</th><th>تخصیص</th><th></th></tr></thead>
          <tbody>
            {assets.map((a) => (
              <tr key={a.id}>
                <td>{a.serialNumber}</td><td>{a.assetTag}</td><td>{a.itemName}</td>
                <td><span className={`badge ${stateLabels[a.state].cls}`}>{stateLabels[a.state].text}</span></td>
                <td>{a.assignedEmployeeName ?? '—'}</td>
                <td className="row">
                  {a.state !== 2 && <button className="btn sm" onClick={() => assign(a)}>تخصیص</button>}
                  {a.state === 2 && <button className="btn sm secondary" onClick={() => ret(a)}>بازگشت</button>}
                </td>
              </tr>
            ))}
            {assets.length === 0 && <tr><td colSpan={6} className="muted">دارایی‌ای ثبت نشده.</td></tr>}
          </tbody>
        </table>
      </div>
    </div>
  );
}

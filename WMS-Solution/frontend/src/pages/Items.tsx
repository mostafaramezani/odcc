import { useEffect, useState } from 'react';
import { api, apiError } from '../api/client';
import type { Item, ItemType, Paged } from '../api/types';

const emptyForm = { sku: '', name: '', description: '', itemType: 1 as ItemType, unit: 'EA', reorderPoint: 0, minimumStock: 0 };

export default function Items() {
  const [items, setItems] = useState<Item[]>([]);
  const [search, setSearch] = useState('');
  const [form, setForm] = useState(emptyForm);
  const [showForm, setShowForm] = useState(false);
  const [error, setError] = useState('');

  const load = () => api.get<Paged<Item>>('/items', { params: { search, pageSize: 100 } })
    .then((r) => setItems(r.data.items)).catch((e) => setError(apiError(e)));

  useEffect(() => { load(); /* eslint-disable-next-line */ }, []);

  const create = async (e: React.FormEvent) => {
    e.preventDefault(); setError('');
    try {
      await api.post('/items', { ...form, reorderPoint: Number(form.reorderPoint), minimumStock: Number(form.minimumStock) });
      setForm(emptyForm); setShowForm(false); load();
    } catch (err) { setError(apiError(err)); }
  };

  return (
    <div>
      <div className="row" style={{ justifyContent: 'space-between' }}>
        <h1 className="page-title">کالاها</h1>
        <button className="btn" onClick={() => setShowForm((s) => !s)}>{showForm ? 'بستن' : '+ کالای جدید'}</button>
      </div>

      {showForm && (
        <form className="card" onSubmit={create} style={{ marginBottom: 16 }}>
          <div className="grid cols-2">
            <div className="field"><label>کد کالا (SKU)</label><input className="input" value={form.sku} onChange={(e) => setForm({ ...form, sku: e.target.value })} required /></div>
            <div className="field"><label>نام</label><input className="input" value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} required /></div>
            <div className="field"><label>نوع</label>
              <select className="input" value={form.itemType} onChange={(e) => setForm({ ...form, itemType: Number(e.target.value) as ItemType })}>
                <option value={1}>مصرفی</option><option value={2}>دارایی (سریالی)</option>
              </select>
            </div>
            <div className="field"><label>واحد</label><input className="input" value={form.unit} onChange={(e) => setForm({ ...form, unit: e.target.value })} /></div>
            <div className="field"><label>نقطه سفارش</label><input className="input" type="number" value={form.reorderPoint} onChange={(e) => setForm({ ...form, reorderPoint: Number(e.target.value) })} /></div>
            <div className="field"><label>حداقل موجودی</label><input className="input" type="number" value={form.minimumStock} onChange={(e) => setForm({ ...form, minimumStock: Number(e.target.value) })} /></div>
          </div>
          {error && <p className="error">{error}</p>}
          <button className="btn">ثبت</button>
        </form>
      )}

      <div className="row" style={{ marginBottom: 12 }}>
        <input className="input" placeholder="جستجو…" value={search} onChange={(e) => setSearch(e.target.value)} style={{ maxWidth: 280 }} />
        <button className="btn secondary" onClick={load}>جستجو</button>
      </div>

      <div className="card table-scroll">
        <table>
          <thead><tr><th>SKU</th><th>نام</th><th>نوع</th><th>موجودی</th><th>نقطه سفارش</th><th>وضعیت</th></tr></thead>
          <tbody>
            {items.map((i) => (
              <tr key={i.id}>
                <td>{i.sku}</td><td>{i.name}</td>
                <td>{i.itemType === 2 ? 'دارایی' : 'مصرفی'}</td>
                <td>{i.totalStock}</td><td>{i.reorderPoint}</td>
                <td>{i.isBelowReorder ? <span className="badge red">کسری</span> : <span className="badge green">کافی</span>}</td>
              </tr>
            ))}
            {items.length === 0 && <tr><td colSpan={6} className="muted">کالایی یافت نشد.</td></tr>}
          </tbody>
        </table>
      </div>
    </div>
  );
}

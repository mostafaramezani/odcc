import { useEffect, useState } from 'react';
import { api, apiError } from '../api/client';
import type { Item, Paged, StockLevel, Warehouse } from '../api/types';

export default function Inventory() {
  const [items, setItems] = useState<Item[]>([]);
  const [warehouses, setWarehouses] = useState<Warehouse[]>([]);
  const [levels, setLevels] = useState<StockLevel[]>([]);
  const [mode, setMode] = useState<'receive' | 'issue' | 'transfer'>('receive');
  const [itemId, setItemId] = useState('');
  const [warehouseId, setWarehouseId] = useState('');
  const [toWarehouseId, setToWarehouseId] = useState('');
  const [quantity, setQuantity] = useState(1);
  const [msg, setMsg] = useState('');
  const [error, setError] = useState('');

  const loadLevels = () => api.get<StockLevel[]>('/inventory/stock-levels').then((r) => setLevels(r.data));

  useEffect(() => {
    api.get<Paged<Item>>('/items', { params: { pageSize: 200 } }).then((r) => setItems(r.data.items));
    api.get<Warehouse[]>('/org/warehouses').then((r) => setWarehouses(r.data));
    loadLevels();
  }, []);

  const submit = async (e: React.FormEvent) => {
    e.preventDefault(); setError(''); setMsg('');
    try {
      if (mode === 'receive') await api.post('/inventory/receive', { itemId, warehouseId, quantity: Number(quantity) });
      else if (mode === 'issue') await api.post('/inventory/issue', { itemId, warehouseId, quantity: Number(quantity) });
      else await api.post('/inventory/transfer', { itemId, fromWarehouseId: warehouseId, toWarehouseId, quantity: Number(quantity) });
      setMsg('عملیات با موفقیت ثبت شد.');
      loadLevels();
    } catch (err) { setError(apiError(err)); }
  };

  return (
    <div>
      <h1 className="page-title">مدیریت موجودی</h1>
      <div className="grid cols-2">
        <form className="card" onSubmit={submit}>
          <div className="row" style={{ marginBottom: 12 }}>
            {(['receive', 'issue', 'transfer'] as const).map((m) => (
              <button type="button" key={m} className={`btn sm ${mode === m ? '' : 'secondary'}`} onClick={() => setMode(m)}>
                {m === 'receive' ? 'دریافت' : m === 'issue' ? 'صدور' : 'انتقال'}
              </button>
            ))}
          </div>
          <div className="field"><label>کالا</label>
            <select className="input" value={itemId} onChange={(e) => setItemId(e.target.value)} required>
              <option value="">انتخاب…</option>
              {items.map((i) => <option key={i.id} value={i.id}>{i.sku} — {i.name}</option>)}
            </select>
          </div>
          <div className="field"><label>{mode === 'transfer' ? 'انبار مبدأ' : 'انبار'}</label>
            <select className="input" value={warehouseId} onChange={(e) => setWarehouseId(e.target.value)} required>
              <option value="">انتخاب…</option>
              {warehouses.map((w) => <option key={w.id} value={w.id}>{w.name}</option>)}
            </select>
          </div>
          {mode === 'transfer' && (
            <div className="field"><label>انبار مقصد</label>
              <select className="input" value={toWarehouseId} onChange={(e) => setToWarehouseId(e.target.value)} required>
                <option value="">انتخاب…</option>
                {warehouses.map((w) => <option key={w.id} value={w.id}>{w.name}</option>)}
              </select>
            </div>
          )}
          <div className="field"><label>تعداد</label>
            <input className="input" type="number" min={1} value={quantity} onChange={(e) => setQuantity(Number(e.target.value))} required />
          </div>
          {error && <p className="error">{error}</p>}
          {msg && <p className="badge green">{msg}</p>}
          <button className="btn">ثبت عملیات</button>
        </form>

        <div className="card table-scroll">
          <h3 style={{ marginTop: 0 }}>سطوح موجودی</h3>
          <table>
            <thead><tr><th>کالا</th><th>انبار</th><th>تعداد</th></tr></thead>
            <tbody>
              {levels.map((l, idx) => (
                <tr key={idx}><td>{l.itemName}</td><td>{l.warehouseName}</td><td>{l.quantity}</td></tr>
              ))}
              {levels.length === 0 && <tr><td colSpan={3} className="muted">موجودی‌ای ثبت نشده.</td></tr>}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}

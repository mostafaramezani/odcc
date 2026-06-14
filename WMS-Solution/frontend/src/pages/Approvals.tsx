import { useEffect, useState } from 'react';
import { api, apiError } from '../api/client';
import { useAuth } from '../context/AuthContext';
import type { ApprovalRequest, ApprovalStatus, Item, Paged, Warehouse } from '../api/types';

const statusLabels: Record<ApprovalStatus, { text: string; cls: string }> = {
  1: { text: 'معلق', cls: 'amber' },
  2: { text: 'تأییدشده', cls: 'blue' },
  3: { text: 'ردشده', cls: 'red' },
  4: { text: 'اجراشده', cls: 'green' },
  5: { text: 'لغوشده', cls: 'red' },
};

export default function Approvals() {
  const { hasRole } = useAuth();
  const [list, setList] = useState<ApprovalRequest[]>([]);
  const [items, setItems] = useState<Item[]>([]);
  const [warehouses, setWarehouses] = useState<Warehouse[]>([]);
  const [form, setForm] = useState({ itemId: '', warehouseId: '', quantity: 1, justification: '' });
  const [error, setError] = useState('');

  const load = () => api.get<Paged<ApprovalRequest>>('/approvals', { params: { pageSize: 100 } }).then((r) => setList(r.data.items));

  useEffect(() => {
    load();
    api.get<Paged<Item>>('/items', { params: { pageSize: 200 } }).then((r) => setItems(r.data.items));
    api.get<Warehouse[]>('/org/warehouses').then((r) => setWarehouses(r.data));
  }, []);

  const createRequest = async (e: React.FormEvent) => {
    e.preventDefault(); setError('');
    try {
      await api.post('/approvals/issue-request', { ...form, quantity: Number(form.quantity) });
      setForm({ itemId: '', warehouseId: '', quantity: 1, justification: '' }); load();
    } catch (err) { setError(apiError(err)); }
  };

  const decide = async (id: string, action: 'approve' | 'reject') => {
    try { await api.post(`/approvals/${id}/${action}`, { comment: '' }); load(); }
    catch (err) { alert(apiError(err)); }
  };

  return (
    <div>
      <h1 className="page-title">درخواست‌های تأیید</h1>
      <form className="card" onSubmit={createRequest} style={{ marginBottom: 16 }}>
        <h3 style={{ marginTop: 0 }}>درخواست صدور کالا</h3>
        <div className="grid cols-2">
          <div className="field"><label>کالا</label>
            <select className="input" value={form.itemId} onChange={(e) => setForm({ ...form, itemId: e.target.value })} required>
              <option value="">انتخاب…</option>
              {items.map((i) => <option key={i.id} value={i.id}>{i.sku} — {i.name}</option>)}
            </select>
          </div>
          <div className="field"><label>انبار</label>
            <select className="input" value={form.warehouseId} onChange={(e) => setForm({ ...form, warehouseId: e.target.value })} required>
              <option value="">انتخاب…</option>
              {warehouses.map((w) => <option key={w.id} value={w.id}>{w.name}</option>)}
            </select>
          </div>
          <div className="field"><label>تعداد</label><input className="input" type="number" min={1} value={form.quantity} onChange={(e) => setForm({ ...form, quantity: Number(e.target.value) })} /></div>
          <div className="field"><label>توضیح</label><input className="input" value={form.justification} onChange={(e) => setForm({ ...form, justification: e.target.value })} /></div>
        </div>
        {error && <p className="error">{error}</p>}
        <button className="btn">ثبت درخواست</button>
      </form>

      <div className="card table-scroll">
        <table>
          <thead><tr><th>شماره</th><th>نوع</th><th>تعداد</th><th>وضعیت</th><th>تاریخ</th><th></th></tr></thead>
          <tbody>
            {list.map((r) => (
              <tr key={r.id}>
                <td>{r.requestNumber}</td>
                <td>{r.type === 1 ? 'صدور کالا' : 'تخصیص دارایی'}</td>
                <td>{r.quantity ?? '—'}</td>
                <td><span className={`badge ${statusLabels[r.status].cls}`}>{statusLabels[r.status].text}</span></td>
                <td className="muted">{new Date(r.createdAtUtc).toLocaleString('fa-IR')}</td>
                <td className="row">
                  {r.status === 1 && hasRole('Admin', 'Approver') && (
                    <>
                      <button className="btn sm" onClick={() => decide(r.id, 'approve')}>تأیید</button>
                      <button className="btn sm danger" onClick={() => decide(r.id, 'reject')}>رد</button>
                    </>
                  )}
                </td>
              </tr>
            ))}
            {list.length === 0 && <tr><td colSpan={6} className="muted">درخواستی ثبت نشده.</td></tr>}
          </tbody>
        </table>
      </div>
    </div>
  );
}

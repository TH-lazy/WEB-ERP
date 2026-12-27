import { useCallback, useEffect, useState } from 'react';
import { CalendarClock, CheckCircle2, LogIn, LogOut, Plus, RefreshCw, ShieldAlert } from 'lucide-react';
import { v17Service } from '../../../services/v17Service';
import { iamAdminService } from '../../../services/iamAdminService';
import { useTenantAuth } from '../../../context/TenantAuthContext';

export default function StaffShiftsAttendancePage() {
  const { adminUser } = useTenantAuth();
  const [shifts, setShifts] = useState([]);
  const [logs, setLogs] = useState([]);
  const [employees, setEmployees] = useState([]);
  const [form, setForm] = useState({
    targetUserId: adminUser?.userId || '',
    username: adminUser?.username || '',
    shiftDate: new Date().toISOString().slice(0, 10),
    shiftCode: 'MORNING',
    startTime: '08:00',
    endTime: '17:00',
    notes: '',
  });
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');

  const loadAll = useCallback(async () => {
    setError('');
    try {
      const [sRes, aRes, usersRes] = await Promise.all([
        v17Service.getStaffShifts(),
        v17Service.getAttendanceLogs(1, 25),
        iamAdminService.getUsers().catch(() => []),
      ]);
      setShifts(Array.isArray(sRes?.data) ? sRes.data : []);
      setLogs(aRes?.data?.items || aRes?.data?.Items || []);
      const userList = Array.isArray(usersRes) ? usersRes : (usersRes?.items || usersRes?.Items || []);
      setEmployees(userList);
      if (userList.length > 0 && !form.targetUserId) {
        const first = userList[0];
        setForm((prev) => ({
          ...prev,
          targetUserId: first.userId || first.UserId || '',
          username: first.username || first.Username || '',
        }));
      }
    } catch (err) {
      setError(err?.message || 'Không thể tải lịch xếp ca & chấm công.');
    }
  }, [form.targetUserId]);

  useEffect(() => {
    const t = setTimeout(() => { loadAll(); }, 0);
    return () => clearTimeout(t);
  }, [loadAll]);

  const handleEmployeeChange = (selectedId) => {
    const emp = employees.find((u) => String(u.userId || u.UserId) === String(selectedId));
    setForm((prev) => ({
      ...prev,
      targetUserId: selectedId,
      username: emp ? (emp.username || emp.Username || prev.username) : prev.username,
    }));
  };

  const handleSchedule = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    if (!form.targetUserId) {
      setError('Vui lòng chọn nhân viên để xếp ca.');
      return;
    }
    try {
      await v17Service.upsertStaffShift({
        userId: form.targetUserId,
        username: form.username,
        shiftDate: form.shiftDate,
        shiftCode: form.shiftCode,
        startTime: form.startTime,
        endTime: form.endTime,
        notes: form.notes,
      });
      setNotice(`Đã xếp ca ${form.shiftCode} cho ${form.username} ngày ${form.shiftDate}.`);
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Xếp ca thất bại.');
    }
  };

  const handleCheckIn = async () => {
    setError('');
    setNotice('');
    try {
      await v17Service.attendanceCheckIn({ branchCode: 'HQ', notes: 'Chấm công vào ca trên Admin Portal' });
      setNotice('Đã chấm công VÀO CA thành công.');
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Chấm công vào ca thất bại.');
    }
  };

  const handleCheckOut = async () => {
    setError('');
    setNotice('');
    try {
      await v17Service.attendanceCheckOut({ notes: 'Chấm công ra ca trên Admin Portal' });
      setNotice('Đã chấm công RA CA thành công.');
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Chấm công ra ca thất bại.');
    }
  };

  return (
    <div className="page-container" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 8 }}>
        <div>
          <h1 style={{ margin: 0, display: 'flex', alignItems: 'center', gap: 8 }}>
            <CalendarClock size={22} /> Xếp ca Nhân viên & Chấm công (HRM Lite)
          </h1>
          <p className="text-muted" style={{ margin: '0.25rem 0 0' }}>
            Quản lý lịch làm việc theo ca (Sáng/Chiều/Tối) và chấm công Check-in / Check-out tính số phút làm việc thực tế.
          </p>
        </div>
        <div style={{ display: 'flex', gap: 8 }}>
          <button type="button" className="btn-primary" onClick={handleCheckIn}><LogIn size={15} /> Chấm công Vào ca</button>
          <button type="button" className="btn-secondary" onClick={handleCheckOut}><LogOut size={15} /> Chấm công Ra ca</button>
          <button type="button" className="btn-secondary" onClick={loadAll}><RefreshCw size={15} /></button>
        </div>
      </div>

      {error && <div className="alert alert-danger"><ShieldAlert size={16} /> {error}</div>}
      {notice && <div className="alert alert-success"><CheckCircle2 size={16} /> {notice}</div>}

      <form className="card" onSubmit={handleSchedule} style={{ padding: '1rem', display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(160px, 1fr))', gap: '0.75rem', alignItems: 'end' }}>
        <div className="input-field">
          <label>Nhân viên *</label>
          {employees.length > 0 ? (
            <select required value={form.targetUserId} onChange={(e) => handleEmployeeChange(e.target.value)}>
              <option value="">-- Chọn nhân viên --</option>
              {employees.map((u) => {
                const uid = u.userId || u.UserId;
                const uname = u.username || u.Username;
                const fullName = u.fullName || u.FullName;
                return (
                  <option key={uid} value={uid}>
                    {fullName ? `${fullName} (${uname})` : uname}
                  </option>
                );
              })}
            </select>
          ) : (
            <input required value={form.username} onChange={(e) => setForm({ ...form, username: e.target.value })} />
          )}
        </div>
        <div className="input-field"><label>Ngày trực *</label><input type="date" required value={form.shiftDate} onChange={(e) => setForm({ ...form, shiftDate: e.target.value })} /></div>
        <div className="input-field"><label>Ca làm việc</label>
          <select value={form.shiftCode} onChange={(e) => setForm({ ...form, shiftCode: e.target.value })}>
            <option value="MORNING">Ca Sáng</option>
            <option value="AFTERNOON">Ca Chiều</option>
            <option value="EVENING">Ca Tối</option>
            <option value="FULL">Cả ngày</option>
          </select>
        </div>
        <div className="input-field"><label>Giờ bắt đầu</label><input value={form.startTime} onChange={(e) => setForm({ ...form, startTime: e.target.value })} /></div>
        <div className="input-field"><label>Giờ kết thúc</label><input value={form.endTime} onChange={(e) => setForm({ ...form, endTime: e.target.value })} /></div>
        <button type="submit" className="btn-primary"><Plus size={15} /> Xếp ca</button>
      </form>

      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(360px, 1fr))', gap: '1rem' }}>
        <div className="card" style={{ padding: '1rem', overflowX: 'auto' }}>
          <h3 style={{ margin: '0 0 0.75rem' }}>Lịch phân ca ({shifts.length})</h3>
          <table className="data-table">
            <thead><tr><th>Nhân viên</th><th>Ngày</th><th>Ca</th><th>Khung giờ</th></tr></thead>
            <tbody>
              {shifts.map((s) => (
                <tr key={s.StaffShiftId || s.staffShiftId}>
                  <td><strong>{s.Username || s.username}</strong></td>
                  <td>{String(s.ShiftDate || s.shiftDate || '').slice(0, 10)}</td>
                  <td><span className="badge badge-info">{s.ShiftCode || s.shiftCode}</span></td>
                  <td>{s.StartTime || s.startTime} – {s.EndTime || s.endTime}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <div className="card" style={{ padding: '1rem', overflowX: 'auto' }}>
          <h3 style={{ margin: '0 0 0.75rem' }}>Nhật ký chấm công ({logs.length})</h3>
          <table className="data-table">
            <thead><tr><th>Nhân viên</th><th>Vào ca</th><th>Ra ca</th><th className="num-cell">Số phút</th><th>Trạng thái</th></tr></thead>
            <tbody>
              {logs.map((l) => (
                <tr key={l.AttendanceId || l.attendanceId}>
                  <td><strong>{l.Username || l.username}</strong></td>
                  <td style={{ fontSize: '0.78rem' }}>{String(l.CheckInAtUtc || l.checkInAtUtc || '').slice(0, 19).replace('T', ' ')}</td>
                  <td style={{ fontSize: '0.78rem' }}>{l.CheckOutAtUtc || l.checkOutAtUtc ? String(l.CheckOutAtUtc || l.checkOutAtUtc).slice(0, 19).replace('T', ' ') : '—'}</td>
                  <td className="num-cell">{l.WorkedMinutes ?? l.workedMinutes ?? 0}p</td>
                  <td><span className={`badge ${(l.Status || l.status) === 'CHECKED_OUT' ? 'badge-success' : 'badge-warning'}`}>{l.Status || l.status}</span></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}

import { useEffect, useId, useRef, useState } from 'react';
import { Camera, CheckCircle2, FileImage, Keyboard, QrCode, ShieldCheck, X } from 'lucide-react';
import { Html5Qrcode } from 'html5-qrcode';
import { parseVietnameseCccdQr } from '../../utils/cccdQrParser';
import { playScanErrorBuzz, playScanSuccessBeep } from '../../utils/posAudioFeedback';

/**
 * Modal quét mã QR CCCD gắn chip Việt Nam — 100% cục bộ tại trình duyệt (IMP-UX-004, AC-P07).
 * - Hỗ trợ Webcam / Camera điện thoại (html5-qrcode) + Chọn camera trước/sau.
 * - Hỗ trợ máy quét 2D USB (Keyboard Wedge) dán chuỗi trực tiếp.
 * - Hỗ trợ chọn ảnh QR cục bộ để giải mã tại trình duyệt (KHÔNG tải ảnh lên máy chủ).
 * - Đảm bảo ngắt hoàn toàn luồng camera (stop + clear) khi quét xong, đóng modal hoặc unmount.
 */
export default function CccdQrScannerModal({ isOpen, onClose, onParsed, audioEnabled = true }) {
  const readerDomId = useId().replace(/:/g, '');
  const scannerRef = useRef(null);
  const runningRef = useRef(false);
  const [mode, setMode] = useState('camera'); // camera | usb | file
  const [cameras, setCameras] = useState([]);
  const [selectedCameraId, setSelectedCameraId] = useState('');
  const [cameraActive, setCameraActive] = useState(false);
  const [usbText, setUsbText] = useState('');
  const [error, setError] = useState('');
  const [status, setStatus] = useState('');

  const isSecureContext =
    typeof window !== 'undefined' &&
    (window.isSecureContext ||
      window.location.hostname === 'localhost' ||
      window.location.hostname === '127.0.0.1');

  const stopCameraSafely = async () => {
    const inst = scannerRef.current;
    if (!inst) return;
    try {
      if (runningRef.current) {
        await inst.stop();
        runningRef.current = false;
      }
    } catch {
      // Ignore already stopped
    }
    try {
      inst.clear();
    } catch {
      // Ignore clear error
    }
    scannerRef.current = null;
    setCameraActive(false);
  };

  useEffect(() => {
    if (!isOpen) {
      stopCameraSafely();
      return undefined;
    }
    setError('');
    setStatus('');
    setUsbText('');

    if (isSecureContext && navigator?.mediaDevices) {
      Html5Qrcode.getCameras()
        .then((list) => {
          setCameras(list || []);
          if (list && list.length > 0) {
            const backCam = list.find((c) => /back|rear|environment/i.test(c.label || ''));
            setSelectedCameraId((backCam || list[0]).id);
          }
        })
        .catch(() => {
          setCameras([]);
        });
    }

    return () => {
      stopCameraSafely();
    };
  }, [isOpen, isSecureContext]);

  const handleDecodedRaw = async (rawText) => {
    const parsed = parseVietnameseCccdQr(rawText);
    if (!parsed.ok) {
      playScanErrorBuzz(audioEnabled);
      setError(parsed.error || 'Mã QR không đúng chuẩn CCCD Việt Nam.');
      return;
    }
    playScanSuccessBeep(audioEnabled);
    setError('');
    setStatus(`Đã đọc CCCD ${parsed.data.identityNo} — ${parsed.data.fullName}`);
    await stopCameraSafely();
    onParsed?.(parsed.data, rawText);
    onClose?.();
  };

  const startCamera = async () => {
    setError('');
    if (!isSecureContext) {
      setError('Trình duyệt yêu cầu kết nối bảo mật HTTPS hoặc localhost để mở Camera. Vui lòng dùng chế độ Máy quét 2D USB hoặc Chọn ảnh cục bộ.');
      return;
    }
    await stopCameraSafely();
    try {
      const scanner = new Html5Qrcode(readerDomId);
      scannerRef.current = scanner;
      const cameraConfig = selectedCameraId
        ? { deviceId: { exact: selectedCameraId } }
        : { facingMode: 'environment' };
      await scanner.start(
        cameraConfig,
        { fps: 10, qrbox: { width: 240, height: 240 } },
        (decodedText) => {
          handleDecodedRaw(decodedText);
        },
        () => {
          // Ignore per-frame scan misses
        }
      );
      runningRef.current = true;
      setCameraActive(true);
      setStatus('Đưa mã QR góc trên bên phải mặt trước CCCD vào khung hình...');
    } catch (err) {
      runningRef.current = false;
      setCameraActive(false);
      setError(
        err?.message?.includes('Permission') || err?.name === 'NotAllowedError'
          ? 'Trình duyệt bị từ chối quyền Camera. Hãy cấp quyền hoặc chuyển sang tab Máy quét 2D USB / Chọn ảnh QR cục bộ.'
          : `Không mở được Camera (${err?.message || 'thiết bị không khả dụng'}). Hãy dùng Máy quét 2D USB hoặc Chọn ảnh QR.`
      );
    }
  };

  const handleFileChange = async (e) => {
    const file = e.target.files?.[0];
    if (!file) return;
    setError('');
    setStatus('Đang giải mã QR cục bộ trên trình duyệt...');
    await stopCameraSafely();
    try {
      const scanner = new Html5Qrcode(readerDomId);
      const decoded = await scanner.scanFile(file, false);
      try {
        scanner.clear();
      } catch {
        // ignore
      }
      await handleDecodedRaw(decoded);
    } catch {
      playScanErrorBuzz(audioEnabled);
      setError('Không đọc được mã QR trong ảnh này. Hãy chọn ảnh rõ nét phần mã QR trên CCCD.');
      setStatus('');
    } finally {
      e.target.value = '';
    }
  };

  const handleUsbSubmit = (e) => {
    e.preventDefault();
    handleDecodedRaw(usbText);
  };

  if (!isOpen) return null;

  return (
    <div
      role="dialog"
      aria-modal="true"
      aria-label="Quét mã QR CCCD gắn chip"
      style={{
        position: 'fixed',
        inset: 0,
        zIndex: 1100,
        background: 'rgba(15, 23, 42, 0.62)',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        padding: '1rem',
      }}
      onClick={(e) => {
        if (e.target === e.currentTarget) {
          stopCameraSafely().then(() => onClose?.());
        }
      }}
    >
      <div
        className="card"
        style={{
          width: '100%',
          maxWidth: 560,
          maxHeight: '92vh',
          overflowY: 'auto',
          padding: '1.25rem',
          borderRadius: 14,
        }}
      >
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.75rem' }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
            <QrCode size={20} />
            <h3 style={{ margin: 0, fontSize: '1.05rem' }}>Quét mã QR CCCD gắn chip (Cục bộ)</h3>
          </div>
          <button
            type="button"
            className="btn-secondary"
            style={{ padding: '0.3rem 0.5rem' }}
            onClick={() => stopCameraSafely().then(() => onClose?.())}
            aria-label="Đóng cửa sổ quét QR"
          >
            <X size={16} />
          </button>
        </div>

        <div
          style={{
            display: 'flex',
            alignItems: 'center',
            gap: 8,
            padding: '0.55rem 0.75rem',
            borderRadius: 8,
            background: 'rgba(16, 185, 129, 0.1)',
            border: '1px solid rgba(16, 185, 129, 0.3)',
            fontSize: '0.8rem',
            marginBottom: '0.85rem',
          }}
        >
          <ShieldCheck size={16} style={{ flexShrink: 0, color: '#059669' }} />
          <span>
            Giải mã 100% cục bộ trên trình duyệt — <strong>KHÔNG</strong> tải ảnh CCCD lên máy chủ (Tuân thủ NĐ 13/2023/NĐ-CP).
          </span>
        </div>

        <div style={{ display: 'flex', gap: 6, marginBottom: '0.85rem', flexWrap: 'wrap' }}>
          <button
            type="button"
            className={mode === 'camera' ? 'btn-primary' : 'btn-secondary'}
            onClick={() => { setMode('camera'); setError(''); }}
            style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.84rem' }}
          >
            <Camera size={15} /> Camera / Webcam
          </button>
          <button
            type="button"
            className={mode === 'usb' ? 'btn-primary' : 'btn-secondary'}
            onClick={() => { stopCameraSafely(); setMode('usb'); setError(''); }}
            style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.84rem' }}
          >
            <Keyboard size={15} /> Máy quét 2D USB / Dán chuỗi
          </button>
          <button
            type="button"
            className={mode === 'file' ? 'btn-primary' : 'btn-secondary'}
            onClick={() => { stopCameraSafely(); setMode('file'); setError(''); }}
            style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.84rem' }}
          >
            <FileImage size={15} /> Chọn ảnh QR cục bộ
          </button>
        </div>

        {/* Hidden/visible DOM mount for Html5Qrcode */}
        <div
          id={readerDomId}
          style={{
            width: '100%',
            minHeight: mode === 'camera' && cameraActive ? 260 : 0,
            display: mode === 'camera' ? 'block' : 'none',
            borderRadius: 10,
            overflow: 'hidden',
            background: cameraActive ? '#0f172a' : 'transparent',
            marginBottom: mode === 'camera' ? '0.75rem' : 0,
          }}
        />

        {mode === 'camera' && (
          <div style={{ display: 'flex', flexDirection: 'column', gap: '0.6rem' }}>
            {cameras.length > 1 && (
              <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                <label style={{ fontSize: '0.82rem', minWidth: 92 }}>Chọn Camera:</label>
                <select
                  value={selectedCameraId}
                  onChange={(e) => setSelectedCameraId(e.target.value)}
                  style={{ flex: 1 }}
                >
                  {cameras.map((cam) => (
                    <option key={cam.id} value={cam.id}>
                      {cam.label || cam.id}
                    </option>
                  ))}
                </select>
              </div>
            )}
            <div style={{ display: 'flex', gap: 8 }}>
              {!cameraActive ? (
                <button type="button" className="btn-primary" onClick={startCamera} style={{ flex: 1 }}>
                  Bật Camera quét QR CCCD
                </button>
              ) : (
                <button type="button" className="btn-secondary" onClick={stopCameraSafely} style={{ flex: 1 }}>
                  Tắt Camera
                </button>
              )}
            </div>
          </div>
        )}

        {mode === 'usb' && (
          <form onSubmit={handleUsbSubmit} style={{ display: 'flex', flexDirection: 'column', gap: '0.6rem' }}>
            <label style={{ fontSize: '0.84rem', fontWeight: 600 }}>
              Quét bằng súng đọc mã vạch 2D USB hoặc dán chuỗi CCCD (dạng <code>079099...|...|NGUYỄN VĂN A|...</code>):
            </label>
            <input
              type="text"
              autoFocus
              value={usbText}
              onChange={(e) => setUsbText(e.target.value)}
              placeholder="079099001234|024567890|NGUYỄN VĂN A|15051995|Nam|123 Lê Lợi, Q.1, TP.HCM|10012022"
            />
            <button type="submit" className="btn-primary" style={{ display: 'inline-flex', alignItems: 'center', justifyContent: 'center', gap: 6 }}>
              <CheckCircle2 size={16} /> Giải mã & điền hồ sơ khách hàng
            </button>
          </form>
        )}

        {mode === 'file' && (
          <div style={{ display: 'flex', flexDirection: 'column', gap: '0.6rem' }}>
            <label style={{ fontSize: '0.84rem' }}>
              Chọn ảnh chứa mã QR trên CCCD từ máy tính (ảnh chỉ được giải mã ngay trên trình duyệt, không gửi lên mạng):
            </label>
            <input type="file" accept="image/*" onChange={handleFileChange} />
          </div>
        )}

        {status && (
          <div style={{ marginTop: '0.75rem', fontSize: '0.84rem', color: '#059669', fontWeight: 500 }}>
            {status}
          </div>
        )}
        {error && (
          <div
            role="alert"
            style={{
              marginTop: '0.75rem',
              padding: '0.6rem 0.75rem',
              borderRadius: 8,
              background: 'rgba(220, 38, 38, 0.08)',
              border: '1px solid rgba(220, 38, 38, 0.3)',
              color: '#b91c1c',
              fontSize: '0.84rem',
            }}
          >
            {error}
          </div>
        )}
      </div>
    </div>
  );
}

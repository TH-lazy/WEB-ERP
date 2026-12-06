import React from 'react';

/**
 * Global / Route-level React ErrorBoundary preventing uncaught render exceptions
 * and React.lazy() ChunkLoadError failures from white-screening the SPA.
 */
class ErrorBoundary extends React.Component {
  constructor(props) {
    super(props);
    this.state = { hasError: false, error: null };
  }

  static getDerivedStateFromError(error) {
    return { hasError: true, error };
  }

  componentDidCatch(error, errorInfo) {
    if (typeof console !== 'undefined') {
      console.error('[ERP ErrorBoundary] Uncaught UI exception:', error, errorInfo?.componentStack);
    }
  }

  handleRetry = () => {
    this.setState({ hasError: false, error: null });
  };

  handleReload = () => {
    if (typeof window !== 'undefined') {
      window.location.reload();
    }
  };

  render() {
    if (this.state.hasError) {
      const errMsg = this.state.error?.message || 'Đã xảy ra lỗi hiển thị không mong muốn.';
      const isChunkError =
        /ChunkLoadError|Loading chunk|Failed to fetch dynamically imported module/i.test(errMsg);

      return (
        <div
          className="card empty-state"
          role="alert"
          style={{ maxWidth: 560, margin: '2.5rem auto', textAlign: 'center', padding: '2rem' }}
        >
          <h2 style={{ marginBottom: '0.5rem' }}>
            {isChunkError
              ? 'Phiên bản ứng dụng vừa được cập nhật'
              : 'Đã xảy ra lỗi hiển thị phân hệ'}
          </h2>
          <p className="text-muted" style={{ marginBottom: '1.25rem', fontSize: '0.9rem' }}>
            {isChunkError
              ? 'Trình duyệt không tải được tệp phân hệ cũ. Vui lòng tải lại trang để đồng bộ phiên bản mới nhất.'
              : errMsg}
          </p>
          <div style={{ display: 'flex', gap: '0.75rem', justifyContent: 'center', flexWrap: 'wrap' }}>
            {!isChunkError && (
              <button type="button" className="btn-secondary" onClick={this.handleRetry}>
                Thử hiển thị lại
              </button>
            )}
            <button type="button" className="btn-primary" onClick={this.handleReload}>
              Tải lại trang
            </button>
          </div>
        </div>
      );
    }

    return this.props.children;
  }
}

export default ErrorBoundary;

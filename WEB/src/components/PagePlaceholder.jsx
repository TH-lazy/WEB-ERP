import React from 'react';

const PagePlaceholder = ({ title, module }) => {
  return (
    <div className="page-container">
      <div className="page-header">
        <h1 className="title-gradient">{title}</h1>
        <p className="text-muted">Module: {module} • Giao diện đang được hoàn thiện</p>
      </div>
      
      <div className="card glass" style={{ marginTop: '2rem', padding: '4rem', textAlign: 'center' }}>
        <div style={{ fontSize: '3rem', marginBottom: '1rem' }}>🏗️</div>
        <h3>Tính năng sắp ra mắt</h3>
        <p className="text-muted" style={{ maxWidth: '400px', margin: '1rem auto' }}>
          Trang <strong>{title}</strong> thuộc phân hệ <strong>{module}</strong> đang trong quá trình thiết kế UI/UX theo yêu cầu của bạn.
        </p>
        <div className="loader-dots">
          <span></span><span></span><span></span>
        </div>
      </div>
    </div>
  );
};

export default PagePlaceholder;

import React, { useEffect, useState } from 'react';

export function AdvancedValidationViews({ tab, api, statusBadgeClass, setError, setNotice }) {
  const [busy, setBusy] = useState(false);

  // Explorer state
  const [genSummary, setGenSummary] = useState(null);
  const [modFilter, setModFilter] = useState('');
  const [techFilter, setTechFilter] = useState('');
  const [selectedCase, setSelectedCase] = useState(null);

  // Rules & State Machines
  const [rulesData, setRulesData] = useState(null);
  const [impactData, setImpactData] = useState(null);
  const [smData, setSmData] = useState(null);
  const [selectedSm, setSelectedSm] = useState('SalesOrder');
  const [smEvalResult, setSmEvalResult] = useState(null);

  // Coverage & Validation Matrix
  const [coverage, setCoverage] = useState(null);
  const [payloads, setPayloads] = useState([]);
  const [bvaForm, setBvaForm] = useState({ fieldName: 'UnitPrice', min: 0, max: 999999999, decimalScale: 2, kind: 'numeric' });
  const [bvaResult, setBvaResult] = useState(null);
  const [techResult, setTechResult] = useState(null);

  // Reconciliation & Assertions & Regression
  const [recons, setRecons] = useState([]);
  const [assertions, setAssertions] = useState([]);
  const [assertionCatFilter, setAssertionCatFilter] = useState('');
  const [regressions, setRegressions] = useState(null);

  async function loadTabData() {
    setBusy(true);
    try {
      if (tab === 'adv-explorer') {
        const res = await api.getGeneratedCases(modFilter, techFilter);
        setGenSummary(res.data);
        if (!selectedCase && res.data?.cases?.length) setSelectedCase(res.data.cases[0]);
      } else if (tab === 'adv-rules') {
        const [rRes, smRes] = await Promise.all([api.getBusinessRules(), api.getStateMachines()]);
        setRulesData(rRes.data);
        setSmData(smRes.data);
      } else if (tab === 'adv-coverage') {
        const [cRes, pRes] = await Promise.all([api.getCoverageIntelligence(), api.getValidationPayloads()]);
        setCoverage(cRes.data);
        setPayloads(pRes.data || []);
      } else if (tab === 'adv-reconcile') {
        const [recRes, aRes, regRes] = await Promise.all([
          api.getReconciliations(),
          api.getAssertions(assertionCatFilter, '', 150),
          api.getRegressionCandidates(),
        ]);
        setRecons(recRes.data || []);
        setAssertions(aRes.data || []);
        setRegressions(regRes.data || null);
      }
    } catch (err) {
      setError(`${err.message}${err.status ? ` (HTTP ${err.status})` : ''}`);
    } finally {
      setBusy(false);
    }
  }

  useEffect(() => {
    loadTabData();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [tab, modFilter, techFilter, assertionCatFilter]);

  async function handleRegenerateCases() {
    setBusy(true);
    setError('');
    try {
      const res = await api.generateAdvancedCases(6);
      setNotice(`Generated ${res.data.candidates.length} multi-layer cases from ${res.data.controllersScanned} ERP controllers (${res.data.dataAnnotationsFound} DataAnnotations, ${res.data.sqlConstraintsFound} SQL constraints).`);
      await loadTabData();
    } catch (err) {
      setError(err.message);
    } finally {
      setBusy(false);
    }
  }

  async function handleInspectImpact(ruleCode) {
    setBusy(true);
    try {
      const res = await api.getBusinessRuleImpact(ruleCode);
      setImpactData(res.data);
    } catch (err) {
      setError(err.message);
    } finally {
      setBusy(false);
    }
  }

  async function handleEvalTransition(entityName, tr) {
    setBusy(true);
    try {
      const res = await api.evaluateStateTransition({
        entityName,
        fromState: tr.fromState,
        toState: tr.toState,
        expectAllowed: tr.isAllowed,
      });
      setSmEvalResult(res.data);
      setNotice(`Evaluated ${entityName}: ${tr.fromState} -> ${tr.toState} (${res.data.assertion.status})`);
    } catch (err) {
      setError(err.message);
    } finally {
      setBusy(false);
    }
  }

  async function handleGenerateBva(e) {
    e.preventDefault();
    setBusy(true);
    try {
      const res = await api.generateBoundaryValues({
        fieldName: bvaForm.fieldName,
        min: Number(bvaForm.min),
        max: Number(bvaForm.max),
        decimalScale: Number(bvaForm.decimalScale),
        kind: bvaForm.kind,
      });
      setBvaResult(res.data);
    } catch (err) {
      setError(err.message);
    } finally {
      setBusy(false);
    }
  }

  async function handleRunTechniques() {
    setBusy(true);
    setError('');
    try {
      const res = await api.runAdvancedTechniques();
      setTechResult(res.data);
      setNotice(`Executed Pairwise (${res.data.pairwise.combinationCount} tuples), Property-Based (${res.data.propertyBased.trials} trials), Metamorphic, Differential VAT (BUG-FIN-03), Bounded Fuzz.`);
    } catch (err) {
      setError(err.message);
    } finally {
      setBusy(false);
    }
  }

  async function handleRunReconcile() {
    setBusy(true);
    setError('');
    try {
      const res = await api.runCrossDbReconciliation(true);
      const r = res.data.report;
      setNotice(`Read-Only Cross-DB SQL Reconciliation finished in ${r.durationMs}ms: ${r.items.filter((i) => i.passed).length}/${r.items.length} passed, ${r.discrepancies.length} real ERP anomalies detected.`);
      await loadTabData();
    } catch (err) {
      setError(err.message);
    } finally {
      setBusy(false);
    }
  }

  if (tab === 'adv-explorer') {
    const cases = genSummary?.cases || [];
    return (
      <>
        <div className="qa-card">
          <div className="qa-card-header">
            <div>
              <h2 className="qa-card-title">Advanced Test Case Generator &amp; Multi-Layer Explorer</h2>
              <p style={{ margin: '4px 0 0', fontSize: 12, color: 'var(--text-muted)' }}>
                Synthesized live from real ERP ASP.NET Controllers, Request DTOs, [Authorize] policies, Business Rules &amp; SQL Constraints
              </p>
            </div>
            <div style={{ display: 'flex', gap: 8, alignItems: 'center', flexWrap: 'wrap' }}>
              <span className="qa-badge badge-fail">DTO DataAnnotations Found: {genSummary?.dataAnnotationsFound ?? 0}</span>
              <span className="qa-badge badge-info">SQL Constraints: {genSummary?.sqlConstraintsFound ?? 0}</span>
              <button className="qa-btn qa-btn-primary" disabled={busy} onClick={handleRegenerateCases}>
                {busy ? 'Generating...' : 'Regenerate From ERP Source'}
              </button>
            </div>
          </div>

          <div style={{ display: 'flex', gap: 10, marginBottom: 14, flexWrap: 'wrap' }}>
            <select className="qa-select" value={modFilter} onChange={(e) => setModFilter(e.target.value)}>
              <option value="">All Modules</option>
              {['IAM', 'CATALOG', 'INVENTORY', 'ORDER', 'PURCHASE', 'CRM', 'LOYALTY', 'ACCOUNTING', 'PLATFORM', 'SETTINGS'].map((m) => (
                <option key={m} value={m}>{m}</option>
              ))}
            </select>
            <select className="qa-select" value={techFilter} onChange={(e) => setTechFilter(e.target.value)}>
              <option value="">All Techniques</option>
              {['POSITIVE', 'NEGATIVE', 'BOUNDARY', 'AUTHORIZATION', 'FINANCIAL', 'STATE_TRANSITION', 'CONCURRENCY', 'IDEMPOTENCY', 'DECISION_TABLE'].map((t) => (
                <option key={t} value={t}>{t}</option>
              ))}
            </select>
            <span className="qa-badge badge-neutral">Showing {cases.length} / {genSummary?.total ?? 0} candidates</span>
          </div>

          <div style={{ display: 'grid', gridTemplateColumns: '1.35fr 1fr', gap: 16 }}>
            <div className="qa-table-wrap" style={{ maxHeight: 520, overflowY: 'auto' }}>
              <table className="qa-table">
                <thead>
                  <tr><th>Case Code</th><th>Module</th><th>Technique</th><th>Method &amp; Target</th><th>Status</th></tr>
                </thead>
                <tbody>
                  {cases.map((c) => (
                    <tr
                      key={c.caseCode}
                      onClick={() => setSelectedCase(c)}
                      style={{ cursor: 'pointer', background: selectedCase?.caseCode === c.caseCode ? 'rgba(37,99,235,0.08)' : undefined }}
                    >
                      <td className="qa-mono" style={{ fontSize: 12 }}>{c.caseCode}</td>
                      <td><span className="qa-badge badge-info">{c.moduleName}</span></td>
                      <td><span className="qa-badge badge-neutral">{c.designTechnique}</span></td>
                      <td className="qa-mono" style={{ fontSize: 11 }}>{c.httpMethod} {c.endpointOrTarget}</td>
                      <td><span className={statusBadgeClass(c.approvalStatus)}>{c.approvalStatus}</span></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div className="qa-card" style={{ margin: 0, background: 'var(--bg-subtle, #f8fafc)' }}>
              {selectedCase ? (
                <div>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 8 }}>
                    <strong className="qa-mono">{selectedCase.caseCode}</strong>
                    <span className={statusBadgeClass(selectedCase.riskLevel)}>{selectedCase.priority} · {selectedCase.riskLevel}</span>
                  </div>
                  <div style={{ fontWeight: 600, marginBottom: 8 }}>{selectedCase.title}</div>
                  <div style={{ fontSize: 12, marginBottom: 6 }}><b>Requirement:</b> <span className="qa-mono">{selectedCase.requirementReference}</span></div>
                  <div style={{ fontSize: 12, marginBottom: 6 }}><b>Preconditions:</b> {selectedCase.preconditions}</div>
                  <div style={{ fontSize: 12, marginBottom: 6 }}><b>Validation Layers:</b> {(selectedCase.validationCategories || []).join(', ')}</div>
                  <div style={{ fontSize: 12, marginBottom: 6 }}><b>Expected Outcome:</b> {selectedCase.expectedOutcome}</div>
                  <div style={{ fontSize: 12, marginBottom: 6 }}>
                    <b>Test Steps:</b>
                    <ol style={{ margin: '4px 0 8px 18px', padding: 0 }}>
                      {(selectedCase.testSteps || []).map((st, idx) => <li key={idx}>{st}</li>)}
                    </ol>
                  </div>
                  <div style={{ fontSize: 12, marginBottom: 6 }}>
                    <b>Input Payload:</b>
                    <pre style={{ fontSize: 11, background: '#0f172a', color: '#e2e8f0', padding: 8, borderRadius: 6, overflowX: 'auto' }}>{selectedCase.inputPayloadJson}</pre>
                  </div>
                  <div style={{ fontSize: 12 }}>
                    <b>Mandatory Assertions ({(selectedCase.assertions || []).length}):</b>
                    <ul style={{ margin: '4px 0 0 18px', padding: 0 }}>
                      {(selectedCase.assertions || []).map((a, idx) => (
                        <li key={idx} className="qa-mono" style={{ fontSize: 11 }}>
                          [{a.validationCategory}] {a.target} {a.operator} {a.expectedValue} {a.secondaryExpectedValue ? `.. ${a.secondaryExpectedValue}` : ''}
                        </li>
                      ))}
                    </ul>
                  </div>
                </div>
              ) : (
                <div style={{ color: 'var(--text-muted)' }}>Select a generated test case to inspect full contract &amp; assertions.</div>
              )}
            </div>
          </div>
        </div>
      </>
    );
  }

  if (tab === 'adv-rules') {
    const rules = rulesData?.rules || [];
    const models = smData?.models || [];
    const activeSm = models.find((m) => m.entityName === selectedSm) || models[0];

    return (
      <>
        <div className="qa-card">
          <div className="qa-card-header">
            <h2 className="qa-card-title">Versioned Business Rule Registry (10 ERP Modules · {rules.length} Rules)</h2>
            <span className="qa-badge badge-fail">Requirement Conflicts Detected: {rulesData?.conflicts ?? 0}</span>
          </div>
          <div className="qa-table-wrap">
            <table className="qa-table">
              <thead>
                <tr><th>Rule Code</th><th>Module</th><th>Origin</th><th>Formula &amp; Description</th><th>Status / Conflict</th><th>Impact</th></tr>
              </thead>
              <tbody>
                {rules.map((r) => (
                  <tr key={r.ruleCode}>
                    <td className="qa-mono">{r.ruleCode} (v{r.version})</td>
                    <td><span className="qa-badge badge-info">{r.module}</span></td>
                    <td className="qa-mono" style={{ fontSize: 11 }}>{r.origin}</td>
                    <td>
                      <div style={{ fontWeight: 500 }}>{r.description}</div>
                      <div className="qa-mono" style={{ fontSize: 11, color: 'var(--text-muted)' }}>{r.formula}</div>
                      {r.hasRequirementConflict && (
                        <div style={{ fontSize: 11, color: '#b91c1c', marginTop: 4 }}>CONFLICT: {r.conflictDetail}</div>
                      )}
                    </td>
                    <td><span className={statusBadgeClass(r.hasRequirementConflict ? 'FAIL' : r.approvalStatus)}>{r.hasRequirementConflict ? 'CONFLICT' : r.approvalStatus}</span></td>
                    <td>
                      <button className="qa-btn" style={{ padding: '4px 8px', fontSize: 11 }} onClick={() => handleInspectImpact(r.ruleCode)}>
                        Impact
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          {impactData && (
            <div style={{ marginTop: 12, padding: 12, borderRadius: 8, background: '#eff6ff', border: '1px solid #bfdbfe', fontSize: 12 }}>
              <b>Change Impact Analysis for {impactData.ruleCode} ({impactData.module}):</b>{' '}
              Impacted Test Cases: <span className="qa-mono">{(impactData.impactedTestCases || []).join(', ')}</span> |{' '}
              Recommended Regression Suite: <span className="qa-mono">{impactData.recommendedSuite}</span>
            </div>
          )}
        </div>

        <div className="qa-card">
          <div className="qa-card-header">
            <h2 className="qa-card-title">State Transition Matrix ({models.length} ERP Entities · {smData?.totalStates ?? 0} States · {smData?.totalTransitions ?? 0} Rules)</h2>
            <select className="qa-select" value={selectedSm} onChange={(e) => setSelectedSm(e.target.value)}>
              {models.map((m) => (
                <option key={m.entityName} value={m.entityName}>{m.entityName} ({m.module})</option>
              ))}
            </select>
          </div>

          {activeSm && (
            <>
              <div style={{ fontSize: 12, marginBottom: 8 }}>
                <b>Source of Truth:</b> <span className="qa-mono">{activeSm.sourceOfTruth}</span>
              </div>
              <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap', marginBottom: 10 }}>
                {activeSm.states.map((st) => <span key={st} className="qa-badge badge-neutral">{st}</span>)}
              </div>
              {activeSm.knownStateDefects?.length > 0 && (
                <div style={{ padding: 10, borderRadius: 6, background: '#fef2f2', border: '1px solid #fecaca', color: '#991b1b', fontSize: 12, marginBottom: 10 }}>
                  <b>Known State Machine Defects:</b> {activeSm.knownStateDefects.join(' | ')}
                </div>
              )}
              <div className="qa-table-wrap">
                <table className="qa-table">
                  <thead>
                    <tr><th>From State</th><th>Trigger Action</th><th>To State</th><th>Type</th><th>Allowed?</th><th>Expected Outcome</th><th>Verify</th></tr>
                  </thead>
                  <tbody>
                    {activeSm.transitions.map((tr, i) => (
                      <tr key={i}>
                        <td className="qa-mono">{tr.fromState}</td>
                        <td className="qa-mono">{tr.triggerAction}</td>
                        <td className="qa-mono">{tr.toState}</td>
                        <td><span className="qa-badge badge-info">{tr.testType}</span></td>
                        <td><span className={statusBadgeClass(tr.isAllowed ? 'PASS' : 'FAIL')}>{tr.isAllowed ? 'ALLOW' : 'DENY'}</span></td>
                        <td style={{ fontSize: 12 }}>{tr.expectedOutcome}</td>
                        <td>
                          <button className="qa-btn" style={{ padding: '4px 8px', fontSize: 11 }} disabled={busy} onClick={() => handleEvalTransition(activeSm.entityName, tr)}>
                            Test
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              {smEvalResult && (
                <div style={{ marginTop: 10, padding: 10, borderRadius: 6, background: '#f0fdf4', border: '1px solid #bbf7d0', fontSize: 12 }}>
                  <b>Live Assertion Recorded:</b> <span className="qa-mono">{smEvalResult.assertion.target}</span> =&gt;{' '}
                  <span className={statusBadgeClass(smEvalResult.assertion.status)}>{smEvalResult.assertion.status}</span> — {smEvalResult.reason}
                </div>
              )}
            </>
          )}
        </div>
      </>
    );
  }

  if (tab === 'adv-coverage') {
    const dims = coverage?.dimensions || [];
    return (
      <>
        <div className="qa-card">
          <div className="qa-card-header">
            <h2 className="qa-card-title">19-Dimension Intelligent Coverage Heatmap</h2>
            <div style={{ display: 'flex', gap: 8 }}>
              <span className="qa-badge badge-fail">APIs Missing Negative Tests: {coverage?.apisMissingNegativeTests?.length ?? 0}</span>
              <span className="qa-badge badge-warn">Happy-Path-Only APIs: {coverage?.apisHappyPathOnly?.length ?? 0}</span>
            </div>
          </div>
          <div className="qa-table-wrap">
            <table className="qa-table">
              <thead>
                <tr><th>Coverage Dimension</th><th>Denom</th><th>Planned</th><th>Impl</th><th>Exec</th><th>Pass</th><th>Fail</th><th>Blocked</th><th>Impl %</th><th>Exec %</th><th>Notes</th></tr>
              </thead>
              <tbody>
                {dims.map((d) => (
                  <tr key={d.dimension}>
                    <td style={{ fontWeight: 600 }}>{d.dimension}</td>
                    <td className="qa-mono">{d.denominator}</td>
                    <td className="qa-mono">{d.planned}</td>
                    <td className="qa-mono">{d.implemented}</td>
                    <td className="qa-mono">{d.executed}</td>
                    <td className="qa-mono" style={{ color: '#15803d' }}>{d.passed}</td>
                    <td className="qa-mono" style={{ color: '#b91c1c' }}>{d.failed}</td>
                    <td className="qa-mono" style={{ color: '#b45309' }}>{d.blocked}</td>
                    <td className="qa-mono">{d.implementedCoveragePercent ?? 'N/A'}%</td>
                    <td className="qa-mono">{d.executedCoveragePercent ?? 'N/A'}%</td>
                    <td style={{ fontSize: 11, color: 'var(--text-muted)' }}>{d.notes}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>

        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 16 }}>
          <div className="qa-card">
            <div className="qa-card-header"><h2 className="qa-card-title">Precision-Aware Boundary Value Generator</h2></div>
            <form onSubmit={handleGenerateBva} style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 8, marginBottom: 12 }}>
              <input className="qa-input" value={bvaForm.fieldName} onChange={(e) => setBvaForm({ ...bvaForm, fieldName: e.target.value })} placeholder="Field Name" />
              <select className="qa-select" value={bvaForm.kind} onChange={(e) => setBvaForm({ ...bvaForm, kind: e.target.value })}>
                <option value="numeric">Numeric (int / decimal)</option>
                <option value="string">String Length (nvarchar)</option>
              </select>
              <input className="qa-input" type="number" value={bvaForm.min} onChange={(e) => setBvaForm({ ...bvaForm, min: e.target.value })} placeholder="Min" />
              <input className="qa-input" type="number" value={bvaForm.max} onChange={(e) => setBvaForm({ ...bvaForm, max: e.target.value })} placeholder="Max" />
              <input className="qa-input" type="number" min="0" max="4" value={bvaForm.decimalScale} onChange={(e) => setBvaForm({ ...bvaForm, decimalScale: e.target.value })} placeholder="Scale (0..4)" />
              <button className="qa-btn qa-btn-primary" type="submit" disabled={busy}>Compute Min-1 .. Max+1</button>
            </form>
            {bvaResult && (
              <div className="qa-mono" style={{ fontSize: 12, background: '#0f172a', color: '#e2e8f0', padding: 10, borderRadius: 6 }}>
                <div>Field: {bvaResult.fieldName} ({bvaResult.dataType}, step={bvaResult.stepUsed})</div>
                <div>Min-1={bvaResult.minMinusOne} | Min={bvaResult.min} | Min+1={bvaResult.minPlusOne}</div>
                <div>Max-1={bvaResult.maxMinusOne} | Max={bvaResult.max} | Max+1={bvaResult.maxPlusOne}</div>
              </div>
            )}
          </div>

          <div className="qa-card">
            <div className="qa-card-header">
              <h2 className="qa-card-title">Advanced Testing Techniques Runner</h2>
              <button className="qa-btn qa-btn-primary" disabled={busy} onClick={handleRunTechniques}>
                {busy ? 'Running...' : 'Run All 5 Techniques'}
              </button>
            </div>
            <p style={{ fontSize: 12, color: 'var(--text-muted)' }}>
              Executes Pairwise (High-Risk Override), Property-Based (100 trials), Metamorphic Permutation, Differential VAT (BUG-FIN-03), and Bounded Fuzzing.
            </p>
            {techResult && (
              <div style={{ fontSize: 12, display: 'grid', gap: 6 }}>
                <div><b>Pairwise:</b> {techResult.pairwise.combinationCount} combinations ({techResult.pairwise.highRiskPreserved} high-risk preserved)</div>
                <div><b>Property-Based:</b> {techResult.propertyBased.trials} trials — <span className={statusBadgeClass(techResult.propertyBased.passed ? 'PASS' : 'FAIL')}>{techResult.propertyBased.passed ? 'PASS' : 'FAIL'}</span></div>
                <div><b>Metamorphic:</b> {techResult.metamorphic.detail}</div>
                <div><b>Differential (BUG-FIN-03):</b> <span style={{ color: '#b91c1c' }}>{techResult.differential.detail}</span></div>
                <div><b>Bounded Fuzz:</b> Generated {techResult.boundedFuzz.count} safe non-destructive fuzz vectors</div>
              </div>
            )}
          </div>
        </div>

        <div className="qa-card">
          <div className="qa-card-header"><h2 className="qa-card-title">Shared Input Validation Payload Library ({payloads.length} Mandatory Classes)</h2></div>
          <div className="qa-table-wrap" style={{ maxHeight: 340, overflowY: 'auto' }}>
            <table className="qa-table">
              <thead><tr><th>Code</th><th>Category</th><th>Layer</th><th>Description</th><th>Expected Rejection</th></tr></thead>
              <tbody>
                {payloads.map((p) => (
                  <tr key={p.payloadCode}>
                    <td className="qa-mono">{p.payloadCode}</td>
                    <td><b>{p.category}</b></td>
                    <td><span className="qa-badge badge-info">{p.targetLayer}</span></td>
                    <td style={{ fontSize: 12 }}>{p.description}</td>
                    <td style={{ fontSize: 12 }}>{p.expectedRejectionBehavior}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      </>
    );
  }

  // tab === 'adv-reconcile'
  const latestRecon = recons[0];
  return (
    <>
      <div className="qa-card">
        <div className="qa-card-header">
          <div>
            <h2 className="qa-card-title">Cross-DB SQL &amp; Financial Reconciliation Center (Strictly Read-Only on ADMIN)</h2>
            <p style={{ margin: '4px 0 0', fontSize: 12, color: 'var(--text-muted)' }}>
              Zero DB mutations — verifies TT200 GL Balance, Inventory Conservation, MWAC Zero-Cost, Exact COGS, Outbox, Orphans, Duplicates, PBKDF2 &amp; SQL RLS
            </p>
          </div>
          <button className="qa-btn qa-btn-primary" disabled={busy} onClick={handleRunReconcile}>
            {busy ? 'Reconciling...' : 'Run Live Read-Only Reconciliation'}
          </button>
        </div>
        {latestRecon ? (
          <div className="qa-table-wrap">
            <table className="qa-table">
              <thead><tr><th>Check Code</th><th>Domain</th><th>Target</th><th>Before</th><th>After</th><th>Expected Invariant</th><th>Status</th><th>Detail</th></tr></thead>
              <tbody>
                {latestRecon.items.map((it) => (
                  <tr key={it.checkCode}>
                    <td className="qa-mono">{it.checkCode}</td>
                    <td><span className="qa-badge badge-info">{it.domain}</span></td>
                    <td className="qa-mono" style={{ fontSize: 11 }}>{it.target}</td>
                    <td className="qa-mono">{it.beforeValue}</td>
                    <td className="qa-mono">{it.afterValue}</td>
                    <td style={{ fontSize: 12 }}>{it.expectedDeltaOrInvariant}</td>
                    <td><span className={statusBadgeClass(it.passed ? 'PASS' : 'FAIL')}>{it.passed ? 'PASS' : 'FAIL'}</span></td>
                    <td style={{ fontSize: 12 }}>{it.detail}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ) : (
          <div style={{ color: 'var(--text-muted)', fontSize: 13 }}>Click "Run Live Read-Only Reconciliation" to execute real Cross-DB SQL verification against ADMIN.</div>
        )}
      </div>

      <div className="qa-card">
        <div className="qa-card-header">
          <h2 className="qa-card-title">Multi-Layer Assertion Inspector ({assertions.length} Recorded Assertions · V01–V16)</h2>
          <select className="qa-select" value={assertionCatFilter} onChange={(e) => setAssertionCatFilter(e.target.value)}>
            <option value="">All Categories (V01–V16)</option>
            {['V01_HTTP', 'V02_SCHEMA', 'V03_INPUT', 'V04_BUSINESS_RULE', 'V05_DATABASE', 'V06_TRANSACTION', 'V07_STATE_TRANSITION', 'V08_FINANCIAL', 'V09_INVENTORY', 'V10_SECURITY', 'V11_TENANT_ISOLATION', 'V12_EVENT', 'V15_AUDIT'].map((cat) => (
              <option key={cat} value={cat}>{cat}</option>
            ))}
          </select>
        </div>
        <div className="qa-table-wrap" style={{ maxHeight: 360, overflowY: 'auto' }}>
          <table className="qa-table">
            <thead><tr><th>Test Case</th><th>Layer</th><th>Target</th><th>Operator</th><th>Expected</th><th>Actual</th><th>Status</th><th>Evidence</th></tr></thead>
            <tbody>
              {assertions.map((a) => (
                <tr key={a.assertionId}>
                  <td className="qa-mono" style={{ fontSize: 11 }}>{a.testCaseId}</td>
                  <td><span className="qa-badge badge-info">{a.validationCategory}</span></td>
                  <td className="qa-mono" style={{ fontSize: 11 }}>{a.target}</td>
                  <td className="qa-mono" style={{ fontSize: 11 }}>{a.operator}</td>
                  <td style={{ fontSize: 11 }}>{a.expectedValue}</td>
                  <td style={{ fontSize: 11 }}>{a.actualValue}</td>
                  <td><span className={statusBadgeClass(a.status)}>{a.status}</span></td>
                  <td className="qa-mono" style={{ fontSize: 11 }}>{a.evidenceReference || '-'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {regressions && (
        <div className="qa-card">
          <div className="qa-card-header">
            <h2 className="qa-card-title">Regression Test Candidates ({regressions.total} Confirmed ERP Bugs · {regressions.executableNow} Executable Now · {regressions.blocked} Blocked)</h2>
          </div>
          <div className="qa-table-wrap">
            <table className="qa-table">
              <thead><tr><th>Candidate</th><th>Bug ID</th><th>Rule</th><th>Classification</th><th>Title</th><th>Execution Status</th></tr></thead>
              <tbody>
                {(regressions.candidates || []).map((c) => (
                  <tr key={c.candidateCode}>
                    <td className="qa-mono">{c.candidateCode}</td>
                    <td className="qa-mono">{c.linkedBugId}</td>
                    <td className="qa-mono">{c.linkedRuleCode}</td>
                    <td><span className={statusBadgeClass(c.classification === 'PRODUCT_BUG' ? 'FAIL' : 'WARN')}>{c.classification}</span></td>
                    <td>
                      <div style={{ fontWeight: 500 }}>{c.title}</div>
                      <div style={{ fontSize: 11, color: 'var(--text-muted)' }}>{c.verificationCommandOrAdapter}</div>
                      {c.blockerReason && <div style={{ fontSize: 11, color: '#b45309' }}>BLOCKER: {c.blockerReason}</div>}
                    </td>
                    <td><span className={statusBadgeClass(c.isExecutableNow ? 'PASS' : 'BLOCKED')}>{c.isExecutableNow ? 'READY' : 'BLOCKED'}</span></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </>
  );
}

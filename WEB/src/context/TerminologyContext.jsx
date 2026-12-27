/* eslint-disable react-refresh/only-export-components */
import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { useTenantAuth } from './TenantAuthContext';
import { COMMON_TERMINOLOGY } from '../i18n/common';
import { getIndustryTerminologyPack } from '../i18n/industries';
import { getIndustryCapabilities } from '../config/industryCapabilities';
import { terminologyService } from '../services/terminologyService';

const TerminologyContext = createContext(null);

/**
 * Pure helper (testable): Trả về từ điển cô lập cho một industryCode xác định (NEUTRAL + INDUSTRY_PACK).
 * Tuyệt đối không mượn dữ liệu của ngành/tổ chức khác trong localStorage.
 */
export function resolveStaticTerminologyDictionary(industryCode) {
  const staticInd = getIndustryTerminologyPack(industryCode);
  return {
    ...COMMON_TERMINOLOGY,
    ...staticInd,
  };
}

export function TerminologyProvider({ children }) {
  const { activeOrg, activeOrgId, portalMode } = useTenantAuth();
  const industryCode = activeOrg?.primaryIndustryCode || '';
  const isPlatformMode = portalMode === 'PLATFORM';
  const [serverDict, setServerDict] = useState({});
  const [loadedKey, setLoadedKey] = useState('');

  const refreshTerminology = useCallback(async () => {
    try {
      const data = await terminologyService.getEffective({
        organizationId: activeOrgId || undefined,
        industryCode: industryCode || undefined,
      });
      if (data?.dictionary && typeof data.dictionary === 'object') {
        setServerDict(data.dictionary);
        setLoadedKey(`${activeOrgId || ''}:${industryCode || ''}`);
      }
    } catch {
      setServerDict({});
    }
  }, [activeOrgId, industryCode]);

  useEffect(() => {
    if (isPlatformMode) return undefined;
    let alive = true;
    terminologyService
      .getEffective({
        organizationId: activeOrgId || undefined,
        industryCode: industryCode || undefined,
      })
      .then((data) => {
        if (!alive) return;
        if (data?.dictionary && typeof data.dictionary === 'object') {
          setServerDict(data.dictionary);
          setLoadedKey(`${activeOrgId || ''}:${industryCode || ''}`);
        }
      })
      .catch(() => {
        if (alive) setServerDict({});
      });
    return () => {
      alive = false;
    };
  }, [activeOrgId, industryCode, isPlatformMode]);

  const effectiveDictionary = useMemo(() => {
    const base = resolveStaticTerminologyDictionary(industryCode);
    const activeServer = loadedKey === `${activeOrgId || ''}:${industryCode || ''}` ? serverDict : {};
    return {
      ...base,
      ...activeServer,
    };
  }, [industryCode, serverDict, loadedKey, activeOrgId]);

  const capabilities = useMemo(() => getIndustryCapabilities(industryCode), [industryCode]);

  const t = useCallback(
    (termKey, fallback = '') => {
      if (Object.prototype.hasOwnProperty.call(effectiveDictionary, termKey)) {
        return effectiveDictionary[termKey];
      }
      return fallback || COMMON_TERMINOLOGY[termKey] || termKey;
    },
    [effectiveDictionary]
  );

  const value = useMemo(
    () => ({
      organizationId: activeOrgId || '',
      industryCode,
      capabilities,
      dictionary: effectiveDictionary,
      t,
      refreshTerminology,
    }),
    [activeOrgId, industryCode, capabilities, effectiveDictionary, t, refreshTerminology]
  );

  return <TerminologyContext.Provider value={value}>{children}</TerminologyContext.Provider>;
}

/**
 * Hook đọc từ điển thuật ngữ theo ngữ cảnh.
 * DEF-V9-002: Khi truyền overrideIndustryCode hoặc overrideOrgId (VD trên /price-board?org=X hoặc /customer-display?org=X),
 * hook cô lập hoàn toàn khỏi activeOrg trong localStorage và nạp riêng từ điển của tổ chức/ngành mục tiêu.
 */
export function useIndustryTerminology(overrideIndustryCode, overrideOrgId) {
  const ctx = useContext(TerminologyContext);
  const hasExplicitScope = overrideIndustryCode !== undefined || overrideOrgId !== undefined;
  const targetInd = hasExplicitScope ? String(overrideIndustryCode || '').trim().toUpperCase() : ctx?.industryCode || '';
  const targetOrg = hasExplicitScope ? String(overrideOrgId || '').trim() : ctx?.organizationId || '';

  const matchesContext =
    Boolean(ctx) &&
    (!hasExplicitScope ||
      (targetInd === String(ctx.industryCode || '').trim().toUpperCase() &&
        (!targetOrg || targetOrg === String(ctx.organizationId || '').trim())));

  const [overrideState, setOverrideState] = useState({ key: '', dict: {} });
  const scopeKey = `${targetOrg}:${targetInd}`;

  useEffect(() => {
    if (matchesContext || !hasExplicitScope) return undefined;
    if (!targetOrg && !targetInd) return undefined;
    let alive = true;
    terminologyService
      .getEffective({
        organizationId: targetOrg || undefined,
        industryCode: targetInd || undefined,
      })
      .then((data) => {
        if (!alive) return;
        if (data?.dictionary && typeof data.dictionary === 'object') {
          setOverrideState({ key: scopeKey, dict: data.dictionary });
        }
      })
      .catch(() => {
        if (alive) setOverrideState({ key: scopeKey, dict: {} });
      });
    return () => {
      alive = false;
    };
  }, [matchesContext, hasExplicitScope, targetOrg, targetInd, scopeKey]);

  return useMemo(() => {
    if (matchesContext && ctx) return ctx;

    const base = resolveStaticTerminologyDictionary(targetInd);
    const activeServer = overrideState.key === scopeKey ? overrideState.dict : {};
    const dict = { ...base, ...activeServer };
    const caps = getIndustryCapabilities(targetInd);

    return {
      organizationId: targetOrg,
      industryCode: targetInd,
      capabilities: caps,
      dictionary: dict,
      t: (k, fb = '') => (Object.prototype.hasOwnProperty.call(dict, k) ? dict[k] : fb || COMMON_TERMINOLOGY[k] || k),
      refreshTerminology: () => Promise.resolve(),
    };
  }, [matchesContext, ctx, targetInd, targetOrg, overrideState, scopeKey]);
}

export function useIndustryCapabilities(overrideIndustryCode) {
  const ctx = useContext(TerminologyContext);
  return useMemo(() => {
    if (overrideIndustryCode !== undefined) return getIndustryCapabilities(overrideIndustryCode);
    return ctx?.capabilities || getIndustryCapabilities('');
  }, [overrideIndustryCode, ctx]);
}

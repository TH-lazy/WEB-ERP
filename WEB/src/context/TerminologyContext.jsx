/* eslint-disable react-refresh/only-export-components */
import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { useTenantAuth } from './TenantAuthContext';
import { COMMON_TERMINOLOGY } from '../i18n/common';
import { getIndustryTerminologyPack } from '../i18n/industries';
import { getIndustryCapabilities } from '../config/industryCapabilities';
import { terminologyService } from '../services/terminologyService';

const TerminologyContext = createContext(null);

export function TerminologyProvider({ children }) {
  const { activeOrg, activeOrgId } = useTenantAuth();
  const industryCode = activeOrg?.primaryIndustryCode || '';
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
      // Fallback transparently to static industry pack + neutral common dictionary
      setServerDict({});
    }
  }, [activeOrgId, industryCode]);

  useEffect(() => {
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
  }, [activeOrgId, industryCode]);

  const effectiveDictionary = useMemo(() => {
    const staticInd = getIndustryTerminologyPack(industryCode);
    const activeServer = loadedKey === `${activeOrgId || ''}:${industryCode || ''}` ? serverDict : {};
    return {
      ...COMMON_TERMINOLOGY,
      ...staticInd,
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
      industryCode,
      capabilities,
      dictionary: effectiveDictionary,
      t,
      refreshTerminology,
    }),
    [industryCode, capabilities, effectiveDictionary, t, refreshTerminology]
  );

  return <TerminologyContext.Provider value={value}>{children}</TerminologyContext.Provider>;
}

export function useIndustryTerminology() {
  const ctx = useContext(TerminologyContext);
  if (ctx) return ctx;
  return {
    industryCode: '',
    capabilities: getIndustryCapabilities(''),
    dictionary: COMMON_TERMINOLOGY,
    t: (k, fb = '') => COMMON_TERMINOLOGY[k] || fb || k,
    refreshTerminology: () => Promise.resolve(),
  };
}

export function useIndustryCapabilities(overrideIndustryCode) {
  const ctx = useContext(TerminologyContext);
  return useMemo(() => {
    if (overrideIndustryCode) return getIndustryCapabilities(overrideIndustryCode);
    return ctx?.capabilities || getIndustryCapabilities('');
  }, [overrideIndustryCode, ctx]);
}

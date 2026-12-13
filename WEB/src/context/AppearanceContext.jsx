/* eslint-disable react-refresh/only-export-components */
import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { settingsService } from '../services/settingsService';
import { useTenantAuth } from './TenantAuthContext';

const STORAGE_KEY = 'erp_elite_appearance_v1';

export const DEFAULT_APPEARANCE = {
  schemaVersion: 2,
  adminTheme: 'slate',        // 'slate' (Enterprise Slate) | 'light' (Pure Light) | 'carbon' (Carbon Dark)
  storefrontTheme: 'auto',    // 'auto' (Theo khí chất ngành) | 'light' (Bright Retail) | 'dark' (Dark Luxe)
  density: 'comfortable',     // 'comfortable' | 'compact'
  accentPreset: 'org',        // 'org' | 'cobalt' | 'cyan' | 'emerald' | 'gold' | 'indigo' | 'orange' | 'rose' | 'plum'
  fontScale: 'md',            // 'sm' | 'md' | 'lg'
  sidebarCollapsed: false,
  reducedMotion: false,
};

const ORG_ACCENT_MAP = {
  'STORE-MOBILE': 'cobalt',
  'STORE-PC': 'indigo',
  'STORE-APPLIANCE': 'cyan',
  'STORE-FASHION': 'rose',
  'STORE-FOOTWEAR': 'orange',
  'STORE-JEWELRY': 'gold',
  'STORE-BEAUTY': 'plum',
  'STORE-FNB': 'emerald',
  'STORE-GROCERY': 'emerald',
  'ORG-MEGAMALL': 'cobalt',
  'ORG-TECHZONE': 'cyan',
  'ORG-FRESHMART': 'emerald',
};

const INDUSTRY_DEFAULT_THEME = {
  'IND-JEWELRY': 'dark',
  'IND-PC': 'dark',
  'IND-MOBILE': 'light',
  'IND-APPLIANCE': 'light',
  'IND-FASHION': 'light',
  'IND-FOOTWEAR': 'light',
  'IND-BEAUTY': 'light',
  'IND-FNB': 'light',
  'IND-GROCERY': 'light',
};

const DEFAULT_FEATURE_MAP = {
  'feature.pos_barcode': true,
  'feature.flash_sale': true,
  'feature.loyalty_points': true,
  'feature.electronic_warranty': true,
  'feature.split_shipment': true,
  'feature.fefo_batch_tracking': true,
  'feature.multi_warehouse_transfer': true,
  'feature.maintenance_banner': false,
};

const AppearanceContext = createContext(null);

function loadStoredAppearance() {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return DEFAULT_APPEARANCE;
    const parsed = JSON.parse(raw);
    const upgradedStorefrontTheme =
      !parsed.schemaVersion || parsed.schemaVersion < 2
        ? 'auto'
        : ['auto', 'light', 'dark'].includes(parsed.storefrontTheme)
          ? parsed.storefrontTheme
          : 'auto';
    return { ...DEFAULT_APPEARANCE, ...parsed, storefrontTheme: upgradedStorefrontTheme, schemaVersion: 2 };
  } catch {
    return DEFAULT_APPEARANCE;
  }
}

function saveStoredAppearance(prefs) {
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(prefs));
  } catch {
    // Ignore storage quota errors
  }
}

export function AppearanceProvider({ children }) {
  const { activeOrg, adminUser } = useTenantAuth();
  const [preferences, setPreferences] = useState(loadStoredAppearance);
  const [drawerOpen, setDrawerOpen] = useState(false);
  const [drawerTarget, setDrawerTarget] = useState('admin'); // 'admin' | 'storefront'
  const [featureFlags, setFeatureFlags] = useState(DEFAULT_FEATURE_MAP);
  const [syncStatus, setSyncStatus] = useState('local'); // 'local' | 'synced' | 'syncing'

  // Áp dụng các thuộc tính cấp tài liệu (cỡ chữ & giảm chuyển động)
  useEffect(() => {
    const root = document.documentElement;
    root.dataset.fontScale = preferences.fontScale || 'md';
    root.dataset.motion = preferences.reducedMotion ? 'reduced' : 'normal';
  }, [preferences.fontScale, preferences.reducedMotion]);

  // Đồng bộ cấu hình hiệu lực & Feature Flags từ SETTINGS_SERVICE (:5106) nếu đang chạy
  useEffect(() => {
    let alive = true;
    (async () => {
      try {
        const [effectiveList, flagsList] = await Promise.all([
          settingsService.getEffective().catch(() => []),
          settingsService.getFeatureFlags().catch(() => []),
        ]);
        if (!alive) return;

        if (Array.isArray(flagsList) && flagsList.length > 0) {
          const nextFlags = { ...DEFAULT_FEATURE_MAP };
          flagsList.forEach((f) => {
            if (f?.featureKey) nextFlags[f.featureKey] = Boolean(f.isEnabled);
          });
          setFeatureFlags(nextFlags);
        }

        // Chỉ đồng bộ từ server nếu có thiết lập cấp USER rõ ràng (tránh ghi đè lựa chọn cục bộ bằng DEFAULT cũ)
        if (Array.isArray(effectiveList) && effectiveList.length > 0) {
          const themeRow = effectiveList.find((x) => x.settingKey === 'appearance.theme');
          const densityRow = effectiveList.find((x) => x.settingKey === 'appearance.table_density');
          if (themeRow?.effectiveSource === 'USER' || densityRow?.effectiveSource === 'USER') {
            setPreferences((prev) => {
              const next = { ...prev };
              if (densityRow?.effectiveSource === 'USER' && ['comfortable', 'compact'].includes(densityRow.effectiveValue)) {
                next.density = densityRow.effectiveValue;
              }
              if (themeRow?.effectiveSource === 'USER') {
                if (themeRow.effectiveValue === 'dark' && prev.adminTheme !== 'carbon') {
                  next.adminTheme = 'carbon';
                } else if (themeRow.effectiveValue === 'light' && prev.adminTheme === 'carbon') {
                  next.adminTheme = 'slate';
                }
              }
              saveStoredAppearance(next);
              return next;
            });
            setSyncStatus('synced');
          }
        }
      } catch {
        // Giữ nguyên cấu hình localStorage khi chạy offline
      }
    })();
    return () => {
      alive = false;
    };
  }, [activeOrg?.organizationId, adminUser?.userId]);

  const syncToSettingsService = useCallback(
    async (nextPrefs) => {
      if (!adminUser) return;
      try {
        setSyncStatus('syncing');
        const mappedTheme = nextPrefs.adminTheme === 'carbon' ? 'dark' : 'light';
        await settingsService.updatePreferences([
          { settingKey: 'appearance.theme', settingValue: mappedTheme },
          { settingKey: 'appearance.table_density', settingValue: nextPrefs.density },
        ]);
        setSyncStatus('synced');
      } catch {
        setSyncStatus('local');
      }
    },
    [adminUser]
  );

  const updatePreference = useCallback(
    (patch, options = { syncRemote: true }) => {
      setPreferences((prev) => {
        const next = { ...prev, ...patch, schemaVersion: 2 };
        saveStoredAppearance(next);
        if (options.syncRemote && ('adminTheme' in patch || 'density' in patch)) {
          syncToSettingsService(next);
        }
        return next;
      });
    },
    [syncToSettingsService]
  );

  const resetPreferences = useCallback(() => {
    saveStoredAppearance(DEFAULT_APPEARANCE);
    setPreferences(DEFAULT_APPEARANCE);
    syncToSettingsService(DEFAULT_APPEARANCE);
  }, [syncToSettingsService]);

  const exportPreferencesJson = useCallback(() => {
    return JSON.stringify(preferences, null, 2);
  }, [preferences]);

  const importPreferencesJson = useCallback((jsonText) => {
    let parsed;
    try {
      parsed = JSON.parse(jsonText);
    } catch {
      throw new Error('Chuỗi JSON cấu hình giao diện không đúng cú pháp.');
    }
    if (!parsed || typeof parsed !== 'object') {
      throw new Error('Định dạng JSON cấu hình không hợp lệ.');
    }
    const sanitized = {
      ...DEFAULT_APPEARANCE,
      adminTheme: ['slate', 'light', 'carbon'].includes(parsed.adminTheme) ? parsed.adminTheme : 'slate',
      storefrontTheme: ['auto', 'light', 'dark'].includes(parsed.storefrontTheme) ? parsed.storefrontTheme : 'auto',
      density: ['comfortable', 'compact'].includes(parsed.density) ? parsed.density : 'comfortable',
      accentPreset: ['org', 'cobalt', 'cyan', 'emerald', 'gold', 'indigo', 'orange', 'rose', 'plum', 'violet', 'amber'].includes(
        parsed.accentPreset
      )
        ? parsed.accentPreset
        : 'org',
      fontScale: ['sm', 'md', 'lg'].includes(parsed.fontScale) ? parsed.fontScale : 'md',
      sidebarCollapsed: Boolean(parsed.sidebarCollapsed),
      reducedMotion: Boolean(parsed.reducedMotion),
      schemaVersion: 2,
    };
    saveStoredAppearance(sanitized);
    setPreferences(sanitized);
    return sanitized;
  }, []);

  const openAppearanceDrawer = useCallback((target = 'admin') => {
    setDrawerTarget(target);
    setDrawerOpen(true);
  }, []);

  const closeAppearanceDrawer = useCallback(() => {
    setDrawerOpen(false);
  }, []);

  const resolvedAccent = useMemo(() => {
    if (preferences.accentPreset && preferences.accentPreset !== 'org') {
      return preferences.accentPreset;
    }
    return ORG_ACCENT_MAP[activeOrg?.organizationCode] || 'cobalt';
  }, [preferences.accentPreset, activeOrg?.organizationCode]);

  const effectiveStorefrontTheme = useMemo(() => {
    if (preferences.storefrontTheme === 'light' || preferences.storefrontTheme === 'dark') {
      return preferences.storefrontTheme;
    }
    return INDUSTRY_DEFAULT_THEME[activeOrg?.primaryIndustryCode] || 'light';
  }, [preferences.storefrontTheme, activeOrg?.primaryIndustryCode]);

  const isFeatureEnabled = useCallback(
    (featureKey) => {
      if (!(featureKey in featureFlags)) return true;
      return Boolean(featureFlags[featureKey]);
    },
    [featureFlags]
  );

  const refreshFeatureFlags = useCallback(async () => {
    try {
      const flagsList = await settingsService.getFeatureFlags();
      if (Array.isArray(flagsList) && flagsList.length > 0) {
        const nextFlags = { ...DEFAULT_FEATURE_MAP };
        flagsList.forEach((f) => {
          if (f?.featureKey) nextFlags[f.featureKey] = Boolean(f.isEnabled);
        });
        setFeatureFlags(nextFlags);
      }
    } catch {
      // Offline
    }
  }, []);

  const value = useMemo(
    () => ({
      preferences,
      resolvedAccent,
      effectiveStorefrontTheme,
      syncStatus,
      featureFlags,
      isFeatureEnabled,
      refreshFeatureFlags,
      updatePreference,
      resetPreferences,
      exportPreferencesJson,
      importPreferencesJson,
      drawerOpen,
      drawerTarget,
      openAppearanceDrawer,
      closeAppearanceDrawer,
    }),
    [
      preferences,
      resolvedAccent,
      effectiveStorefrontTheme,
      syncStatus,
      featureFlags,
      isFeatureEnabled,
      refreshFeatureFlags,
      updatePreference,
      resetPreferences,
      exportPreferencesJson,
      importPreferencesJson,
      drawerOpen,
      drawerTarget,
      openAppearanceDrawer,
      closeAppearanceDrawer,
    ]
  );

  return <AppearanceContext.Provider value={value}>{children}</AppearanceContext.Provider>;
}

export function useAppearance() {
  const ctx = useContext(AppearanceContext);
  if (!ctx) throw new Error('useAppearance phải được sử dụng bên trong AppearanceProvider');
  return ctx;
}

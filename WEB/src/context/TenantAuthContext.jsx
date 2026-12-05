/* eslint-disable react-refresh/only-export-components */
import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { apiRequest } from '../services/apiClient';
import {
  DEFAULT_ORGANIZATIONS,
  DEMO_ADMIN_ACCOUNTS,
  DEMO_CUSTOMER_ACCOUNTS,
  evaluateClientLoginScope,
  resolveRuntimePortContext,
} from '../data/organizationsConfig';

const ORG_KEY = 'erp_elite_active_org_id';
const CUSTOMER_USER_KEY = 'erp_elite_customer_user';
const CUSTOMER_TOKEN_KEY = 'erp_elite_customer_token';
const CUSTOMER_REFRESH_KEY = 'erp_elite_customer_refresh';
const ADMIN_USER_KEY = 'erp_elite_admin_user';
const ADMIN_TOKEN_KEY = 'erp_elite_admin_token';
const ADMIN_REFRESH_KEY = 'erp_elite_admin_refresh';

const TenantAuthContext = createContext(null);

function safeJsonParse(key, fallback) {
  try {
    const raw = localStorage.getItem(key);
    return raw ? JSON.parse(raw) : fallback;
  } catch {
    return fallback;
  }
}

export function TenantAuthProvider({ children }) {
  const runtimeCtx = useMemo(() => resolveRuntimePortContext(), []);
  const { mode: portalMode, lockedStore, isPortLocked } = runtimeCtx;

  const [organizations, setOrganizations] = useState(DEFAULT_ORGANIZATIONS);
  const [activeOrgId, setActiveOrgId] = useState(() => {
    if (isPortLocked && lockedStore) {
      localStorage.setItem(ORG_KEY, lockedStore.organizationId);
      return lockedStore.organizationId;
    }
    const saved = localStorage.getItem(ORG_KEY);
    if (saved && DEFAULT_ORGANIZATIONS.some((o) => o.organizationId === saved)) {
      return saved;
    }
    return DEFAULT_ORGANIZATIONS[0].organizationId;
  });

  const [customerUser, setCustomerUser] = useState(() => safeJsonParse(CUSTOMER_USER_KEY, null));
  const [adminUser, setAdminUser] = useState(() => safeJsonParse(ADMIN_USER_KEY, null));

  // DEF-UAT-002: Tự động đồng bộ permissions mới nhất từ /api/auth/me khi boot (tránh 403 do localStorage cũ sau migration)
  useEffect(() => {
    const token = localStorage.getItem(ADMIN_TOKEN_KEY);
    if (!token) return;
    let alive = true;
    apiRequest('/api/auth/me', { authScope: 'admin', timeoutMs: 4000 })
      .then((res) => {
        if (!alive || !res?.data) return;
        const freshPerms = Array.isArray(res.data.permissions) ? res.data.permissions : null;
        const freshRoles = Array.isArray(res.data.roles) ? res.data.roles : null;
        if (!freshPerms && !freshRoles) return;
        setAdminUser((prev) => {
          if (!prev) return prev;
          const next = {
            ...prev,
            ...(freshRoles && freshRoles.length > 0 ? { roles: freshRoles } : {}),
            ...(freshPerms && freshPerms.length > 0 ? { permissions: freshPerms } : {}),
          };
          localStorage.setItem(ADMIN_USER_KEY, JSON.stringify(next));
          return next;
        });
      })
      .catch(() => {
        // Giữ nguyên session hiện tại nếu IdentityService chưa sẵn sàng
      });
    return () => {
      alive = false;
    };
  }, []);

  const cartStorageKey = `erp_elite_cart_${activeOrgId}`;
  const [cart, setCart] = useState(() => safeJsonParse(`erp_elite_cart_${activeOrgId}`, []));

  // Tải danh sách 8 Cửa hàng Đơn ngành từ IdentityService (giữ nguyên metadata port/showroom)
  useEffect(() => {
    let alive = true;
    (async () => {
      try {
        const res = await apiRequest('/api/organizations', { timeoutMs: 3500 });
        if (!alive || !Array.isArray(res?.data) || res.data.length === 0) return;
        const singleIndustryOrgs = res.data.filter((apiOrg) =>
          DEFAULT_ORGANIZATIONS.some((d) => d.organizationId === apiOrg.organizationId)
        );
        if (singleIndustryOrgs.length === 0) return;
        const merged = singleIndustryOrgs.map((apiOrg) => {
          const local = DEFAULT_ORGANIZATIONS.find((d) => d.organizationId === apiOrg.organizationId);
          return {
            ...local,
            ...apiOrg,
            showrooms: local?.showrooms || [],
            demoAdminUsername: local?.demoAdminUsername,
            demoCustomerUsername: local?.demoCustomerUsername,
          };
        });
        setOrganizations(merged);
      } catch {
        // Dùng DEFAULT_ORGANIZATIONS
      }
    })();
    return () => {
      alive = false;
    };
  }, []);

  useEffect(() => {
    localStorage.setItem(ORG_KEY, activeOrgId);
    const t = setTimeout(() => {
      setCart(safeJsonParse(`erp_elite_cart_${activeOrgId}`, []));
    }, 0);
    return () => clearTimeout(t);
  }, [activeOrgId]);

  const activeOrg = useMemo(() => {
    if (isPortLocked && lockedStore) {
      return organizations.find((o) => o.organizationId === lockedStore.organizationId) || lockedStore;
    }
    return organizations.find((o) => o.organizationId === activeOrgId) || organizations[0];
  }, [organizations, activeOrgId, isPortLocked, lockedStore]);

  const switchOrganization = useCallback(
    (orgId) => {
      if (isPortLocked) return; // Trên cổng cửa hàng riêng (5001..5008 / 6001..6008) tuyệt đối không chuyển org
      // Ghi ngay vào localStorage trước khi React chạy child useEffect để tránh race condition header X-Organization-Id cũ
      localStorage.setItem(ORG_KEY, orgId);
      const nextOrg = organizations.find((o) => o.organizationId === orgId);
      if (customerUser && nextOrg) {
        const scope = evaluateClientLoginScope(customerUser, nextOrg);
        if (!scope.allowed) {
          localStorage.removeItem(CUSTOMER_TOKEN_KEY);
          localStorage.removeItem(CUSTOMER_USER_KEY);
          setCustomerUser(null);
        }
      }
      setActiveOrgId(orgId);
    },
    [isPortLocked, organizations, customerUser]
  );

  // Tự động kiểm tra tính hợp lệ của customerUser khi khởi tạo hoặc đổi cửa hàng (chống phiên ISOLATED cửa hàng cũ lọt sang cửa hàng mới)
  useEffect(() => {
    if (!customerUser || !activeOrg) return;
    const scope = evaluateClientLoginScope(customerUser, activeOrg);
    if (!scope.allowed) {
      localStorage.removeItem(CUSTOMER_TOKEN_KEY);
      localStorage.removeItem(CUSTOMER_USER_KEY);
      const t = setTimeout(() => setCustomerUser(null), 0);
      return () => clearTimeout(t);
    }
    return undefined;
  }, [customerUser, activeOrg]);

  // Cart helpers (cô lập tuyệt đối theo từng OrganizationId)
  const persistCart = useCallback(
    (next) => {
      setCart(next);
      localStorage.setItem(cartStorageKey, JSON.stringify(next));
    },
    [cartStorageKey]
  );

  const addToCart = useCallback(
    (item) => {
      const qtyToAdd = Number(item.qty || 1);
      setCart((prev) => {
        const idx = prev.findIndex((x) => x.variantRef === item.variantRef);
        const next =
          idx >= 0
            ? prev.map((x, i) => (i === idx ? { ...x, qty: x.qty + qtyToAdd } : x))
            : [...prev, { ...item, qty: qtyToAdd }];
        localStorage.setItem(cartStorageKey, JSON.stringify(next));
        return next;
      });
    },
    [cartStorageKey]
  );

  const updateCartQty = useCallback(
    (variantRef, delta) => {
      setCart((prev) => {
        const next = prev
          .map((x) => (x.variantRef === variantRef ? { ...x, qty: x.qty + delta } : x))
          .filter((x) => x.qty > 0);
        localStorage.setItem(cartStorageKey, JSON.stringify(next));
        return next;
      });
    },
    [cartStorageKey]
  );

  const removeFromCart = useCallback(
    (variantRef) => {
      setCart((prev) => {
        const next = prev.filter((x) => x.variantRef !== variantRef);
        localStorage.setItem(cartStorageKey, JSON.stringify(next));
        return next;
      });
    },
    [cartStorageKey]
  );

  const clearCart = useCallback(() => persistCart([]), [persistCart]);

  // Đăng nhập Khách hàng (Storefront — phân biệt ECOSYSTEM_SSO vs ISOLATED)
  const loginCustomer = useCallback(
    async (username, password) => {
      const cleanUser = username.trim().toLowerCase();
      try {
        const res = await apiRequest('/api/auth/login', {
          method: 'POST',
          body: {
            username: username.trim(),
            password,
            organizationId: activeOrg.organizationId,
          },
        });
        const user = res?.data?.user;
        if (res?.data?.accessToken && user) {
          localStorage.setItem(CUSTOMER_TOKEN_KEY, res.data.accessToken);
          if (res.data.refreshToken) localStorage.setItem(CUSTOMER_REFRESH_KEY, res.data.refreshToken);
          localStorage.setItem(CUSTOMER_USER_KEY, JSON.stringify(user));
          setCustomerUser(user);
          return user;
        }
      } catch (err) {
        if (err?.status === 401 || err?.status === 403 || import.meta.env.PROD) {
          throw new Error(err.message || 'Tài khoản không được phép đăng nhập vào cửa hàng này.');
        }
        // Chỉ cho phép fallback offline demo trong môi trường DEV khi Backend chưa khởi động
      }

      const demoAcc = DEMO_CUSTOMER_ACCOUNTS.find((c) => c.username.toLowerCase() === cleanUser);
      if (demoAcc && (password === 'Elite@2026' || password === 'Customer@123')) {
        const check = evaluateClientLoginScope(demoAcc, activeOrg);
        if (!check.allowed) {
          throw new Error(check.reason);
        }
        const sessionUser = {
          ...demoAcc,
          organizationId: activeOrg.organizationId,
          organizationCode: activeOrg.organizationCode,
          organizationName: activeOrg.organizationName,
          customerAuthMode: activeOrg.customerAuthMode,
          isCrossStoreEcosystemSso: check.isCrossStoreSso,
        };
        localStorage.setItem(CUSTOMER_USER_KEY, JSON.stringify(sessionUser));
        setCustomerUser(sessionUser);
        return sessionUser;
      }

      throw new Error(
        `Sai tài khoản/mật khẩu hoặc tài khoản không thuộc ${activeOrg.organizationName} (Mẫu: ${activeOrg.demoCustomerUsername} / Customer@123).`
      );
    },
    [activeOrg]
  );

  const registerCustomer = useCallback(
    async ({ fullName, phone, username, email, password }) => {
      const res = await apiRequest('/api/auth/register-customer', {
        method: 'POST',
        body: {
          fullName: String(fullName || '').trim(),
          phone: String(phone || '').trim(),
          username: String(username || '').trim() || undefined,
          email: String(email || '').trim() || undefined,
          password,
          organizationId: activeOrg.organizationId,
        },
      });
      const user = res?.data?.user;
      if (!res?.data?.accessToken || !user) {
        throw new Error(res?.message || 'Đăng ký tài khoản thất bại.');
      }
      localStorage.setItem(CUSTOMER_TOKEN_KEY, res.data.accessToken);
      if (res.data.refreshToken) localStorage.setItem(CUSTOMER_REFRESH_KEY, res.data.refreshToken);
      localStorage.setItem(CUSTOMER_USER_KEY, JSON.stringify(user));
      setCustomerUser(user);
      return user;
    },
    [activeOrg]
  );

  const logoutCustomer = useCallback(() => {
    const rt = localStorage.getItem(CUSTOMER_REFRESH_KEY);
    if (rt) {
      apiRequest('/api/auth/logout', { method: 'POST', body: { refreshToken: rt } }).catch(() => {});
    }
    localStorage.removeItem(CUSTOMER_TOKEN_KEY);
    localStorage.removeItem(CUSTOMER_REFRESH_KEY);
    localStorage.removeItem(CUSTOMER_USER_KEY);
    setCustomerUser(null);
  }, []);

  // Đăng nhập Quản trị (Gắn cứng OrganizationId của cửa hàng; trên cổng 6001..6008 từ chối nhân sự cửa hàng khác)
  const loginAdmin = useCallback(
    async (username, password) => {
      const cleanUser = username.trim().toLowerCase();
      const demoProfile = DEMO_ADMIN_ACCOUNTS.find((a) => a.username === cleanUser);
      const targetOrg = isPortLocked ? activeOrg : null;

      try {
        const res = await apiRequest('/api/auth/login', {
          method: 'POST',
          body: {
            username: username.trim(),
            password,
            ...(targetOrg ? { organizationId: targetOrg.organizationId } : {}),
          },
        });
        const data = res?.data;
        if (data?.accessToken && data?.user) {
          if (data.user.accountType === 'CUSTOMER') {
            throw new Error('Tài khoản khách hàng không có quyền truy cập Cổng Quản trị.');
          }
          const groups = demoProfile?.groups || ['PURCHASE', 'MANAGE', 'REPORT', 'SALES'];
          const staffSession = {
            ...data.user,
            roles: data.roles || demoProfile?.roles || ['ORG_ADMIN'],
            permissions: data.permissions || [],
            groups,
          };
          localStorage.setItem(ADMIN_TOKEN_KEY, data.accessToken);
          if (data.refreshToken) localStorage.setItem(ADMIN_REFRESH_KEY, data.refreshToken);
          localStorage.setItem(ADMIN_USER_KEY, JSON.stringify(staffSession));
          setAdminUser(staffSession);
          if (!isPortLocked && staffSession.organizationId) {
            setActiveOrgId(staffSession.organizationId);
          }
          return staffSession;
        }
      } catch (err) {
        if (err?.status === 401 || err?.status === 403 || import.meta.env.PROD || err?.message?.includes('không có quyền') || err?.message?.includes('không thuộc')) {
          throw err;
        }
        // Chỉ cho phép offline demo fallback trong môi trường DEV khi backend chưa bật
      }

      if (demoProfile && (password === 'Elite@2026' || password === 'Admin@123')) {
        if (targetOrg) {
          const check = evaluateClientLoginScope(demoProfile, targetOrg);
          if (!check.allowed) throw new Error(check.reason);
        }
        const org = DEFAULT_ORGANIZATIONS.find((o) => o.organizationId === demoProfile.organizationId);
        const staffSession = {
          ...demoProfile,
          userId: `demo-${demoProfile.username}`,
          industries: (org?.industries || []).map((i) => i.industryCode),
        };
        localStorage.setItem(ADMIN_USER_KEY, JSON.stringify(staffSession));
        setAdminUser(staffSession);
        if (!isPortLocked) setActiveOrgId(demoProfile.organizationId);
        return staffSession;
      }

      throw new Error(
        `Sai tài khoản/mật khẩu quản trị (Mẫu cho cửa hàng này: ${activeOrg.demoAdminUsername} / Admin@123).`
      );
    },
    [activeOrg, isPortLocked]
  );

  const logoutAdmin = useCallback(() => {
    const rt = localStorage.getItem(ADMIN_REFRESH_KEY);
    if (rt) {
      apiRequest('/api/auth/logout', { method: 'POST', body: { refreshToken: rt } }).catch(() => {});
    }
    localStorage.removeItem(ADMIN_TOKEN_KEY);
    localStorage.removeItem(ADMIN_REFRESH_KEY);
    localStorage.removeItem(ADMIN_USER_KEY);
    setAdminUser(null);
  }, []);

  const hasAdminGroup = useCallback(
    (groupCode) => {
      if (!adminUser) return false;
      if (!groupCode) return true;
      return (adminUser.groups || []).includes(groupCode);
    },
    [adminUser]
  );

  const hasPermission = useCallback(
    (permissionCode) => {
      if (!adminUser) return false;
      if (!permissionCode) return true;
      const denied = adminUser.deniedPermissions || [];
      if (denied.includes(permissionCode)) return false;
      if ((adminUser.roles || []).some((r) => r === 'ADMIN' || r === 'ORG_ADMIN' || r === 'SYS_ADMIN')) return true;
      const perms = adminUser.permissions || [];
      if (perms.length > 0) return perms.includes(permissionCode);
      const groups = adminUser.groups || [];
      if (
        permissionCode.startsWith('order.') ||
        permissionCode.startsWith('crm.')
      ) {
        return groups.includes('SALES');
      }
      if (permissionCode.startsWith('purchase.')) {
        return groups.includes('PURCHASE');
      }
      if (permissionCode.startsWith('report.') || permissionCode.startsWith('accounting.')) {
        return groups.includes('REPORT');
      }
      if (
        permissionCode.startsWith('product.') ||
        permissionCode.startsWith('pricing.') ||
        permissionCode.startsWith('inventory.') ||
        permissionCode.startsWith('platform.') ||
        permissionCode.startsWith('settings.')
      ) {
        return groups.includes('MANAGE');
      }
      return false;
    },
    [adminUser]
  );

  const cartCount = useMemo(() => cart.reduce((s, i) => s + Number(i.qty || 0), 0), [cart]);

  const value = {
    portalMode,
    isPortLocked,
    lockedStore,
    organizations,
    activeOrg,
    activeOrgId,
    switchOrganization,
    customerUser,
    adminUser,
    cart,
    cartCount,
    addToCart,
    updateCartQty,
    removeFromCart,
    clearCart,
    loginCustomer,
    registerCustomer,
    logoutCustomer,
    loginAdmin,
    logoutAdmin,
    hasAdminGroup,
    hasPermission,
  };

  return <TenantAuthContext.Provider value={value}>{children}</TenantAuthContext.Provider>;
}

export function useTenantAuth() {
  const ctx = useContext(TenantAuthContext);
  if (!ctx) throw new Error('useTenantAuth phải được dùng bên trong TenantAuthProvider');
  return ctx;
}

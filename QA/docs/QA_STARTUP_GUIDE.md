# QA STARTUP GUIDE — Full Stack & Autonomous QA Execution (v2.1)

## 1. Recommended: One-Command Full QA Stack (`QA/scripts/start-full-qa-stack.ps1`)
Run from `<repo-root>` (PowerShell 5.1+ / PowerShell 7, pure ASCII):

```powershell
# FULL_STACK: Checks Shared SQL Server (Read-Only), starts all 10 ERP Microservices + 16 Storefront/Admin Portals
#             + QA Control Plane (:5200) + QA Dashboard (:5273), runs QA Doctor & Discovery, dispatches QUICK_SMOKE!
powershell -ExecutionPolicy Bypass -File QA/scripts/start-full-qa-stack.ps1 -Mode FULL_STACK

# FULL_STACK + Watch Real Chrome Automate Storefront (Headed Mode + SlowMo 300ms):
powershell -ExecutionPolicy Bypass -File QA/scripts/start-full-qa-stack.ps1 -Mode FULL_STACK -HeadedBrowser -SlowMoMs 300

# FULL_SYSTEM_AUDIT (runs all approved Unit, API, SQL, Business, Security, Playwright suites):
powershell -ExecutionPolicy Bypass -File QA/scripts/start-full-qa-stack.ps1 -Mode FULL_SYSTEM_AUDIT

# SMOKE (starts ERP + QA and dispatches safe QUICK_SMOKE):
powershell -ExecutionPolicy Bypass -File QA/scripts/start-full-qa-stack.ps1 -Mode SMOKE

# QA_ONLY (starts QA API + QA Dashboard only; skips ERP microservices):
powershell -ExecutionPolicy Bypass -File QA/scripts/start-full-qa-stack.ps1 -Mode QA_ONLY

# ATTACH_EXISTING (connects to an already-running ERP stack on another host/port):
powershell -ExecutionPolicy Bypass -File QA/scripts/start-full-qa-stack.ps1 -Mode ATTACH_EXISTING -AttachGatewayUrl http://127.0.0.1:5100 -AttachWebUrl http://127.0.0.1:5001

# Stop all ERP + QA dev processes cleanly:
powershell -ExecutionPolicy Bypass -File QA/scripts/start-full-qa-stack.ps1 -StopAll
```

### Safety Guarantees
- Never duplicates already-listening services/ports (`[SKIP]` if already up).
- Never resets, drops, or mutates protected shared SQL Server databases (strict Read-Only policy enforced).
- Never auto-triggers destructive tests, active security scans, load tests, or chaos tests without explicit isolation & authorization.

---

## 2. QA-Only Quick Start (`QA/scripts/start-qa-platform.ps1`)
```powershell
# Starts QA Control Plane (:5200) + Dashboard (:5273) + safe AutoStartSmokeTest
powershell -ExecutionPolicy Bypass -File QA/scripts/start-qa-platform.ps1

# Or pass -FullStack to delegate to start-full-qa-stack.ps1:
powershell -ExecutionPolicy Bypass -File QA/scripts/start-qa-platform.ps1 -FullStack -HeadedBrowser
```

---

## 3. QA CLI Reference (`QA/scripts/qa.ps1`)
```powershell
powershell -ExecutionPolicy Bypass -File QA/scripts/qa.ps1 doctor
powershell -ExecutionPolicy Bypass -File QA/scripts/qa.ps1 discover
powershell -ExecutionPolicy Bypass -File QA/scripts/qa.ps1 smoke -Sync
powershell -ExecutionPolicy Bypass -File QA/scripts/qa.ps1 smoke -Sync -Headed -SlowMo 300
powershell -ExecutionPolicy Bypass -File QA/scripts/qa.ps1 run -Module OrderService -Sync
powershell -ExecutionPolicy Bypass -File QA/scripts/qa.ps1 run -Suite OrderToCash -Sync
powershell -ExecutionPolicy Bypass -File QA/scripts/qa.ps1 run -Mode full
powershell -ExecutionPolicy Bypass -File QA/scripts/qa.ps1 run -Mode exploratory -Sync
powershell -ExecutionPolicy Bypass -File QA/scripts/qa.ps1 status
powershell -ExecutionPolicy Bypass -File QA/scripts/qa.ps1 pause | resume | cancel | stop
powershell -ExecutionPolicy Bypass -File QA/scripts/qa.ps1 report
```

---

## 4. Observing Real Browser Automation
- **Local Windows Desktop (Interactive)**: Check **Headed Browser** + `SlowMo(ms) = 300` in **Live Execution Center** (`http://localhost:5273`), or pass `-HeadedBrowser -SlowMoMs 300` to `start-full-qa-stack.ps1`.
- **Headless / Docker / CI Workers (No Interactive Desktop)**: Every Playwright run automatically saves:
  - Full-page `.png` screenshots (`pw_home_*.png`, `pw_screenshot_*.png`)
  - Interactive Playwright Trace `.zip` (`pw_trace_*.zip`, inspectable via `npx playwright show-trace <file.zip>`)
  - Browser Console & Network Log JSON (`pw_browser_logs_*.json`)
  - Optional `.webm` Video recording when `recordVideo=true` is set in adapter config.
